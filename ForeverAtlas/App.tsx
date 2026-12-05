// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { DialogComponents } from '@cratis/arc.react/dialogs';
import { BusyIndicatorDialog, ConfirmationDialog } from '@cratis/components/Dialogs';
import { AppShell } from './Layout/AppShell';
import { PlannedPage } from './Layout/PlannedPage';
import { navigationItems } from './Layout/navigation';
import { AdvisorPage } from './Advisor/AdvisorPage';
import { PlanHistoryPage, RecordedEvidencePage } from './Today/Sessions/Generate/PlanHistoryPage';
import { TodayPage } from './Today/Overview/TodayPage';
import { CharactersPage } from './Characters/CharactersPage';
import { CharacterDetailPage } from './Characters/Roster/Detail/CharacterDetailPage';
import { ContentPage } from './Content/ContentPage';
import { WelcomePage } from './Onboarding/WelcomePage';
import { SettingsPage } from './Settings/SettingsPage';
import { MarketPage } from './Market/MarketPage';
import { MarketItemPage } from './Market/MarketItemPage';
import { FarmingPage } from './Farming/FarmingPage';
import { GuidePage } from './Guide/GuidePage';
import { AgendaPage } from './Agenda/AgendaPage';
import { LedgerPage } from './Ledger/LedgerPage';
import { InventoryPage } from './Inventory/InventoryPage';
import { ProfessionsPage } from './Professions/ProfessionsPage';
import { WorkshopPage } from './Workshop/WorkshopPage';
import { ProgressionPage } from './Progression/ProgressionPage';
import { WorkspaceSelector } from './Workspaces/Workspace/Listing/WorkspaceSelector';
import { DemoBadge, WorkspaceContext } from './Workspaces/Workspace/Listing/WorkspaceContext';

/** Routes that have a real screen; the navigation still carries their milestone for the planned placeholders of others. */
const builtRoutes = ['/inventory', '/professions', '/workshop'];

function App() {
    return (
        <DialogComponents confirmation={ConfirmationDialog} busyIndicator={BusyIndicatorDialog}>
            <BrowserRouter>
                <Routes>
                    <Route element={<AppShell workspaceSelector={<WorkspaceSelector />} workspaceContext={<WorkspaceContext />} demoBadge={<DemoBadge />} />}>
                        <Route path='/' element={<Navigate to='/today' replace />} />
                        <Route path='/today' element={<TodayPage />} />
                        <Route path='/today/plan/:planId' element={<PlanHistoryPage />} />
                        <Route path='/today/evidence/:recommendationId' element={<RecordedEvidencePage />} />
                        <Route path='/characters' element={<CharactersPage />} />
                        <Route path='/characters/:id' element={<CharacterDetailPage />} />
                        <Route path='/market' element={<MarketPage />} />
                        <Route path='/market/items/:itemId' element={<MarketItemPage />} />
                        <Route path='/content' element={<ContentPage />} />
                        <Route path='/welcome' element={<WelcomePage />} />
                        <Route path='/advisor' element={<AdvisorPage />} />
                        <Route path='/settings' element={<SettingsPage />} />
                        <Route path='/farming' element={<FarmingPage />} />
                        <Route path='/agenda' element={<AgendaPage />} />
                        <Route path='/ledger' element={<LedgerPage />} />
                        <Route path='/progression' element={<ProgressionPage />} />
                        <Route path='/guide' element={<GuidePage />} />
                        <Route path='/inventory' element={<InventoryPage />} />
                        <Route path='/professions' element={<ProfessionsPage />} />
                        <Route path='/workshop' element={<WorkshopPage />} />
                        {navigationItems.filter(item => item.milestone && item.description && !builtRoutes.includes(item.path)).map(item => (
                            <Route key={item.path} path={item.path} element={<PlannedPage title={item.label} milestone={item.milestone!} description={item.description!} />} />
                        ))}
                    </Route>
                </Routes>
            </BrowserRouter>
        </DialogComponents>
    );
}

export default App;
