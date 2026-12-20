// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useEffectEvent } from 'react';

interface ListKeyboardNavigation {
    /** Off when the user turned character-key shortcuts off. */
    enabled: boolean;
    /** True while a dialog owns the keyboard. */
    suspended: boolean;
    /** True while the event comes from a field or dialog, where plain keys belong to the user. */
    ignores: (event: KeyboardEvent) => boolean;
}

const rowsOf = (table: HTMLTableElement) => Array.from(table.tBodies).flatMap(body => Array.from(body.rows))
    .filter(row => row.getAttribute('aria-hidden') !== 'true' && !row.hidden);

/** The table that currently holds focus: focus on a row or cell, or on the scroll region that wraps one table. */
const focusedTable = (): { table: HTMLTableElement; row?: HTMLTableRowElement } | undefined => {
    const active = document.activeElement;
    if (!(active instanceof HTMLElement)) return undefined;
    const table = active.closest('table');
    if (table) return { table, row: active.closest('tr') ?? undefined };
    const wrapped = active.querySelectorAll('table');
    return wrapped.length === 1 ? { table: wrapped[0] } : undefined;
};

const selectRow = (row: HTMLTableRowElement) => {
    row.tabIndex = -1;
    row.focus();
    row.scrollIntoView?.({ block: 'nearest' });
};

const actionOf = (row: HTMLTableRowElement) => row.querySelector<HTMLElement>('a[href], button:not([disabled])');

/**
 * j/k move a focused row through the table that has focus, Enter activates the row's first link or button and Esc
 * leaves the row for the table. Nothing happens unless a table already has focus, so screen-reader keys stay free.
 */
export const useListKeyboardNavigation = ({ enabled, suspended, ignores }: ListKeyboardNavigation) => {
    const isIgnored = useEffectEvent(ignores);

    useEffect(() => {
        if (!enabled || suspended) return;
        const handleKey = (event: KeyboardEvent) => {
            if (event.altKey || event.ctrlKey || event.metaKey || event.repeat || event.defaultPrevented || event.isComposing || isIgnored(event)) return;
            const focused = focusedTable();
            if (!focused) return;
            const { table, row } = focused;
            if (event.key === 'Enter' || event.key === 'Escape') {
                // Only the row itself is handled; a focused link or button keeps its own Enter.
                if (!row || document.activeElement !== row) return;
                if (event.key === 'Escape') {
                    row.blur();
                    table.closest<HTMLElement>('[tabindex]')?.focus();
                } else {
                    const action = actionOf(row);
                    if (!action) return;
                    action.click();
                }
                event.preventDefault();
                return;
            }
            if (event.key !== 'j' && event.key !== 'k') return;
            const rows = rowsOf(table);
            if (!rows.length) return;
            const current = row ? rows.indexOf(row) : -1;
            const next = event.key === 'j' ? Math.min(rows.length - 1, current + 1) : Math.max(0, current < 0 ? 0 : current - 1);
            selectRow(rows[next]);
            event.preventDefault();
        };
        window.addEventListener('keydown', handleKey);
        return () => window.removeEventListener('keydown', handleKey);
    }, [enabled, suspended]);
};
