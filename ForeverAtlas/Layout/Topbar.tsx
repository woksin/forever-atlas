// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, IconButton, Typography } from '@mui/material';
import { MdDarkMode, MdLightMode, MdMenu } from 'react-icons/md';
import { RealmClockHeader } from '../Agenda/RealmClock/Reading/RealmClock';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';
import { CommandPalette } from './Search/CommandPalette';
import { layoutText } from './layoutText';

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
    const { shell } = useTranslation(layoutText);
    const { mode, toggle } = useThemeMode();
    const toDark = mode === ThemeMode.Light;

    return (
        <Box component='header' sx={{ position: 'sticky', top: 0, zIndex: 4, height: { xs: 56, md: 64 }, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: { xs: 0.75, md: 1.5 }, px: { xs: 1, sm: 2, md: 3.25 }, bgcolor: 'color-mix(in srgb, var(--atlas-canvas) 95%, transparent)', backdropFilter: 'blur(14px)', borderBottom: '1px solid var(--atlas-border)' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: { xs: 0.5, md: 1.25 }, minWidth: 0, overflow: 'hidden' }}>
                {showMenuButton && (
                    <IconButton onClick={onMenuClick} aria-label={shell.openNavigation} edge='start'><MdMenu /></IconButton>
                )}
                <Typography component='span' sx={{ fontSize: 12, color: 'text.secondary', display: { xs: 'none', sm: 'inline' } }}>{shell.workspace}</Typography>
                {workspaceSelector ?? <Typography component='span' sx={{ fontSize: 13, color: 'text.secondary' }}>{shell.noWorkspace}</Typography>}
                {workspaceContext && <Typography component='span' sx={{ fontSize: 12, color: 'text.secondary', display: { xs: 'none', lg: 'inline' }, whiteSpace: 'nowrap' }}>{workspaceContext}</Typography>}
            </Box>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: { xs: 0.75, md: 1.25 }, flexShrink: 0 }}>
                {demoBadge}
                <RealmClockHeader />
                <CommandPalette />
                <IconButton onClick={toggle} aria-label={toDark ? shell.switchToDark : shell.switchToLight} sx={{ border: '1px solid var(--atlas-border)', borderRadius: '8px' }}>
                    {toDark ? <MdDarkMode /> : <MdLightMode />}
                </IconButton>
            </Box>
        </Box>
    );
};
