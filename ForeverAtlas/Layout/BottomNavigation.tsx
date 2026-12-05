// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { BottomNavigation as MuiBottomNavigation, BottomNavigationAction, Paper } from '@mui/material';
import { MdMoreHoriz } from 'react-icons/md';
import { Link, useLocation } from 'react-router-dom';
import { useNavigation } from './navigation';
import { layoutText } from './layoutText';

/** Routes pinned to the narrow-screen tab bar, in order; everything else (and saved views) lives behind More. */
export const bottomNavigationPaths: readonly string[] = ['/today', '/agenda', '/inventory', '/market'];

export interface BottomNavigationProps {
    /** Opens the sidebar drawer. */
    onMore: () => void;
    moreOpen: boolean;
}

/** Bottom tab bar shown below the `sm` breakpoint; the command palette stays in the topbar. */
export const BottomNavigation = ({ onMore, moreOpen }: BottomNavigationProps) => {
    const { shell } = useTranslation(layoutText);
    const { navigationItems } = useNavigation();
    const { pathname } = useLocation();
    const items = bottomNavigationPaths
        .map(path => navigationItems.find(item => item.path === path))
        .filter(item => item !== undefined);
    const active = moreOpen ? 'more' : items.find(item => pathname === item.path || pathname.startsWith(`${item.path}/`))?.path ?? 'more';

    return (
        <Paper component='nav' aria-label={shell.quickNavigation} square elevation={0}
            sx={{ position: 'fixed', left: 0, right: 0, bottom: 0, zIndex: 5, borderTop: '1px solid var(--atlas-border)', backgroundImage: 'none', pb: 'env(safe-area-inset-bottom)' }}>
            <MuiBottomNavigation showLabels value={active} sx={{ height: 'auto', minHeight: 56, bgcolor: 'transparent' }}>
                {items.map(item => (
                    <BottomNavigationAction
                        key={item.path}
                        value={item.path}
                        component={Link}
                        to={item.path}
                        label={item.label}
                        icon={<item.icon aria-hidden='true' />}
                        sx={{ minWidth: 0, px: 0.5, py: 1, '& .MuiBottomNavigationAction-label': { overflowWrap: 'anywhere' } }}
                    />
                ))}
                <BottomNavigationAction
                    value='more'
                    onClick={onMore}
                    label={shell.more}
                    aria-haspopup='dialog'
                    icon={<MdMoreHoriz aria-hidden='true' />}
                    sx={{ minWidth: 0, px: 0.5, py: 1, '& .MuiBottomNavigationAction-label': { overflowWrap: 'anywhere' } }}
                />
            </MuiBottomNavigation>
        </Paper>
    );
};
