// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Drawer, useMediaQuery } from '@mui/material';
import { useTheme } from '@mui/material/styles';
import { Outlet } from 'react-router-dom';
import { DegradedModeBanner } from '../Market/Sources/DegradedMode/DegradedModeBanner';
import { atlasLayout } from '../Design/tokens';
import { GuidedTour } from '../Tour/GuidedTour';
import { BrowserNotifications } from '../Notifications/BrowserNotifications';
import { SyncedFolderWarning } from '../Settings/Storage/SyncedFolder/SyncedFolderWarning';
import { VisitProvider } from '../Today/SinceLastVisit/VisitProvider';
import { BottomNavigation } from './BottomNavigation';
import { Sidebar } from './Sidebar';
import { Topbar } from './Topbar';
import { layoutText } from './layoutText';
import { CardBackLink } from './Cards/CardBackLink';
import { SaveCurrentView } from './SavedViews/SaveCurrentView';
import { SavedViewsProvider } from './SavedViews/SavedViewsProvider';

export interface AppShellProps {
    workspaceSelector?: ReactNode;
    workspaceContext?: ReactNode;
    demoBadge?: ReactNode;
}

/** Layout route: sidebar (drawer below 1024px), topbar and the routed content. */
export const AppShell = (props: AppShellProps) => (
    <SavedViewsProvider>
        <ShellContent {...props} />
    </SavedViewsProvider>
);

const ShellContent = ({ workspaceSelector, workspaceContext, demoBadge }: AppShellProps) => {
    const { shell } = useTranslation(layoutText);
    const theme = useTheme();
    const compact = useMediaQuery(theme.breakpoints.down('md'));
    const narrow = useMediaQuery(theme.breakpoints.down('sm'));
    const [drawerOpen, setDrawerOpen] = useState(false);

    const content = (
        <Box sx={{ display: 'flex', minHeight: '100vh' }}>
            <Box component='a' href='#main-content' className='atlas-no-print' sx={{ position: 'absolute', left: -9999, '&:focus': { left: 8, top: 8, zIndex: 10, p: 1, bgcolor: 'background.paper' } }}>{shell.skipToContent}</Box>
            {compact ? (
                <Drawer open={drawerOpen} onClose={() => setDrawerOpen(false)} slotProps={{ paper: { 'aria-label': shell.primaryNavigation, sx: { width: atlasLayout.sidebar, maxWidth: '85vw', backgroundImage: 'none' } } }}>
                    <Sidebar onNavigate={() => setDrawerOpen(false)} />
                </Drawer>
            ) : (
                <Box className='atlas-no-print' sx={{ width: atlasLayout.sidebar, flex: 'none', position: 'sticky', top: 0, height: '100vh', borderRight: '1px solid var(--atlas-border)' }}>
                    <Sidebar />
                </Box>
            )}
            <Box sx={{ flex: 1, minWidth: 0 }}>
                <Topbar showMenuButton={compact && !narrow} onMenuClick={() => setDrawerOpen(true)} workspaceSelector={workspaceSelector} workspaceContext={workspaceContext} demoBadge={demoBadge} />
                <Box component='main' id='main-content' tabIndex={-1} sx={{ maxWidth: atlasLayout.maximumContentWidth, mx: 'auto', px: { xs: 2, md: 3.5 }, pt: { xs: 2, md: 3.25 }, pb: { xs: 3, md: 5 }, ...(narrow && { pb: 'calc(6rem + env(safe-area-inset-bottom))' }), '&:focus': { outline: 'none' } }}>
                    <BrowserNotifications>
                        <CardBackLink />
                        <SaveCurrentView />
                        <SyncedFolderWarning />
                        <DegradedModeBanner />
                        <Outlet />
                    </BrowserNotifications>
                </Box>
            </Box>
            <GuidedTour />
            {narrow && <BottomNavigation onMore={() => setDrawerOpen(true)} moreOpen={drawerOpen} />}
        </Box>
    );
    return <VisitProvider>{content}</VisitProvider>;
};
