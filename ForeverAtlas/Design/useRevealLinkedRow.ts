// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';

/** Reveals the exact URL-selected row once live data renders it. Attach only to a matching, focusable row. */
export const useRevealLinkedRow = () => useCallback((row: HTMLElement | null) => {
    if (!row) return;
    row.focus({ preventScroll: true });
    row.scrollIntoView({ block: 'center', inline: 'nearest' });
}, []);
