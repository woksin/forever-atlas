// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, ReactNode, RefObject, useCallback, useLayoutEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, TableBody, TableCell, TableRow, Typography } from '@mui/material';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { designText } from './designText';

/** Rows a long table puts in the document at first, and adds per request (ADR 0197). */
export const rowWindowSize = 200;

export interface RowWindow<T> {
    /** The rows to render now. */
    shown: T[];
    /** How many rows there are in all, rendered or not. */
    total: number;
    showMore: () => void;
}

/**
 * Keeps a long table to a bounded number of rendered rows. It only decides what is drawn: callers filter, sort
 * and total over the full list first, so a search still finds every row and no figure is computed from a cut list.
 */
export const useRowWindow = <T,>(rows: T[], pageSize = rowWindowSize, scope = ''): RowWindow<T> => {
    const key = `${scope}:${pageSize}`;
    const [position, setPosition] = useState({ key, limit: pageSize });
    if (position.key !== key) setPosition({ key, limit: pageSize });
    const limit = position.key === key ? position.limit : pageSize;
    return {
        shown: rows.length > limit ? rows.slice(0, limit) : rows,
        total: rows.length,
        showMore: () => setPosition(current => ({ key, limit: (current.key === key ? current.limit : pageSize) + pageSize })),
    };
};

/** Says how many rows are drawn out of how many exist, and offers the next ones. Renders nothing when all are drawn. */
export const RowWindowFooter = <T,>({ rows }: { rows: RowWindow<T> }) => {
    const { rowWindow } = useTranslation(designText);
    const format = useMessageFormat();
    if (rows.shown.length >= rows.total) return null;
    return (
        <Box role='status' sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1, mt: 1 }}>
            <Typography variant='body2' color='text.secondary'>
                {format.fill(rowWindow.showing, { shown: rows.shown.length, total: rows.total })}
            </Typography>
            <Button size='small' onClick={rows.showMore}>{rowWindow.more}</Button>
        </Box>
    );
};

const estimatedHeight = 64;
const overscan = 240;
const initialHeight = 512;
const maximumMountedRows = 80;

export const rowViewportSx = { maxHeight: 'min(60dvh, 32rem)', overflow: 'auto', overflowAnchor: 'none' } as const;

const visibleRows = (offsets: number[], top: number, height: number, kept: number) => {
    const rowCount = offsets.length - 1;
    const boundary = offsets.findIndex(end => end > top - overscan);
    const first = boundary < 0 ? rowCount : Math.max(0, boundary - 1);
    const last = Math.max(first, Math.min(rowCount, first + maximumMountedRows));
    const mounted = new Set<number>();
    for (let index = first; index < last && offsets[index] < top + height + overscan; index++) mounted.add(index);
    if (kept >= 0) mounted.add(kept);

    let end = 0;
    const slots = [...mounted].sort((a, b) => a - b).map(index => {
        const before = offsets[index] - end;
        end = offsets[index + 1];
        return { index, before };
    });
    return { slots, after: offsets[rowCount] - end };
};

interface RowLayout {
    scope: string;
    keys: string[];
    offsets: number[];
}

const anchoredTop = (previous: RowLayout | null, layout: RowLayout, top: number) => {
    if (previous?.scope !== layout.scope) return 0;
    const anchor = previous.offsets.findIndex(offset => offset > top) - 1;
    if (anchor < 0) return top;
    const current = layout.keys.indexOf(previous.keys[anchor]);
    return current < 0 ? top : top + layout.offsets[current] - previous.offsets[anchor];
};

/** A measured window with spacers for rows outside it. A focused row (or active option) stays mounted. */
export const useViewportRows = (viewport: RefObject<HTMLElement | null>, keys: string[], scope: string, keptKey?: string) => {
    const [scrollTop, setScrollTop] = useState(0);
    const [height, setHeight] = useState(initialHeight);
    const [measurements, setMeasurements] = useState({ scope, heights: new Map<string, number>() });
    const previous = useRef<RowLayout>(null);
    const knownHeights = measurements.scope === scope ? measurements.heights : undefined;
    const offsets = [0];
    keys.forEach(key => offsets.push(offsets[offsets.length - 1] + (knownHeights?.get(key) ?? estimatedHeight)));
    const layout = { scope, keys, offsets };
    const top = anchoredTop(previous.current, layout, scrollTop);
    const onScroll = useCallback(() => setScrollTop(viewport.current?.scrollTop ?? 0), [viewport]);

    useLayoutEffect(() => {
        const element = viewport.current;
        if (!element) return;
        // Preserve the first visible row's position when estimates above it become measurements.
        if (element.scrollTop !== top) element.scrollTop = top;
        previous.current = layout;
        setScrollTop(element.scrollTop);
    });

    useLayoutEffect(() => {
        const element = viewport.current;
        if (!element) return;
        const rows = Array.from(element.querySelectorAll<HTMLElement>('[data-window-row]'));
        const measure = () => {
            setHeight(element.clientHeight || initialHeight);
            const heights = rows.map(row => [row.dataset.windowRow!, row.getBoundingClientRect().height] as const);
            setMeasurements(current => {
                const known = current.scope === scope ? current.heights : new Map<string, number>();
                const changed = heights.filter(([key, value]) => value > 0 && known.get(key) !== value);
                return changed.length > 0 ? { scope, heights: new Map([...known, ...changed]) } : current;
            });
        };
        const observer = new ResizeObserver(measure);
        observer.observe(element);
        rows.forEach(row => observer.observe(row));
        return () => observer.disconnect();
    });

    return { ...visibleRows(offsets, top, height, keptKey === undefined ? -1 : keys.indexOf(keptKey)), onScroll };
};

