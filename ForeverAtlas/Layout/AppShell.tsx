// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Dialog } from '@cratis/components/Dialogs';
import { Outlet } from 'react-router-dom';
import { DegradedModeBanner } from '../Market/Sources/DegradedMode/DegradedModeBanner';
import { atlasLayout } from '../Design/tokens';
import { useBreakpointDown } from '../Design/useMediaQuery';
import { GuidedTour } from '../Tour/GuidedTour';
import { BrowserNotifications } from '../Notifications/BrowserNotifications';
import { SyncedFolderWarning } from '../Settings/Storage/SyncedFolder/SyncedFolderWarning';
import { VisitProvider } from '../Today/SinceLastVisit/VisitProvider';
import { WorkspacesFailedBanner } from '../Workspaces/Workspace/Listing/WorkspacesFailedBanner';
import { BottomNavigation } from './BottomNavigation';
import { Sidebar } from './Sidebar';
import { Topbar } from './Topbar';
import { layoutText } from './layoutText';
import { CardBackLink } from './Cards/CardBackLink';
import { SaveCurrentView } from './SavedViews/SaveCurrentView';
import { SavedViewsProvider } from './SavedViews/SavedViewsProvider';
import './AppShell.css';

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
    const compact = useBreakpointDown('md');
    const narrow = useBreakpointDown('sm');
    const [drawerOpen, setDrawerOpen] = useState(false);

    const content = (
        <div className='app-shell'>
            <a href='#main-content' className='atlas-no-print app-shell__skip-link'>{shell.skipToContent}</a>
            {compact ? (
                <Dialog
                    title={shell.primaryNavigation}
                    placement='start'
                    visible={drawerOpen}
                    buttons={null}
                    dismissable
                    width={`min(${atlasLayout.sidebar}px, 85vw)`}
                    className='app-shell__drawer'
                    onClose={() => { setDrawerOpen(false); }}>
                    <Sidebar onNavigate={() => setDrawerOpen(false)} />
                </Dialog>
            ) : (
                <div className='atlas-no-print app-shell__sidebar' style={{ inlineSize: atlasLayout.sidebar }}>
                    <Sidebar />
                </div>
            )}
            <div className='app-shell__body'>
                <Topbar showMenuButton={compact && !narrow} onMenuClick={() => setDrawerOpen(true)} workspaceSelector={workspaceSelector} workspaceContext={workspaceContext} demoBadge={demoBadge} />
                <main id='main-content' tabIndex={-1} className='app-shell__main' style={{ maxInlineSize: atlasLayout.maximumContentWidth }}>
                    <BrowserNotifications>
                        <WorkspacesFailedBanner />
                        <CardBackLink />
                        <SaveCurrentView />
                        <SyncedFolderWarning />
                        <DegradedModeBanner />
                        <Outlet />
                    </BrowserNotifications>
                </main>
            </div>
            <GuidedTour />
            {narrow && <BottomNavigation onMore={() => setDrawerOpen(true)} moreOpen={drawerOpen} />}
        </div>
    );
    return <VisitProvider>{content}</VisitProvider>;
};
