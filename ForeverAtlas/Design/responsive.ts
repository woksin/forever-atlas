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
