// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';
import './ScrollMenu.css';

const current = '.atlas-scroll-menu [aria-selected="true"], .atlas-scroll-menu [aria-current="page"]';

/** Scrolls the menu only, so the page stays where it is and nothing animates. */
const reveal = (menu: Element, item: Element) => {
    const bounds = menu.getBoundingClientRect();
    const box = item.getBoundingClientRect();
    const padding = Number.parseFloat(getComputedStyle(menu).paddingInlineStart) || 0;
    if (box.left < bounds.left + padding) menu.scrollLeft -= bounds.left + padding - box.left;
    else if (box.right > bounds.right - padding) menu.scrollLeft += box.right - bounds.right + padding;
};

/**
 * A ref for an element holding an `atlas-scroll-menu`, keeping its current item in view on load and on change.
 * The DOM is watched because the tabs can appear after the holder has mounted.
 */
export const useCurrentInView = () => useCallback((holder: HTMLElement | null) => {
    if (!holder) return;
    let shown: Element | null = null;
    const show = () => {
        const item = holder.querySelector(current);
        const menu = item?.closest('.atlas-scroll-menu');
        // Only on a change, so that later updates never undo the player's own scrolling.
        if (!item || !menu || item === shown) return;
        shown = item;
        reveal(menu, item);
    };
    const observer = new MutationObserver(show);
    observer.observe(holder, { subtree: true, childList: true, attributeFilter: ['aria-selected', 'aria-current'] });
    show();
    return () => observer.disconnect();
}, []);
