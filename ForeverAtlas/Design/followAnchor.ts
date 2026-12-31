// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const settlingMilliseconds = 10_000;
const userInput = ['wheel', 'touchstart', 'pointerdown', 'keydown'] as const;

const openSections = (section: HTMLElement) => {
    for (let element: HTMLElement | null = section; element; element = element.parentElement) {
        if (element.tagName === 'DETAILS') (element as HTMLDetailsElement).open = true;
    }
};

/**
 * Scrolls to the section with this id, now or once it appears. Sections above it may still be loading and push it
 * down, so it is scrolled to again while the page grows, until the user does something or the page has settled.
 * A closed section is opened first, together with any closed section around it.
 * A section with tabindex -1 also gets keyboard focus, once: moving focus again would interrupt a screen reader.
 * Returns a function that stops following.
 */
export const followAnchor = (id: string) => {
    let focused = false;
    const follow = () => {
        const section = document.getElementById(id);
        if (!section) return;
        openSections(section);
        section.scrollIntoView();
        if (focused) return;
        focused = true;
        if (section.tabIndex === -1) section.focus({ preventScroll: true });
    };
    const growth = new ResizeObserver(follow);
    const listeners = new AbortController();
    const stop = () => {
        clearTimeout(timer);
        growth.disconnect();
        listeners.abort();
    };
    const timer = setTimeout(stop, settlingMilliseconds);
    for (const name of userInput) window.addEventListener(name, stop, { passive: true, signal: listeners.signal });
    follow();
    growth.observe(document.body);
    return stop;
};
