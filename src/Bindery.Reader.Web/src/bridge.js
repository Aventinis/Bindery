// @ts-check

/**
 * Messages from the page to the app, through the web view's bridge. Outside the app (e.g. in a desktop browser
 * while developing) they are only logged.
 * @param {{ type: string, paragraph?: number, offset?: number, progress?: number, message?: string }} message
 */
export function send(message) {
    const bridge = /** @type {{ HybridWebView?: { SendRawMessage(text: string): void } }} */ (/** @type {unknown} */ (window)).HybridWebView;

    if (bridge) {
        bridge.SendRawMessage(JSON.stringify(message));
    } else {
        console.debug('reader', message);
    }
}
