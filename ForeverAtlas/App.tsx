// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DiagnosticsPage } from './Diagnostics/DiagnosticsPage';
import { BrowserRouter, Navigate, Route, Routes, useParams } from 'react-router-dom';
import { MVVM } from '@cratis/arc.react.mvvm';
import { DialogComponents } from '@cratis/arc.react/dialogs';
import { BusyIndicatorDialog, ConfirmationDialog } from '@cratis/components/Dialogs';
import { AppShell } from './Layout/AppShell';
import { CompanionStripPage } from './Companion/CompanionStripPage';
import { companionPath } from './Companion/companionRoutes';
import { PlannedPage } from './Layout/PlannedPage';
import { NotFoundPage } from './Layout/NotFoundPage';
import { plannedNavigationItems } from './Layout/navigation';
import { AdvisorPage } from './Advisor/AdvisorPage';
import { PlanHistoryPage, RecordedEvidencePage } from './Today/Sessions/Generate/PlanHistoryPage';
import { TodayPage } from './Today/Overview/TodayPage';
import { JournalPage } from './Characters/Journal/Listing/JournalPage';
import { CharactersPage } from './Characters/CharactersPage';
import { CharacterComparisonPage, characterComparisonPath } from './Characters/Compare/Observing/CharacterComparisonPage';
import { CharacterDetailPage } from './Characters/Roster/Detail/CharacterDetailPage';
import { ContentPage } from './Content/ContentPage';
import { WelcomePage } from './Onboarding/WelcomePage';
import { GlossaryPage } from './Glossary/GlossaryPage';
import { SettingsPage } from './Settings/SettingsPage';
import { LicencesPage, licencesPath } from './Settings/Licences/LicencesPage';
import { CatalogCoveragePage, catalogCoveragePath } from './Settings/CatalogCoverage/Report/CatalogCoveragePage';
import { StoragePage } from './Settings/Storage/Overview/StoragePage';
import { CoveragePage } from './Settings/Coverage/CoveragePage';
import { DataQualityPage } from './Settings/DataQuality/DataQualityPage';
import { DataQualityProvider } from './Settings/DataQuality/DataQualityProvider';
import { dataQualityPath } from './Settings/DataQuality/DataQualityContext';
import { AccessibilitySettingsPage } from './Settings/Accessibility/AccessibilitySettingsPage';
import { AccessibilitySync } from './Settings/Accessibility/AccessibilitySync';
import { MigrateEquipmentWarnings } from './Settings/EquipmentWarnings/MigrateEquipmentWarnings';
import { EvidenceAgeProvider } from './Settings/Evidence/EvidenceAgeProvider';
import { MarketPage } from './Market/MarketPage';
import { MarketItemPage } from './Market/MarketItemPage';
import { MarketIndexPage } from './Market/MarketIndexPage';
import { PriceGamePage } from './Market/PriceGame/PriceGamePage';
import { PriceGapLab, priceGapLabPath } from './Market/Opportunities/Lab/PriceGapLab';
import { FarmingPage } from './Farming/FarmingPage';
import { PlaceNotesPage } from './Farming/Places/Listing/PlaceNotesPage';
import { LootLogPage } from './Farming/LootLog/Listing/LootLogPage';
import { DropAttemptsPage } from './Farming/DropAttempts/Tracking/DropAttemptsPage';
import { FarmOrBuyPage } from './Farming/FarmOrBuy/FarmOrBuyPage';
import { GuidePage } from './Guide/GuidePage';
import { GoalTreePage } from './Goals/Tree/GoalTreePage';
import { AgendaPage } from './Agenda/AgendaPage';
import { BeReadyPage } from './Agenda/BeReady/BeReadyPage';
import { OneMoreRunPage } from './Agenda/OneMoreRun/OneMoreRunPage';
import { LockoutsPage } from './Agenda/Lockouts/LockoutsPage';
import { EventsPage } from './Agenda/Events/EventsPage';
import { DungeonPartyPage, dungeonPartyPath } from './Agenda/DungeonParty/Planning/DungeonPartyPage';
import { WeekPage } from './Agenda/Week/WeekPage';
import { RepeatablesPage } from './Agenda/Repeatables/Listing/RepeatablesPage';
import { GoldCoachPage } from './Economy/Coach/GoldCoachPage';
import { LedgerPage } from './Ledger/LedgerPage';
import { RecapPage } from './Recap/RecapPage';
import { AlertHistoryPage } from './Notifications/AlertHistory/AlertHistoryPage';
import { InventoryPage } from './Inventory/InventoryPage';
import { StorageAdvisorPage } from './Inventory/Storage/Advising/StorageAdvisorPage';
import { ProfessionsPage } from './Professions/ProfessionsPage';
import { CraftForPlayerPage } from './Workshop/CraftForPlayer/CraftForPlayerPage';
import { WorkshopPage } from './Workshop/WorkshopPage';
import { SavedPlanPage } from './Workshop/Production/Listing/SavedPlanPage';
import { ProgressionPage } from './Progression/ProgressionPage';
import { GroupOverviewScreen } from './Groups/Overview/GroupOverviewScreen';
import { SectionLayout } from './Layout/SectionLayout';
import { BingoPage } from './Groups/Bingo/BingoPage';
import { FairDrawPage } from './Groups/FairDraw/FairDrawPage';
import { KeepOrPassPage } from './Groups/KeepOrPass/KeepOrPassPage';
import { LootRehearsalPage } from './Groups/LootRehearsal/LootRehearsalPage';
import { TonightsDungeonPage } from './Groups/TonightsDungeon/TonightsDungeonPage';
import { RaidJobsPage } from './Groups/RaidJobs/RaidJobsPage';
import { FairBenchPage } from './Groups/FairBench/FairBenchPage';
import { SettleUpPage } from './Groups/SettleUp/SettleUpPage';
import { GroupSplitsScreen } from './Groups/Splits/GroupSplitsScreen';
import { SupplyDrivesScreen } from './Groups/SupplyDrives/SupplyDrivesScreen';
import { NightPickerScreen } from './Groups/NightPicker/NightPickerScreen';
import { CouncilBoardPanel } from './Groups/Council/CouncilBoardPanel';
import { LootRulesPanel } from './Groups/LootRules/LootRulesPanel';
import { GroupMembersScreen } from './Groups/Members/GroupMembersScreen';
import { RaidPrepPage } from './Progression/RaidPrep/RaidPrepPage';
import { WorkspaceSelector } from './Workspaces/Workspace/Listing/WorkspaceSelector';
import { DemoBadge, WorkspaceContext } from './Workspaces/Workspace/Listing/WorkspaceContext';

