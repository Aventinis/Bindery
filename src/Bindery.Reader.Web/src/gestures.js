// @ts-check

/** Least horizontal movement in CSS pixels that counts as a swipe. */
const SwipeDistance = 40;

/** Most movement in CSS pixels that still counts as a tap. */
const TapSlop = 12;

/** Longest touch in milliseconds that still counts as a tap. */
const TapDuration = 600;

/** Share of the width at each side where a tap turns the page. */
const SideZone = 0.3;

/**
 * @typedef {'next' | 'previous' | 'menu' | null} Gesture
 */

/**
 * What a touch from start to end means: a swipe or a tap at the side turns the page, a tap in the middle shows the
 * menu; anything else is ignored.
 * @param {{ x: number, y: number, time: number }} start
 * @param {{ x: number, y: number, time: number }} end
 * @param {number} width Width of the page.
 * @returns {Gesture}
 */
export function classify(start, end, width) {
    const dx = end.x - start.x;
    const dy = end.y - start.y;

    if (Math.abs(dx) >= SwipeDistance && Math.abs(dx) > Math.abs(dy)) {
        return dx < 0 ? 'next' : 'previous';
    }

    if (Math.abs(dx) > TapSlop || Math.abs(dy) > TapSlop || end.time - start.time > TapDuration) {
        return null;
    }

    if (end.x < width * SideZone) {
        return 'previous';
    }

    if (end.x > width * (1 - SideZone)) {
        return 'next';
    }

    return 'menu';
}
