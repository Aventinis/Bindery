// @ts-check
import { loadOutline, loadSection, settle } from './book.js';
import { send } from './bridge.js';
import { Paginator } from './paginator.js';
import { isStart, progressOf, sectionOfParagraph } from './position.js';
import { applySettings, changesLayout, DefaultSettings, normalize } from './settings.js';

/** How long the page waits after the last page turn before it tells the app the position. */
const ReportDelay = 400;

/**
 * The reader: shows the book section by section, turns pages across sections and reports where the reader is.
 */
export class Reader {
    /**
     * @param {HTMLElement} viewport
     * @param {HTMLElement} content
     * @param {{ chapter: HTMLElement, page: HTMLElement, progress: HTMLElement }} footer
     */
    constructor(viewport, content, footer) {
        this.paginator = new Paginator(viewport, content);
        this.content = content;
        this.footer = footer;
        /** @type {import('./position.js').Outline | null} */
        this.outline = null;
        this.section = -1;
        /** @type {number | undefined} */
        this.reportTimer = undefined;
        /** Serializes navigation, so fast taps never interleave two section loads. */
        this.queue = Promise.resolve();
        /**
         * The position of the page shown, measured when it was shown. After the window changed its size the old
         * layout is gone, so this is what a new layout must show again.
         * @type {import('./position.js').Position | null}
         */
        this.shown = null;
        /** @type {import('./settings.js').Settings} */
        this.settings = DefaultSettings;
    }

    /** Loads the book and opens it where the reader stopped. */
    open() {
        return this.enqueue(async () => {
            this.outline = await loadOutline();
            this.applyLanguage(this.outline.language);
            this.useSettings(normalize(this.outline.settings));
            await this.openAt(this.outline.position);
            send({ type: 'ready' });
        });
    }

    /** Loads the book again (after it was created anew) and keeps the position. */
    reload() {
        return this.enqueue(async () => {
            const position = this.shown;
            const onCover = this.section <= 0;
            this.outline = await loadOutline();
            this.section = -1;
            await this.openAt(position ?? this.outline.position, onCover);
        });
    }

    next() {
        return this.enqueue(async () => {
            if (this.paginator.page < this.paginator.pages - 1) {
                this.paginator.show(this.paginator.page + 1);
            } else if (this.outline && this.section < this.outline.sections.length - 1) {
                await this.showSection(this.section + 1, 'start');
            }

            this.update();
        });
    }

    previous() {
        return this.enqueue(async () => {
            if (this.paginator.page > 0) {
                this.paginator.show(this.paginator.page - 1);
            } else if (this.section > 0) {
                await this.showSection(this.section - 1, 'end');
            }

            this.update();
        });
    }

    /**
     * Jumps to the start of a paragraph, e.g. a chapter from the table of contents.
     * @param {number} paragraph
     */
    goTo(paragraph) {
        return this.enqueue(() => this.openAt({ paragraph, offset: 0 }, false));
    }

    /** Lays the section out again for a new window size and shows the position shown before. */
    resize() {
        return this.enqueue(() => this.relayout());
    }

    /**
     * Shows the text with other settings. The page shown keeps its first paragraph; a change of colours only
     * leaves the pages as they are.
     * @param {Partial<import('./settings.js').Settings>} settings
     */
    changeSettings(settings) {
        return this.enqueue(async () => {
            const before = this.settings;
            const after = normalize(settings);
            this.useSettings(after);

            if (changesLayout(before, after)) {
                await document.fonts.ready;
                await this.relayout();
            }
        });
    }

    /** Measures the pages again after the text took other space and shows the position shown before. */
    async relayout() {
        const position = this.shown;
        this.paginator.layout();

        if (position && !isStart(position)) {
            await this.openAt(position, false);
        } else {
            this.update();
        }
    }

    /** @param {import('./settings.js').Settings} settings */
    useSettings(settings) {
        this.settings = settings;
        applySettings(settings, document.documentElement);
    }

    /**
     * Shows the page holding a position. The position stays the anchor (what is reported and shown again after a
     * new layout), so switching the menu or turning the phone back and forth returns to the same page.
     * @param {import('./position.js').Position} position
     * @param {boolean} [coverAtStart] Whether the start of the book shows the cover first.
     */
    async openAt(position, coverAtStart = true) {
        if (!this.outline) {
            return;
        }

        if (coverAtStart && isStart(position)) {
            await this.showSection(0, 'start');
            this.update();
            return;
        }

        const section = sectionOfParagraph(this.outline.sections, position.paragraph);
        const local = position.paragraph - this.outline.sections[section].firstParagraph;
        await this.showSection(section, 'start');
        this.paginator.show(this.paginator.pageOfPosition(local, position.offset));
        this.update(position);
    }

    /**
     * @param {number} index
     * @param {'start' | 'end'} at
     */
    async showSection(index, at) {
        if (!this.outline) {
            return;
        }

        if (index !== this.section) {
            const nodes = await loadSection(this.outline.sections[index].entry);
            this.paginator.page = 0;
            this.paginator.setContent(nodes);
            await settle(this.content);
            this.paginator.layout();
            this.section = index;
        }

        this.paginator.show(at === 'end' ? this.paginator.pages - 1 : 0);
    }

    /** The position of the page shown, or null before the book is open. */
    position() {
        if (!this.outline || this.section < 0) {
            return null;
        }

        const visible = this.paginator.firstVisible();
        const section = this.outline.sections[this.section];

        return { paragraph: section.firstParagraph + visible.index, offset: visible.offset };
    }

    /**
     * Shows chapter, page and progress and tells the app the position a moment later.
     * @param {import('./position.js').Position | null} [anchor] The position the page was opened at; measured if
     * not given.
     */
    update(anchor = null) {
        const measured = this.position();

        if (!this.outline || !measured) {
            return;
        }

        const section = this.outline.sections[this.section];
        const position = anchor ?? { paragraph: measured.paragraph, offset: measured.offset };
        const local = Math.max(0, position.paragraph - section.firstParagraph);
        const atEnd = this.section === this.outline.sections.length - 1 && this.paginator.page === this.paginator.pages - 1;
        const characters = this.paginator.charactersBefore(local) + position.offset;
        const progress = atEnd ? 1 : progressOf(this.outline, this.section, characters);

        this.shown = position;
        this.footer.chapter.textContent = section.label ?? this.outline.title;
        this.footer.page.textContent = `${this.paginator.page + 1} / ${this.paginator.pages}`;
        this.footer.progress.textContent = `${Math.floor(progress * 100)} %`;

        window.clearTimeout(this.reportTimer);
        this.reportTimer = window.setTimeout(() => {
            send({ type: 'position', paragraph: position.paragraph, offset: position.offset, progress });
        }, ReportDelay);
    }

    /** @param {string} language */
    applyLanguage(language) {
        if (language && language !== 'und') {
            document.documentElement.lang = language;
        }
    }

    /**
     * Runs one navigation after the ones before it; a failure is reported to the app and does not stop later ones.
     * @param {() => Promise<void>} action
     * @returns {Promise<void>}
     */
    enqueue(action) {
        this.queue = this.queue.then(action).catch((/** @type {unknown} */ error) => {
            send({ type: 'error', message: error instanceof Error ? error.message : String(error) });
        });

        return this.queue;
    }
}
