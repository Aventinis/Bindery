// @ts-check

/**
 * Pure calculations of the reader: pages, sections and progress. Kept free of the page's DOM so they can be
 * tested with node.
 */

/**
 * @typedef {object} SectionInfo
 * @property {string} entry Path of the document inside the e-book.
 * @property {string | null} label Its entry in the table of contents.
 * @property {number} firstParagraph Paragraphs in the sections before it.
 * @property {number} paragraphCount Paragraphs and headings it holds.
 * @property {number} charactersBefore Characters of the paragraphs in the sections before it.
 * @property {number} characterCount Characters of its paragraphs.
 */

/**
 * @typedef {object} Position
 * @property {number} paragraph First paragraph on the page, counted over the whole book.
 * @property {number} offset Characters of that paragraph on earlier pages.
 */

/**
 * @typedef {object} Outline
 * @property {string} title
 * @property {string} language
 * @property {SectionInfo[]} sections
 * @property {number} characterCount
 * @property {Position} position Where to continue.
 * @property {Partial<import('./settings.js').Settings>} [settings] How to show the text.
 */

/**
 * Number of pages of a section laid out in columns: each page is one column plus the gap after it.
 * @param {number} scrollWidth Width of all columns with the gaps between them.
 * @param {number} pageWidth Width of one column plus one gap.
 * @param {number} gap Gap between two columns.
 * @returns {number}
 */
export function pageCount(scrollWidth, pageWidth, gap) {
    if (pageWidth <= 0) {
        return 1;
    }

    return Math.max(1, Math.round((scrollWidth + gap) / pageWidth));
}

/**
 * The page a horizontal position in the laid-out section belongs to.
 * @param {number} x Distance from the left edge of the first column.
 * @param {number} pageWidth Width of one column plus one gap.
 * @returns {number}
 */
export function pageOf(x, pageWidth) {
    if (pageWidth <= 0) {
        return 0;
    }

    // Measured positions can fall a fraction of a pixel short of the column they are in.
    return Math.max(0, Math.floor((x + 1) / pageWidth));
}

/**
 * The smallest index in 0…count-1 for which the test holds, or count if it holds for none. The test must be false
 * for all indices before some point and true from there on.
 * @param {number} count
 * @param {(index: number) => boolean} test
 * @returns {number}
 */
export function firstIndex(count, test) {
    let low = 0;
    let high = count;

    while (low < high) {
        const middle = Math.floor((low + high) / 2);

        if (test(middle)) {
            high = middle;
        } else {
            low = middle + 1;
        }
    }

    return low;
}

/**
 * The section holding a paragraph; the last section with text for a paragraph past the end.
 * @param {SectionInfo[]} sections
 * @param {number} paragraph
 * @returns {number}
 */
export function sectionOfParagraph(sections, paragraph) {
    for (let index = sections.length - 1; index >= 0; index--) {
        if (sections[index].firstParagraph <= paragraph && sections[index].paragraphCount > 0) {
            return index;
        }
    }

    return 0;
}

/**
 * How far through the book a point in a section is, from 0 to 1.
 * @param {Outline} outline
 * @param {number} sectionIndex
 * @param {number} charactersInSection Characters of the section before the point.
 * @returns {number}
 */
export function progressOf(outline, sectionIndex, charactersInSection) {
    const section = outline.sections[sectionIndex];

    if (!section || outline.characterCount <= 0) {
        return 0;
    }

    const read = section.charactersBefore + Math.min(charactersInSection, section.characterCount);

    return Math.min(1, Math.max(0, read / outline.characterCount));
}

/**
 * Whether a position is the very start of the book, where the cover is shown first.
 * @param {Position} position
 * @returns {boolean}
 */
export function isStart(position) {
    return position.paragraph <= 0 && position.offset <= 0;
}
