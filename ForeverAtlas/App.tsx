// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { DialogComponents } from '@cratis/arc.react/dialogs';
import { BusyIndicatorDialog, ConfirmationDialog } from '@cratis/components/Dialogs';
import { AppShell } from './Layout/AppShell';
import { PlannedPage } from './Layout/PlannedPage';
import { navigationItems } from './Layout/navigation';
import { TodayPage } from './Today/Overview/TodayPage';
import { CharactersPage } from './Characters/CharactersPage';
import { CharacterDetailPage } from './Characters/Roster/Detail/CharacterDetailPage';
import { ContentPage } from './Content/ContentPage';
import { SettingsPage } from './Settings/SettingsPage';
import { MarketPage } from './Market/MarketPage';
import { MarketItemPage } from './Market/MarketItemPage';
import { FarmingPage } from './Farming/FarmingPage';
import { AgendaPage } from './Agenda/AgendaPage';
import { LedgerPage } from './Ledger/LedgerPage';
import { WorkspaceSelector } from './Workspaces/Workspace/Listing/WorkspaceSelector';
import { DemoBadge, WorkspaceContext } from './Workspaces/Workspace/Listing/WorkspaceContext';


function App() {
    return (
        <DialogComponents confirmation={ConfirmationDialog} busyIndicator={BusyIndicatorDialog}>
            <BrowserRouter>
                <Routes>
                    <Route element={<AppShell workspaceSelector={<WorkspaceSelector />} workspaceContext={<WorkspaceContext />} demoBadge={<DemoBadge />} />}>
                        <Route path='/' element={<Navigate to='/today' replace />} />
                        <Route path='/today' element={<TodayPage />} />
                        <Route path='/characters' element={<CharactersPage />} />
                        <Route path='/characters/:id' element={<CharacterDetailPage />} />
                        <Route path='/market' element={<MarketPage />} />
                        <Route path='/market/items/:itemId' element={<MarketItemPage />} />
                        <Route path='/content' element={<ContentPage />} />
                        <Route path='/settings' element={<SettingsPage />} />
                        <Route path='/farming' element={<FarmingPage />} />
                        <Route path='/agenda' element={<AgendaPage />} />
                        <Route path='/ledger' element={<LedgerPage />} />
                        {navigationItems.filter(item => item.milestone && item.description).map(item => (
                            <Route key={item.path} path={item.path} element={<PlannedPage title={item.label} milestone={item.milestone!} description={item.description!} />} />
                        ))}
                    </Route>
                </Routes>
            </BrowserRouter>
        </DialogComponents>
    );
}

export default App;
