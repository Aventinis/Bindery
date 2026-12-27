import assert from 'node:assert/strict';
import { test } from 'node:test';
import { firstIndex, isStart, pageCount, pageOf, progressOf, sectionOfParagraph } from '../src/position.js';

const sections = [
    { entry: 'OEBPS/cover.xhtml', label: null, firstParagraph: 0, paragraphCount: 0, charactersBefore: 0, characterCount: 0 },
    { entry: 'OEBPS/section-001.xhtml', label: 'Book', firstParagraph: 0, paragraphCount: 10, charactersBefore: 0, characterCount: 500 },
    { entry: 'OEBPS/section-002.xhtml', label: 'Chapter 1', firstParagraph: 10, paragraphCount: 30, charactersBefore: 500, characterCount: 1500 },
];

const outline = { title: 'Book', language: 'de', sections, characterCount: 2000, position: { paragraph: 0, offset: 0 } };

test('pageCount counts one page per column and gap', () => {
    // Columns of 316 px with 44 px gaps on a 360 px page: three columns are 3 * 316 + 2 * 44 wide.
    assert.equal(pageCount(3 * 316 + 2 * 44, 360, 44), 3);
    assert.equal(pageCount(316, 360, 44), 1);
});

test('pageCount never reports fewer than one page', () => {
    assert.equal(pageCount(0, 360, 44), 1);
    assert.equal(pageCount(1000, 0, 0), 1);
});

test('pageOf finds the page of a position, also a pixel short of the column', () => {
    assert.equal(pageOf(0, 360), 0);
    assert.equal(pageOf(359, 360), 1);
    assert.equal(pageOf(360, 360), 1);
    assert.equal(pageOf(725, 360), 2);
    assert.equal(pageOf(-5, 360), 0);
});

test('firstIndex finds where a test starts to hold', () => {
    assert.equal(firstIndex(10, (index) => index >= 7), 7);
    assert.equal(firstIndex(10, () => true), 0);
    assert.equal(firstIndex(10, () => false), 10);
    assert.equal(firstIndex(0, () => true), 0);
});

test('sectionOfParagraph skips the cover and finds later sections', () => {
    assert.equal(sectionOfParagraph(sections, 0), 1);
    assert.equal(sectionOfParagraph(sections, 9), 1);
    assert.equal(sectionOfParagraph(sections, 10), 2);
    assert.equal(sectionOfParagraph(sections, 5000), 2);
});

test('sectionOfParagraph falls back to the first section of a book without text', () => {
    assert.equal(sectionOfParagraph([sections[0]], 3), 0);
});

test('progressOf counts the characters before the point', () => {
    assert.equal(progressOf(outline, 1, 0), 0);
    assert.equal(progressOf(outline, 1, 500), 0.25);
    assert.equal(progressOf(outline, 2, 750), 0.625);
    assert.equal(progressOf(outline, 2, 99999), 1);
});

test('progressOf is zero for a book without text', () => {
    assert.equal(progressOf({ ...outline, characterCount: 0 }, 1, 10), 0);
    assert.equal(progressOf(outline, 7, 10), 0);
});

test('isStart is true only at the very start', () => {
    assert.equal(isStart({ paragraph: 0, offset: 0 }), true);
    assert.equal(isStart({ paragraph: 0, offset: 3 }), false);
    assert.equal(isStart({ paragraph: 1, offset: 0 }), false);
});
