// @ts-check
import { classify } from './gestures.js';
import { send } from './bridge.js';
import { Reader } from './reader.js';

/**
 * What the app calls on the page through <c>window.reader</c>.
 * @typedef {object} AppInterface
 * @property {(paragraph: number) => Promise<void>} goTo Jumps to a paragraph, e.g. a chapter.
 * @property {() => Promise<void>} reload Loads the book again after it was created anew.
 * @property {(settings: Partial<import('./settings.js').Settings>) => Promise<void>} applySettings Shows the text
 * with other reading settings.
 */

/**
 * Starts the reader page: wires touches, keys and window changes to the reader and offers the app
 * <c>window.reader</c> (see {@link AppInterface}).
 */
function start() {
    const reader = new Reader(element('viewport'), element('content'), {
        chapter: element('footer-chapter'),
        page: element('footer-page'),
        progress: element('footer-progress'),
    });

    /** @type {{ x: number, y: number, time: number } | null} */
    let touchStart = null;

    document.addEventListener('pointerdown', (event) => {
        touchStart = { x: event.clientX, y: event.clientY, time: event.timeStamp };
    });

    document.addEventListener('pointerup', (event) => {
        if (touchStart === null) {
            return;
        }

        const gesture = classify(touchStart, { x: event.clientX, y: event.clientY, time: event.timeStamp }, window.innerWidth);
        touchStart = null;
        act(reader, gesture);
    });

    document.addEventListener('keydown', (event) => {
        if (event.key === 'ArrowRight' || event.key === 'PageDown' || event.key === ' ') {
            act(reader, 'next');
        } else if (event.key === 'ArrowLeft' || event.key === 'PageUp') {
            act(reader, 'previous');
        }
    });

    let resizeTimer = 0;
    window.addEventListener('resize', () => {
        window.clearTimeout(resizeTimer);
        resizeTimer = window.setTimeout(() => reader.resize(), 150);
    });

    /** @type {{ reader?: AppInterface }} */ (/** @type {unknown} */ (window)).reader = {
        goTo: (paragraph) => reader.goTo(paragraph),
        reload: () => reader.reload(),
        applySettings: (settings) => reader.changeSettings(settings),
    };

    reader.open();
}

/**
 * @param {Reader} reader
 * @param {import('./gestures.js').Gesture} gesture
 */
function act(reader, gesture) {
    if (gesture === 'next') {
        reader.next();
    } else if (gesture === 'previous') {
        reader.previous();
    } else if (gesture === 'menu') {
        send({ type: 'menu' });
    }
}

/**
 * @param {string} id
 * @returns {HTMLElement}
 */
function element(id) {
    const found = document.getElementById(id);

    if (found === null) {
        throw new Error(`The page has no #${id}.`);
    }

    return found;
}

start();
