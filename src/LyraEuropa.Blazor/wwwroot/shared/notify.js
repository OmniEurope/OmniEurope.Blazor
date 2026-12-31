// The one call from the page to .NET that tolerates a lost circuit (the scripts of the focus engine,
// the HTML editor, the preferences watcher, ...).

// The element Blazor Server shows while its connection is lost (the reconnection options' default id):
// either the host's own element, whose state classes ASP.NET Core documents, or, when the host has
// none, the default display Blazor adds itself, an open shadow root holding its overlay.
const ReconnectId = 'components-reconnect-modal';
const DownClasses = [
    'components-reconnect-show',
    'components-reconnect-retrying',
    'components-reconnect-failed',
    'components-reconnect-paused',
    'components-reconnect-resume-failed',
    'components-reconnect-rejected',
    // The overlay of the default display while it is shown.
    'components-reconnect-visible'
];

function reconnectIndicator() {
    const host = globalThis.document?.getElementById?.(ReconnectId);
    if (!host) {
        return null;
    }

    return host.shadowRoot?.querySelector('.components-reconnect-overlay') ?? host;
}

// True while Blazor Server shows its connection as lost. A call made then never reaches .NET, and the
// send Blazor attempts is rejected inside its own script, out of reach of any catch here: the browser
// reports it as an uncaught rejection. WebAssembly and Hybrid hosts have no such element: never down.
export function circuitDown() {
    const indicator = reconnectIndicator();
    return indicator !== null && DownClasses.some(name => indicator.classList.contains(name));
}

// Runs the callback once the connection is back: at once when it is not down, otherwise when the
// reconnection display leaves its lost state. A connection never restored (the page reloads) never runs
// it. Returns a function that stops waiting.
export function whenCircuitBack(callback) {
    const indicator = reconnectIndicator();
    if (indicator === null || !circuitDown()) {
        callback();
        return () => { };
    }

    const observer = new MutationObserver(() => {
        if (!circuitDown()) {
            observer.disconnect();
            callback();
        }
    });
    observer.observe(indicator, { attributes: true, attributeFilter: ['class'] });
    return () => observer.disconnect();
}

// Runs the callback once, when the page next shows the connection as lost. The default display joins the page only at
// the first loss: the children of the body are watched for it. Returns a function that stops watching.
export function whenCircuitLost(callback) {
    const observer = new MutationObserver(() => {
        if (circuitDown()) {
            observer.disconnect();
            callback();
        }
    });
    const indicator = reconnectIndicator();
    if (indicator === null) {
        observer.observe(document.body, { childList: true });
    } else {
        observer.observe(indicator, { attributes: true, attributeFilter: ['class'] });
    }

    return () => observer.disconnect();
}

// The refusal of a call to .NET: almost always the circuit went away during the call, or the component
// released its reference first, which leaves nobody to tell and is no error of the page. It is reported at
// the debug level (hidden by default) with the method and the error, so any other cause stays visible to
// whoever looks, and it is never thrown nor left unhandled.
export function reportRefused(method, error) {
    console.debug(`[LyraEuropa] the call to .NET ${method} was refused (component released or circuit gone):`, error);
}

// Tells .NET about an event of the page. While the connection is lost the call is not made at all (it
// could not arrive, and Blazor would report its failed send as uncaught); otherwise a refusal (the circuit
// gone, or the component already released) is reported by reportRefused. Returns true when the call was
// made. Every script of the package calls .NET through this function or invokeDotNet below.
export function notify(dotnet, method, ...args) {
    if (circuitDown()) {
        return false;
    }

    invokeDotNet(dotnet, method, ...args);
    return true;
}

// The call itself, for a caller that already checked circuitDown(): a reference already disposed throws
// at once, a call refused later rejects; both are reported, neither escapes. Returns a promise fulfilled once the call
// was answered or refused; it stays pending when the connection was lost meanwhile.
export async function invokeDotNet(dotnet, method, ...args) {
    try {
        await dotnet.invokeMethodAsync(method, ...args);
    } catch (error) {
        reportRefused(method, error);
    }
}
