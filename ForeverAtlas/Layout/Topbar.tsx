// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Box, IconButton, InputBase, Typography } from '@mui/material';
import { MdDarkMode, MdLightMode, MdMenu, MdSearch } from 'react-icons/md';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';

export interface TopbarProps {
    /** Shows the menu button that opens the navigation drawer (below the 1024px breakpoint). */
    showMenuButton: boolean;
    onMenuClick: () => void;
    /** Slot for the workspace selector (bound by the Workspaces slice). */
    workspaceSelector?: ReactNode;
    /** Slot for the selected workspace's region/ruleset summary. */
    workspaceContext?: ReactNode;
    /** Slot for the "Demo data" badge; render only for a demo workspace. */
    demoBadge?: ReactNode;
}

export const Topbar = ({ showMenuButton, onMenuClick, workspaceSelector, workspaceContext, demoBadge }: TopbarProps) => {
    const { mode, toggle } = useThemeMode();
    const toDark = mode === ThemeMode.Light;

    return (
        <Box component='header' sx={{ position: 'sticky', top: 0, zIndex: 4, height: 64, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 1.5, px: { xs: 2, md: 3.25 }, bgcolor: 'color-mix(in srgb, var(--atlas-canvas) 95%, transparent)', backdropFilter: 'blur(14px)', borderBottom: '1px solid var(--atlas-border)' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, minWidth: 0 }}>
                {showMenuButton && (
                    <IconButton onClick={onMenuClick} aria-label='Open navigation' edge='start'><MdMenu /></IconButton>
                )}
                <Typography component='span' sx={{ fontSize: 12, color: 'text.secondary', display: { xs: 'none', sm: 'inline' } }}>Workspace</Typography>
                {workspaceSelector ?? <Typography component='span' sx={{ fontSize: 13, color: 'text.secondary' }}>No workspace selected</Typography>}
                {workspaceContext && <Typography component='span' sx={{ fontSize: 12, color: 'text.secondary', display: { xs: 'none', lg: 'inline' }, whiteSpace: 'nowrap' }}>{workspaceContext}</Typography>}
            </Box>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25 }}>
                {demoBadge}
                <InputBase
                    disabled
                    placeholder='Search (planned)'
                    slotProps={{ input: { 'aria-label': 'Search — planned, not yet available' } }}
                    startAdornment={<MdSearch aria-hidden='true' style={{ marginRight: 8 }} />}
                    endAdornment={<Box component='kbd' aria-hidden='true' sx={{ ml: 1, px: 0.75, border: '1px solid var(--atlas-border)', borderRadius: '4px', fontSize: 10, fontFamily: 'inherit' }}>Ctrl K</Box>}
                    sx={{ display: { xs: 'none', sm: 'flex' }, minWidth: 220, px: 1.25, py: 0.5, fontSize: 13, bgcolor: 'background.paper', border: '1px solid var(--atlas-border)', borderRadius: '8px', color: 'text.disabled' }}
                />
                <IconButton onClick={toggle} aria-label={toDark ? 'Switch to dark theme' : 'Switch to light theme'} sx={{ border: '1px solid var(--atlas-border)', borderRadius: '8px' }}>
                    {toDark ? <MdDarkMode /> : <MdLightMode />}
                </IconButton>
            </Box>
        </Box>
    );
};
