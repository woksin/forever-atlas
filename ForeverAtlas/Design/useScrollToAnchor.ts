// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';

const settlingMilliseconds = 10_000;
const userInput = ['wheel', 'touchstart', 'pointerdown', 'keydown'] as const;

/**
 * Scrolls to the section with this id when the address points at it. Sections above it may still be loading and
 * push it down, so it is scrolled to again while the page grows, until the user does something or the page has settled.
 */
export const useScrollToAnchor = (id: string) => {
    const { hash, key } = useLocation();
    useEffect(() => {
        if (hash !== `#${id}`) return;
        const scroll = () => document.getElementById(id)?.scrollIntoView();
        const growth = new ResizeObserver(scroll);
        const settled = new AbortController();
        const stop = () => {
            growth.disconnect();
            settled.abort();
        };
        const timer = setTimeout(stop, settlingMilliseconds);
        for (const name of userInput) window.addEventListener(name, stop, { passive: true, signal: settled.signal });
        scroll();
        growth.observe(document.body);
        return () => {
            clearTimeout(timer);
            stop();
        };
    }, [hash, key, id]);
};
