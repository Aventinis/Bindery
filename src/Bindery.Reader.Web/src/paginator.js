// @ts-check
import { firstIndex, pageCount, pageOf } from './position.js';

/** The elements counted as paragraphs, the same the app counts in the e-book. */
const ParagraphSelector = 'p, h1, h2';

/**
 * Lays out one section of the book in columns, one column per page, and turns its pages. Measures where
 * paragraphs and characters fall to tell the first paragraph of a page and to find the page of a position.
 */
export class Paginator {
    /**
     * @param {HTMLElement} viewport The visible area; one page wide.
     * @param {HTMLElement} content The section's text, laid out in columns.
     */
    constructor(viewport, content) {
        this.viewport = viewport;
        this.content = content;
        this.page = 0;
        this.pages = 1;
        /** @type {Element[]} */
        this.paragraphs = [];
    }

    /**
     * Width of a page: one column plus the gap after it. Measured exactly – rounded widths add up to a visible
     * shift after a few dozen pages.
     */
    get pageWidth() {
        return this.viewport.getBoundingClientRect().width;
    }

    /** Gap between two columns: the page's left and right margin. */
    get gap() {
        return this.pageWidth - this.content.getBoundingClientRect().width;
    }

    /**
     * Replaces the section shown with new content.
     * @param {Node[]} nodes
     */
    setContent(nodes) {
        this.content.replaceChildren(...nodes);
        this.paragraphs = Array.from(this.content.querySelectorAll(ParagraphSelector));
        this.layout();
    }

    /** Measures the pages again, e.g. after the window changed its size. */
    layout() {
        this.pages = pageCount(this.content.scrollWidth, this.pageWidth, this.gap);
        this.show(Math.min(this.page, this.pages - 1));
    }

    /** @param {number} page */
    show(page) {
        this.page = Math.max(0, Math.min(page, this.pages - 1));
        this.content.style.transform = `translateX(${-this.page * this.pageWidth}px)`;
    }

    /**
     * Characters of the paragraphs before the paragraph, as the app counts them.
     * @param {number} index
     * @returns {number}
     */
    charactersBefore(index) {
        let characters = 0;

        for (let paragraph = 0; paragraph < index && paragraph < this.paragraphs.length; paragraph++) {
            characters += textLength(this.paragraphs[paragraph]);
        }

        return characters;
    }

    /**
     * The first paragraph (index within the section) on the page shown and how many of its characters lie on
     * earlier pages.
     * @returns {{ index: number, offset: number }}
     */
    firstVisible() {
        const start = this.page * this.pageWidth;
        const left = this.content.getBoundingClientRect().left;
        const count = this.paragraphs.length;
        const endsOnOrAfterPage = (/** @type {number} */ index) => {
            const rects = this.paragraphs[index].getClientRects();
            const last = rects[rects.length - 1];

            return last !== undefined && last.right - left > start + 1;
        };

        const index = firstIndex(count, endsOnOrAfterPage);

        if (index >= count) {
            return { index: Math.max(0, count - 1), offset: 0 };
        }

        const paragraph = this.paragraphs[index];
        const first = paragraph.getClientRects()[0];

        if (first === undefined || first.left - left >= start - 1) {
            return { index, offset: 0 };
        }

        const length = textLength(paragraph);
        const offset = firstIndex(length, (character) => characterLeft(paragraph, character) - left >= start - 1);

        return { index, offset: Math.min(offset, length) };
    }

    /**
     * The page on which a character of a paragraph of this section is.
     * @param {number} index Paragraph within the section.
     * @param {number} offset Character within the paragraph.
     * @returns {number}
     */
    pageOfPosition(index, offset) {
        const paragraph = this.paragraphs[Math.min(index, this.paragraphs.length - 1)];

        if (paragraph === undefined) {
            return 0;
        }

        const left = this.content.getBoundingClientRect().left;
        const x = offset > 0 ? characterLeft(paragraph, offset) : paragraph.getClientRects()[0]?.left ?? left;

        return Math.min(pageOf(x - left, this.pageWidth), this.pages - 1);
    }
}

/**
 * Characters of an element's text.
 * @param {Element} element
 * @returns {number}
 */
function textLength(element) {
    return element.textContent?.length ?? 0;
}

/**
 * Left edge of a character of an element's text on screen; the element's end for an offset past its text.
 * @param {Element} element
 * @param {number} offset
 * @returns {number}
 */
function characterLeft(element, offset) {
    const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    let remaining = offset;

    for (let node = walker.nextNode(); node !== null; node = walker.nextNode()) {
        const length = node.nodeValue?.length ?? 0;

        if (remaining < length) {
            const range = element.ownerDocument.createRange();
            range.setStart(node, remaining);
            range.setEnd(node, remaining + 1);
            const rect = range.getClientRects()[0] ?? range.getBoundingClientRect();

            return rect.left;
        }

        remaining -= length;
    }

    const rects = element.getClientRects();

    return rects[rects.length - 1]?.right ?? 0;
}
