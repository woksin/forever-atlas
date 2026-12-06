// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SxProps, Theme } from '@mui/material';

/** Panel padding that tightens below `sm` (see docs/design/mobile.md). */
export const panelPadding = { xs: 1.5, sm: 2 } as const;

/**
 * For wide tables inside a `TableContainer` (which scrolls horizontally): keeps a readable minimum width
 * below `sm` and pins the first column so the row label stays visible while scrolling.
 */
export const scrollTableSx: SxProps<Theme> = {
    minWidth: { xs: 560, sm: 0 },
    '& th:first-of-type, & td:first-of-type': {
        position: { xs: 'sticky', sm: 'static' },
        left: 0,
        zIndex: 1,
        bgcolor: 'background.paper',
    },
};

/** Children that are text fields or buttons go full width on `xs` and keep their natural width from `sm`. */
export const stackedFormSx: SxProps<Theme> = {
    '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } },
};

/**
 * Below `sm`, a table laid out with `CardTable` collapses each body row to a stacked card: the header row is
 * visually hidden and every cell shows its column header (copied into `data-label`) beside the value.
 * From `sm` up the table is unchanged.
 */
export const cardTableSx: SxProps<Theme> = theme => ({
    [theme.breakpoints.down('sm')]: {
        display: 'block',
        minWidth: 0,
        '& thead': { position: 'absolute', width: 1, height: 1, overflow: 'hidden', clip: 'rect(0 0 0 0)', whiteSpace: 'nowrap' },
        '& tbody': { display: 'block' },
        '& tbody tr': { display: 'block', borderBottom: '1px solid var(--atlas-border)', py: 0.5, '&:last-of-type': { borderBottom: 0 } },
        '& tbody td, & tbody th': {
            display: 'flex', justifyContent: 'space-between', alignItems: 'baseline', gap: 2, textAlign: 'right !important',
            border: 0, position: 'static', minWidth: 0, overflowWrap: 'anywhere',
        },
        '& tbody td:empty, & tbody th:empty': { display: 'none' },
        '& tbody td[data-label]::before, & tbody th[data-label]::before': {
            content: 'attr(data-label)', flex: '0 0 40%', textAlign: 'left', color: theme.palette.text.secondary, fontWeight: 600,
        },
    },
});

/**
 * For tables without a header row (nothing to label): below `sm` each row becomes a block and each cell stacks
 * full width, left aligned, so mixed text, chips and action buttons read top to bottom. Add to `CardTable` or `Table`.
 */
export const stackedRowsSx: SxProps<Theme> = theme => ({
    [theme.breakpoints.down('sm')]: {
        display: 'block',
        minWidth: 0,
        '& tbody': { display: 'block' },
        '& tbody tr': { display: 'block', borderBottom: '1px solid var(--atlas-border)', py: 0.5, '&:last-of-type': { borderBottom: 0 } },
        '& tbody td, & tbody th': { display: 'block', width: 'auto !important', textAlign: 'left', border: 0, py: 0.5, overflowWrap: 'anywhere' },
        '& tbody td:empty, & tbody th:empty': { display: 'none' },
        '& tbody td .MuiButton-root': { minHeight: 44 },
        '& tbody td > .MuiBox-root': { flexWrap: 'wrap' },
    },
});

/**
 * Below `sm` the primary action of a screen sticks just above the bottom tab bar (see `StickyPrimaryAction`);
 * from `sm` up it is a plain box. No animation, so reduced-motion needs no special case.
 */
export const stickyPrimaryActionSx: SxProps<Theme> = theme => ({
    [theme.breakpoints.down('sm')]: {
        position: 'sticky',
        bottom: 'calc(4.5rem + env(safe-area-inset-bottom))',
        zIndex: 4,
        py: 1,
        bgcolor: 'background.default',
        '& > .MuiButton-root': { width: '100%', minHeight: 44 },
    },
});
