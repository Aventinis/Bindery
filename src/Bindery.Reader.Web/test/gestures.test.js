import assert from 'node:assert/strict';
import { test } from 'node:test';
import { classify } from '../src/gestures.js';

const width = 400;

/**
 * @param {number} x
 * @param {number} y
 * @param {number} time
 */
function at(x, y, time = 0) {
    return { x, y, time };
}

test('a swipe to the left turns to the next page', () => {
    assert.equal(classify(at(300, 200), at(150, 210, 200), width), 'next');
});

test('a swipe to the right turns back', () => {
    assert.equal(classify(at(100, 200), at(260, 190, 200), width), 'previous');
});

test('a mostly vertical movement is ignored', () => {
    assert.equal(classify(at(200, 100), at(250, 400, 200), width), null);
});

test('taps at the sides turn the page', () => {
    assert.equal(classify(at(40, 300), at(42, 302, 100), width), 'previous');
    assert.equal(classify(at(380, 300), at(379, 300, 100), width), 'next');
});

test('a tap in the middle opens the menu', () => {
    assert.equal(classify(at(200, 300), at(203, 298, 100), width), 'menu');
});

test('a long press is no tap', () => {
    assert.equal(classify(at(200, 300), at(200, 300, 900), width), null);
});

test('a short drag is neither tap nor swipe', () => {
    assert.equal(classify(at(200, 300), at(225, 300, 100), width), null);
});
