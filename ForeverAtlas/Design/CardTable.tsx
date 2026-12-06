// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLayoutEffect, useRef } from 'react';
import { Table, TableProps } from '@mui/material';
import { cardTableSx } from './responsive';

/**
 * Shared responsive table: a regular MUI `Table` from `sm` up, stacked cards below it (see `cardTableSx`).
 * Column headers are copied onto the body cells as `data-label` so each card line stays labelled; cells under an
 * empty header (action columns) stay unlabelled, and rows with spanning cells are left as they are.
 */
export const CardTable = ({ sx, children, observeRows, ...props }: TableProps & { observeRows?: boolean }) => {
    const table = useRef<HTMLTableElement>(null);

    useLayoutEffect(() => {
        const element = table.current;
        if (!element) return;
        const headerRow = element.tHead?.rows[element.tHead.rows.length - 1];
        if (!headerRow) return;
        const labels = Array.from(headerRow.cells).map(cell => cell.textContent?.trim() ?? '');
        const labelRows = () => {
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
        labelRows();
        if (!observeRows) return;
        const observer = new MutationObserver(labelRows);
        observer.observe(element, { childList: true, subtree: true });
        return () => observer.disconnect();
    });

    return (
        <Table ref={table} {...props} sx={[cardTableSx, ...(Array.isArray(sx) ? sx : [sx])]}>
            {children}
        </Table>
    );
};