const TableSpace = ({ height, columns }: { height: number; columns: number }) => height > 0 && (
    <TableRow aria-hidden='true' sx={{ height, '&&': { p: 0, border: 0 } }}>
        <TableCell colSpan={columns} sx={{ '&&': { height, p: 0, border: 0 }, display: { xs: 'block !important', sm: 'table-cell' } }} />
    </TableRow>
);

interface VirtualTableBodyProps<T> {
    rows: T[];
    scope: string;
    columns: number;
    viewport: RefObject<HTMLElement | null>;
    rowKey: (row: T, index: number) => string;
    renderRow: (row: T, rowKey: string) => ReactNode;
}

/** Render normal table rows so column headings, responsive cards and existing row actions still work. */
export const VirtualTableBody = <T,>({ rows, scope, columns, viewport, rowKey, renderRow }: VirtualTableBodyProps<T>) => {
    const [focusedKey, setFocusedKey] = useState<string>();
    const keys = rows.map(rowKey);
    const window = useViewportRows(viewport, keys, scope, focusedKey);
    useLayoutEffect(() => {
        const element = viewport.current;
        if (!element) return;
        element.addEventListener('scroll', window.onScroll, { passive: true });
        return () => element.removeEventListener('scroll', window.onScroll);
    }, [viewport, window.onScroll]);
    useLayoutEffect(() => {
        if (focusedKey !== undefined && !keys.includes(focusedKey)) {
            if (document.activeElement === document.body) viewport.current?.focus({ preventScroll: true });
            setFocusedKey(undefined);
        }
    }, [focusedKey, keys, viewport]);
    return (
        <TableBody
            onFocus={event => setFocusedKey(event.target.closest<HTMLElement>('[data-window-row]')?.dataset.windowRow)}
            onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) setFocusedKey(undefined); }}
        >
            {window.slots.map(({ index, before }) => (
                <Fragment key={keys[index]}>
                    <TableSpace height={before} columns={columns} />
                    {renderRow(rows[index], keys[index])}
                </Fragment>
            ))}
            <TableSpace height={window.after} columns={columns} />
        </TableBody>
    );
};

export const usePageOffset = (scope: string) => {
    const [position, setPosition] = useState({ scope, offset: 0 });
    if (position.scope !== scope) setPosition({ scope, offset: 0 });
    return [position.scope === scope ? position.offset : 0, (offset: number) => setPosition({ scope, offset })] as const;
};

interface RowPageControlsProps {
    offset: number;
    limit: number;
    count: number;
    total?: number;
    hasNext: boolean;
    ready: boolean;
    setOffset: (offset: number) => void;
}

/** The controls stay mounted and focusable during page requests and at both ends of the list. */
export const RowPageControls = ({ offset, limit, count, total, hasNext, ready, setOffset }: RowPageControlsProps) => {
    const { rowWindow } = useTranslation(designText);
    const format = useMessageFormat();
    const start = count > 0 ? offset + 1 : 0;
    const end = count > 0 ? offset + count : 0;
    const previous = offset > 0;
    const next = ready && hasNext;
    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1, mt: 1 }}>
            <Typography role='status' variant='body2' color='text.secondary'>
                {ready && format.fill(total === undefined ? rowWindow.range : rowWindow.rangeWithTotal, { start, end, total: total ?? 0 })}
            </Typography>
            <Button size='small' aria-disabled={!previous} onClick={() => { if (previous) setOffset(Math.max(0, offset - limit)); }}>{rowWindow.previousPage}</Button>
            <Button size='small' aria-disabled={!next} onClick={() => { if (next) setOffset(offset + limit); }}>{rowWindow.nextPage}</Button>
        </Box>
    );
};
