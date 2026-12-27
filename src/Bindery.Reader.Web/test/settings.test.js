import assert from 'node:assert/strict';
import { test } from 'node:test';
import { applySettings, changesLayout, DefaultSettings, MaxFontSize, MinFontSize, normalize } from '../src/settings.js';

/** A stand-in for the page's root element. */
function target() {
    /** @type {Map<string, string>} */
    const properties = new Map();

    return {
        /** @type {Record<string, string | undefined>} */
        dataset: {},
        style: {
            /**
             * @param {string} name
             * @param {string} value
             */
            setProperty(name, value) {
                properties.set(name, value);
            },
        },
        properties,
    };
}

test('normalize keeps valid settings', () => {
    const settings = { fontSize: 24, font: 'sans', lineSpacing: 'relaxed', margins: 'wide', theme: 'night' };

    assert.deepEqual(normalize(settings), settings);
});

test('normalize gives the defaults for missing settings', () => {
    assert.deepEqual(normalize(undefined), DefaultSettings);
    assert.deepEqual(normalize({}), DefaultSettings);
});

test('normalize replaces unknown names with their default', () => {
    const settings = normalize(/** @type {any} */ ({ font: 'comic', lineSpacing: 2, margins: null, theme: 'dusk' }));

    assert.deepEqual(settings, DefaultSettings);
});

test('normalize keeps the font size in range', () => {
    assert.equal(normalize({ fontSize: 2 }).fontSize, MinFontSize);
    assert.equal(normalize({ fontSize: 99 }).fontSize, MaxFontSize);
    assert.equal(normalize({ fontSize: Number.NaN }).fontSize, DefaultSettings.fontSize);
    assert.equal(normalize({ fontSize: 19.6 }).fontSize, 20);
});

test('changesLayout is false when only the colours change', () => {
    assert.equal(changesLayout(DefaultSettings, { ...DefaultSettings, theme: 'night' }), false);
});

test('changesLayout is true when the text takes other space', () => {
    assert.equal(changesLayout(DefaultSettings, { ...DefaultSettings, fontSize: 20 }), true);
    assert.equal(changesLayout(DefaultSettings, { ...DefaultSettings, font: 'sans' }), true);
    assert.equal(changesLayout(DefaultSettings, { ...DefaultSettings, lineSpacing: 'compact' }), true);
    assert.equal(changesLayout(DefaultSettings, { ...DefaultSettings, margins: 'wide' }), true);
});

test('applySettings sets the names and the font size on the root element', () => {
    const root = target();

    applySettings({ fontSize: 22, font: 'sans', lineSpacing: 'compact', margins: 'narrow', theme: 'sepia' }, root);

    assert.deepEqual(root.dataset, { font: 'sans', spacing: 'compact', margins: 'narrow', theme: 'sepia' });
    assert.equal(root.properties.get('--font-size'), '22px');
});
