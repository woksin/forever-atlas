// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Box } from '@mui/material';
import { stickyPrimaryActionSx } from './responsive';

/**
 * Wraps a screen's primary action. Below `sm` it sticks above the bottom tab bar so the action stays reachable
 * while the page scrolls; from `sm` up it renders in place, unchanged.
 */
export const StickyPrimaryAction = ({ children }: { children: ReactNode }) => (
    <Box className='atlas-no-print atlas-sticky-primary-action' sx={stickyPrimaryActionSx}>{children}</Box>
);
