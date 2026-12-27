// @ts-check

/** Where the app serves the e-book: its outline and the files inside it. */
const BookBase = 'book/';

/**
 * Loads the outline of the book with the position to continue at.
 * @returns {Promise<import('./position.js').Outline>}
 */
export async function loadOutline() {
    const response = await fetch(`${BookBase}outline.json`, { cache: 'no-store' });

    if (!response.ok) {
        throw new Error(`Loading the book failed: ${response.status}`);
    }

    return /** @type {Promise<import('./position.js').Outline>} */ (response.json());
}

/**
 * Loads one document of the book and returns the nodes of its body, ready to be shown in this page. Links to
 * files of the book (the cover image) are pointed at the app.
 * @param {string} entry Path of the document inside the e-book.
 * @returns {Promise<Node[]>}
 */
export async function loadSection(entry) {
    const url = new URL(`${BookBase}entry/${entry}`, document.baseURI);
    const response = await fetch(url, { cache: 'no-store' });

    if (!response.ok) {
        throw new Error(`Loading ${entry} failed: ${response.status}`);
    }

    const parsed = new DOMParser().parseFromString(await response.text(), 'application/xhtml+xml');
    const body = parsed.querySelector('body');

    if (body === null) {
        throw new Error(`${entry} has no body.`);
    }

    for (const image of body.querySelectorAll('img')) {
        image.setAttribute('src', new URL(image.getAttribute('src') ?? '', url).href);
    }

    return Array.from(body.childNodes, (node) => document.importNode(node, true));
}

/**
 * Waits until the images of the content are decoded and the fonts are loaded, so the layout is final.
 * @param {HTMLElement} content
 */
export async function settle(content) {
    const images = Array.from(content.querySelectorAll('img'), (image) => image.decode().catch(() => undefined));

    await Promise.all(images);
    await document.fonts.ready;
}
