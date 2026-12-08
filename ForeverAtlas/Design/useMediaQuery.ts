// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useSyncExternalStore } from 'react';

/** Named viewport breakpoints in pixels; they match the widths the layout was designed against (see docs/design/mobile.md). */
export const breakpoints = { sm: 600, md: 900 } as const;

export type Breakpoint = keyof typeof breakpoints;

const subscribeTo = (query: string) => (notify: () => void) => {
    const list = window.matchMedia(query);
    list.addEventListener('change', notify);
    return () => list.removeEventListener('change', notify);
};

/** Whether the media query matches, following changes to it. Renders as not matching where `matchMedia` is unavailable. */
export const useMediaQuery = (query: string): boolean =>
    useSyncExternalStore(
        useMemo(() => subscribeTo(query), [query]),
        () => window.matchMedia(query).matches,
        () => false);

/** The width queries of one breakpoint: `up` is at least that wide, `down` is narrower than it. */
export const breakpointQuery = {
    up: (breakpoint: Breakpoint) => `(min-width: ${breakpoints[breakpoint]}px)`,
    down: (breakpoint: Breakpoint) => `(max-width: ${breakpoints[breakpoint] - 0.05}px)`,
} as const;

/** Whether the viewport is at least as wide as the breakpoint (`sm` 600px, `md` 900px). */
export const useBreakpointUp = (breakpoint: Breakpoint): boolean => useMediaQuery(breakpointQuery.up(breakpoint));

/** Whether the viewport is narrower than the breakpoint. */
export const useBreakpointDown = (breakpoint: Breakpoint): boolean => useMediaQuery(breakpointQuery.down(breakpoint));
