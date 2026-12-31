// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLayoutEffect, useRef, type Ref, type TableHTMLAttributes } from 'react';
import './NativeCardTable.css';

/**
 * How the table reads below 600px:
 * - `cards`: each body row becomes a stacked card and every cell shows its column header (`data-label`).
 * - `brief`: like `cards`, but the row title comes first on its own line and the short values follow beside each other.
 *   The title is the `th scope='row'`, or the cell marked with `native-card-table__title`. Mark a cell with only a
 *   button with `native-card-table__action` to place it at the end of the line.
 * - `rows`: for tables without a header row; rows become blocks and cells stack full width.
 * - `scroll`: the table keeps a 560px minimum width and scrolls sideways inside its region.
 */
export type NativeCardTableLayout = 'cards' | 'brief' | 'rows' | 'scroll';

export type NativeCardTableDensity = 'compact' | 'standard' | 'relaxed';

export interface NativeCardTableProps extends Omit<TableHTMLAttributes<HTMLTableElement>, 'aria-label' | 'aria-labelledby'> {
    /** Accessible name of the table; copied to the scroll region. Provide this or `aria-labelledby`. */
    'aria-label'?: string;
    /** Id of the visible element naming the table; copied to the scroll region. */
    'aria-labelledby'?: string;
    /** Mobile layout. Defaults to `cards`. */
    layout?: NativeCardTableLayout;
    /** Pin the first column while scrolling (only in the `scroll` layout). Defaults to true. */
    stickyFirstColumn?: boolean;
    /** Overrides the density set on the root (`data-density`) for this table only. */
    density?: NativeCardTableDensity;
    /** Re-label rows added or removed after the first paint (filters, paging, expanding rows). */
    observeRows?: boolean;
    /** Class for the scroll region wrapper. */
    regionClassName?: string;
    /**
     * Ref to the scroll region element. A table that windows its rows passes it as the viewport, so the region is the
     * one keyboard scroll region. Style its height and overflow through `regionClassName`.
     */
    regionRef?: Ref<HTMLDivElement>;
    /** Sets `aria-busy` on the scroll region while its rows are loading. */
    regionBusy?: boolean;
}

/**
 * Copies each column header onto the body cells of `element` as `data-label`. The last header row supplies the
 * labels. Cells under an empty header stay unlabelled, and rows whose cell count differs from the header (spanning
 * cells) or that are `aria-hidden` are left as they are.
 */
export const labelTableRows = (element: HTMLTableElement, labels: readonly string[]) => {
    for (const body of Array.from(element.tBodies)) {
        for (const row of Array.from(body.rows)) {
            if (row.cells.length !== labels.length || row.getAttribute('aria-hidden') === 'true') continue;
            Array.from(row.cells).forEach((cell, index) => {
                if (labels[index]) cell.setAttribute('data-label', labels[index]);
                else cell.removeAttribute('data-label');
            });
        }
    }
};

/** The trimmed text of each cell in the last header row, or undefined when the table has no header row. */
export const readColumnLabels = (element: HTMLTableElement): string[] | undefined => {
    const headerRow = element.tHead?.rows[element.tHead.rows.length - 1];
    return headerRow ? Array.from(headerRow.cells).map(cell => cell.textContent?.trim() ?? '') : undefined;
};

/**
 * A native table in a keyboard-scrollable region, with responsive card, row and scroll layouts.
 * Children are native `thead`/`tbody`/`tr`/`th`/`td` (`th scope='col'` in the header, `th scope='row'` for a cell
 * that names its row). Below 600px the layout chosen by `layout` applies; from 600px up the table is unchanged.
 */
export const NativeCardTable = ({
    layout = 'cards', stickyFirstColumn = true, density, observeRows, regionClassName, regionRef, regionBusy, className, children,
    'aria-label': ariaLabel, 'aria-labelledby': ariaLabelledBy, ...props
}: NativeCardTableProps) => {
    const table = useRef<HTMLTableElement>(null);

    useLayoutEffect(() => {
        const element = table.current;
        if (!element || (layout !== 'cards' && layout !== 'brief')) return;
        const labels = readColumnLabels(element);
        if (!labels) return;
        labelTableRows(element, labels);
        if (!observeRows) return;
        const observer = new MutationObserver(() => labelTableRows(element, labels));
        observer.observe(element, { childList: true, subtree: true });
        return () => observer.disconnect();
    });

    return (
        <div className={regionClassName ? `native-card-table-region ${regionClassName}` : 'native-card-table-region'}
            ref={regionRef} role='region' tabIndex={0} aria-busy={regionBusy} aria-label={ariaLabel} aria-labelledby={ariaLabelledBy}>
            <table {...props} ref={table} className={className ? `native-card-table ${className}` : 'native-card-table'}
                aria-label={ariaLabel} aria-labelledby={ariaLabelledBy}
                data-layout={layout} data-sticky-first={layout === 'scroll' && stickyFirstColumn ? 'true' : undefined} data-density={density}>
                {children}
            </table>
        </div>
    );
};
