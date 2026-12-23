type LeavingWindow = Pick<Window, 'addEventListener'>;

/**
 * Closes live update connections when the page is left, and reconnects them when the browser's Back button restores it.
 * A left page can otherwise stay cached with its connection open. Browsers allow about six connections per
 * site, so a few page loads would leave none for the next page.
 */
export const closeLiveConnectionsOnLeave = (
    window: LeavingWindow,
    open: (url: string) => EventSource = url => new EventSource(url)
) => {
    const sources = new Set<EventSource>();
    window.addEventListener('pagehide', () => sources.forEach(source => source.close()));
    window.addEventListener('pageshow', event => {
        if (!event.persisted) return;
        // Arc reconnects its current source on an error and ignores one from a source it has replaced.
        const left = [...sources];
        sources.clear();
        left.forEach(source => source.dispatchEvent(new Event('error')));
    });
    return (url: string): EventSource => {
        // Arc closes a source before it replaces it.
        sources.forEach(source => { if (source.readyState === source.CLOSED) sources.delete(source); });
        const source = open(url);
        sources.add(source);
        return source;
    };
};