const OpportunityEvidenceRoute = () => <MarketPage opportunityId={useParams().opportunityId} />;

function App() {
    return (
        <DialogComponents confirmation={ConfirmationDialog} busyIndicator={BusyIndicatorDialog}>
            <MVVM><BrowserRouter>
                <AccessibilitySync />
                <Routes>
                    <Route path={companionPath} element={<CompanionStripPage />} />
                    <Route element={
                        <EvidenceAgeProvider>
                            <MigrateEquipmentWarnings />
                            <DataQualityProvider>
                                <AppShell workspaceSelector={<WorkspaceSelector />} workspaceContext={<WorkspaceContext />} demoBadge={<DemoBadge />} />
                            </DataQualityProvider>
                        </EvidenceAgeProvider>
                    }>
                        <Route path='/' element={<Navigate to='/today' replace />} />
                        <Route path='/today' element={<TodayPage />} />
                        <Route path='/today/plan/:planId' element={<PlanHistoryPage />} />
                        <Route path='/today/evidence/:recommendationId' element={<RecordedEvidencePage />} />
                        <Route path='/characters' element={<CharactersPage />} />
                        <Route path='/characters/journal' element={<JournalPage />} />
                        <Route path={characterComparisonPath} element={<CharacterComparisonPage />} />
                        <Route path='/characters/:id' element={<CharacterDetailPage />} />
                        <Route path='/market' element={<MarketPage />} />
                        <Route path='/market/items/:itemId' element={<MarketItemPage />} />
                        <Route path='/market/index' element={<MarketIndexPage />} />
                        <Route path='/market/higher-or-lower' element={<PriceGamePage />} />
                        <Route path={priceGapLabPath} element={<PriceGapLab />} />
                        <Route path='/market/opportunities/:opportunityId' element={<OpportunityEvidenceRoute />} />
                        <Route path='/content' element={<ContentPage />} />
                        <Route path='/content/review' element={<ContentPage />} />
                        <Route path='/welcome' element={<WelcomePage />} />
                        <Route path='/advisor' element={<AdvisorPage />} />
                        <Route path='/glossary' element={<GlossaryPage />} />
                        <Route path='/settings' element={<SettingsPage />} />
                        <Route path={licencesPath} element={<LicencesPage />} />
                        <Route path='/settings/coverage' element={<CoveragePage />} />
                        <Route path={catalogCoveragePath} element={<CatalogCoveragePage />} />
                        <Route path='/settings/diagnostics' element={<DiagnosticsPage />} />
                        <Route path='/settings/storage' element={<StoragePage />} />
                        <Route path='/settings/accessibility' element={<AccessibilitySettingsPage />} />
                        <Route path='/farming' element={<FarmingPage />} />
                        <Route path='/farming/places' element={<PlaceNotesPage />} />
                        <Route path='/farming/loot-log' element={<LootLogPage />} />
                        <Route path='/farming/drop-attempts' element={<DropAttemptsPage />} />
                        <Route path='/farming/farm-or-buy' element={<FarmOrBuyPage />} />
                        <Route path='/agenda' element={<AgendaPage />} />
                        <Route path={dungeonPartyPath} element={<DungeonPartyPage />} />
                        <Route path='/agenda/week' element={<WeekPage />} />
                        <Route path='/agenda/lockouts' element={<LockoutsPage />} />
                        <Route path='/agenda/events' element={<EventsPage />} />
                        <Route path='/agenda/repeatables' element={<RepeatablesPage />} />
                        <Route path='/agenda/be-ready' element={<BeReadyPage />} />
                        <Route path='/agenda/one-more-run' element={<OneMoreRunPage />} />
                        <Route path='/recap' element={<RecapPage />} />
                        <Route path='/progression' element={<ProgressionPage />} />
                        {/* A sidebar row and its nested pages share a section bar. */}
                        <Route element={<SectionLayout />}>
                            <Route path={dataQualityPath} element={<DataQualityPage />} />
                            <Route path='/economy/coach' element={<GoldCoachPage />} />
                            <Route path='/ledger' element={<LedgerPage />} />
                            <Route path='/alerts' element={<AlertHistoryPage />} />
                            <Route path='/raid-prep' element={<RaidPrepPage />} />
                            <Route path='/guide' element={<GuidePage />} />
                            <Route path='/goals' element={<GoalTreePage />} />
                            <Route path='/professions' element={<ProfessionsPage />} />
                            <Route path='/workshop' element={<WorkshopPage />} />
                            <Route path='/workshop/craft-for-a-player' element={<CraftForPlayerPage />} />
                            <Route path='/groups'>
                                <Route index element={<GroupOverviewScreen />} />
                                <Route path='council' element={<CouncilBoardPanel />} />
                                <Route path='loot-rules' element={<LootRulesPanel />} />
                                <Route path='members' element={<GroupMembersScreen />} />
                                <Route path='splits' element={<GroupSplitsScreen />} />
                                <Route path='supply-drive' element={<SupplyDrivesScreen />} />
                                <Route path='pick-a-night' element={<NightPickerScreen />} />
                                <Route path='fair-draw' element={<FairDrawPage />} />
                                <Route path='keep-or-pass' element={<KeepOrPassPage />} />
                                <Route path='loot-rehearsal' element={<LootRehearsalPage />} />
                                <Route path='tonights-dungeon' element={<TonightsDungeonPage />} />
                                <Route path='raid-jobs' element={<RaidJobsPage />} />
                                <Route path='fair-bench' element={<FairBenchPage />} />
                                <Route path='settle-up' element={<SettleUpPage />} />
                                <Route path='bingo' element={<BingoPage />} />
                            </Route>
                        </Route>
                        <Route path='/inventory' element={<InventoryPage />} />
                        <Route path='/inventory/storage' element={<StorageAdvisorPage />} />
                        <Route path='/workshop/plans/:planId' element={<SavedPlanPage />} />
                        {plannedNavigationItems.map(item => (
                            <Route key={item.path} path={item.path} element={<PlannedPage title={item.label} milestone={item.milestone!} description={item.description!} path={item.path} />} />
                        ))}
                        <Route path='*' element={<NotFoundPage />} />
                    </Route>
                </Routes>
            </BrowserRouter></MVVM>
        </DialogComponents>
    );
}

export default App;
