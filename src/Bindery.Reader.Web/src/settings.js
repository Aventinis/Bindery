// @ts-check

/**
 * The reading settings (#16): how the page shows the text. The values here are names only; reader.css turns them
 * into fonts, spacing and colours. Kept free of the page's DOM so they can be tested with node.
 */

/**
 * @typedef {object} Settings
 * @property {number} fontSize Size of the body text in CSS pixels.
 * @property {'serif' | 'sans'} font
 * @property {'compact' | 'normal' | 'relaxed'} lineSpacing
 * @property {'narrow' | 'normal' | 'wide'} margins
 * @property {'day' | 'sepia' | 'night'} theme
 */

/**
 * The element the settings are set on: the page's root element, or a stand-in in tests.
 * @typedef {object} SettingsTarget
 * @property {Record<string, string | undefined>} dataset
 * @property {{ setProperty(name: string, value: string): void }} style
 */

export const MinFontSize = 14;
export const MaxFontSize = 30;

/** @type {Readonly<Settings>} */
export const DefaultSettings = Object.freeze({
    fontSize: 18,
    font: 'serif',
    lineSpacing: 'normal',
    margins: 'normal',
    theme: 'day',
});

const Fonts = ['serif', 'sans'];
const LineSpacings = ['compact', 'normal', 'relaxed'];
const Margins = ['narrow', 'normal', 'wide'];
const Themes = ['day', 'sepia', 'night'];

/**
 * Settings the page can show: unknown names fall back to the default, the font size stays within its range.
 * @param {Partial<Settings> | null | undefined} settings
 * @returns {Settings}
 */
export function normalize(settings) {
    const given = settings ?? {};

    return {
        fontSize: fontSizeOf(given.fontSize),
        font: /** @type {Settings['font']} */ (known(given.font, Fonts, DefaultSettings.font)),
        lineSpacing: /** @type {Settings['lineSpacing']} */ (known(given.lineSpacing, LineSpacings, DefaultSettings.lineSpacing)),
        margins: /** @type {Settings['margins']} */ (known(given.margins, Margins, DefaultSettings.margins)),
        theme: /** @type {Settings['theme']} */ (known(given.theme, Themes, DefaultSettings.theme)),
    };
}

/**
 * Whether going from one set of settings to another moves text to other pages. Only the colours do not.
 * @param {Settings} before
 * @param {Settings} after
 * @returns {boolean}
 */
export function changesLayout(before, after) {
    return before.fontSize !== after.fontSize
        || before.font !== after.font
        || before.lineSpacing !== after.lineSpacing
        || before.margins !== after.margins;
}

/**
 * Sets the settings on the page's root element, where reader.css picks them up.
 * @param {Settings} settings
 * @param {SettingsTarget} target
 */
export function applySettings(settings, target) {
    target.dataset.font = settings.font;
    target.dataset.spacing = settings.lineSpacing;
    target.dataset.margins = settings.margins;
    target.dataset.theme = settings.theme;
    target.style.setProperty('--font-size', `${settings.fontSize}px`);
}

/**
 * @param {unknown} value
 * @returns {number}
 */
function fontSizeOf(value) {
    if (typeof value !== 'number' || !Number.isFinite(value)) {
        return DefaultSettings.fontSize;
    }

    return Math.min(MaxFontSize, Math.max(MinFontSize, Math.round(value)));
}

/**
 * @param {unknown} value
 * @param {string[]} names
 * @param {string} fallback
 * @returns {string}
 */
function known(value, names, fallback) {
    return typeof value === 'string' && names.includes(value) ? value : fallback;
}
