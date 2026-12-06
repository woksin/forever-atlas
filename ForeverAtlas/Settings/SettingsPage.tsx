// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Link as RouterLink } from 'react-router-dom';
import { SourceHealth } from '../Onboarding/Setup/SourceHealth';
import { CharacterMapping } from '../Onboarding/Setup/Mapping/CharacterMapping';
import { ConnectorCredentialSettings } from '../Workspaces/Workspace/Erasure/ConnectorCredentialSettings';
import { recentlyDeletedWorkspace, WorkspaceErasure } from '../Workspaces/Workspace/Erasure/WorkspaceErasure';
import { WorkspaceDeletion } from '../Workspaces/Workspace/Deletion/WorkspaceDeletion';
import { WorkspaceImport } from '../Workspaces/Workspace/Import/WorkspaceImport';
import { Box, Button, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { QuestProgressImport } from '../Accounts/Import/QuestProgress/QuestProgressImport';
import { SyndicatorImport } from '../Accounts/Import/Syndicator/SyndicatorImport';
import { LootAddonImport } from '../Accounts/Import/LootAddons/LootAddonImport';
import { lootAddonText } from '../Accounts/Import/LootAddons/lootAddonText';
import { BagSyncImport } from '../Accounts/Import/BagSync/BagSyncImport';
import { DataStoreImport } from '../Accounts/Import/DataStore/DataStoreImport';
import { JournalatorImport } from '../Accounts/Import/Journalator/JournalatorImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { LoadWorkshopDemoButton } from '../Workshop/Demo/Load/LoadWorkshopDemoButton';
import { ImportHistoryList } from '../Accounts/Import/History/ImportHistoryList';
import { AddonCompatibilityPanel } from './Addons/AddonCompatibilityPanel';
import { SavedPriceImportPanel } from '../Market/Sources/SavedPriceImporting/SavedPriceImportPanel';
import { stackedFormSx } from '../Design/responsive';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';
import { ShortcutSetting } from '../Layout/Shortcuts/ShortcutSetting';
import { BrowserNotificationSettings } from '../Notifications/BrowserNotificationSettings';
import { GoalSetup } from '../Onboarding/Presets/GoalSetup';
import { LocaleSetting } from './Display/LocaleSetting';
import { displayText } from './Display/displayText';
import { WorkspaceExportDownload } from '../Workspaces/Workspace/Exporting/WorkspaceExportDownload';
import { settingsText } from './settingsText';
import { workspaceSettingsText } from './workspaceSettingsText';
import { EquipmentWarningsPanel } from './EquipmentWarnings/Preferences/EquipmentWarningsPanel';
import { WelcomeBackThresholdPanel } from '../Today/WelcomeBack/Preferences/WelcomeBackThresholdPanel';
import { welcomeBackText } from '../Today/WelcomeBack/welcomeBackText';
import { EvidenceAgeLimitsPanel } from './Evidence/Preferences/EvidenceAgeLimitsPanel';
import { dataQualityPath } from './DataQuality/DataQualityContext';
import { dataQualityText } from './DataQuality/dataQualityText';
import { catalogCoveragePath } from './CatalogCoverage/Report/CatalogCoveragePage';
import { catalogCoverageText } from './CatalogCoverage/Report/catalogCoverageText';
import { TourSettings } from '../Tour/TourSettings';
import { tourText } from '../Tour/tourText';
import { BackupInstructions } from './Backups/BackupInstructions';
import { RecentChangesPanel } from '../Workspaces/Changes/Listing/RecentChangesPanel';
import { changesText } from '../Workspaces/Changes/changesText';
import { syncedFolderText } from './Storage/SyncedFolder/syncedFolderText';
import { storageText } from './Storage/Overview/storageText';
import { PlayersMetPanel } from '../Workspaces/PlayersMet/PlayersMetPanel';
import { playersMetText } from '../Workspaces/PlayersMet/playersMetText';
import { DevicePairingSettings } from '../Security/Pairing/DevicePairingSettings';
import { AdvisorSettings } from '../Advisor/Providers/AdvisorSettings';
import { hasDirectLoopbackSession } from '../Security/localSession';
import { pairingText } from '../Security/Pairing/pairingText';
import { SettingsSearch } from './Search/SettingsSearch';
import { settingsAnchorSx, useSettingsAnchor } from './Search/useSettingsAnchor';
import { SettingsChanges } from './Changes/SettingsChanges';
import { licencesPath } from './Licences/LicencesPage';
import { licencesText } from './Licences/licencesText';
import { InstalledVersionDetails } from './Updates/InstalledVersionDetails';
import { ReleaseCheckSettings } from './Updates/ReleaseCheckSettings';
import { updatesText } from './Updates/updatesText';
import { BlizzardSettings } from './Blizzard/BlizzardSettings';
import { blizzardText } from './Blizzard/blizzardText';
import { SetupVaultPanel } from './SetupVault/Listing/SetupVaultPanel';
import { setupVaultText } from './SetupVault/Listing/setupVaultText';

const Section = ({ title, id, children }: { title: string; id?: string; children: ReactNode }) => {
    const headingId = useId();
    return (
    <Box component='section' id={id} tabIndex={id ? -1 : undefined} aria-labelledby={headingId}
        sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, ...settingsAnchorSx, ...stackedFormSx }}>
        <Typography id={headingId} variant='h2' component='h2' sx={{ fontSize: 18 }}>{title}</Typography>
        {children}
    </Box>
    );
};

export const SettingsPage = () => {
    const { setting: welcomeBack } = useTranslation(welcomeBackText);
    const { equipment, age } = useTranslation(workspaceSettingsText);
    const { selected, select } = useSelectedWorkspace();
    const { mode, toggle } = useThemeMode();
    const display = useTranslation(displayText);
    const pairing = useTranslation(pairingText);
    const updates = useTranslation(updatesText);
    const licences = useTranslation(licencesText);
    const { page } = useTranslation(settingsText);
    const blizzard = useTranslation(blizzardText);
    const lootAddons = useTranslation(lootAddonText);
    const { title: catalogCoverageTitle } = useTranslation(catalogCoverageText);
    const { settings: tour } = useTranslation(tourText);
    const storage = useTranslation(storageText);
    const { routine: multiComputer } = useTranslation(syncedFolderText);
    const playersMet = useTranslation(playersMetText);
    const { title: dataQualityTitle } = useTranslation(dataQualityText);
    const { title: recentChangesTitle } = useTranslation(changesText);
    const setupVault = useTranslation(setupVaultText);
    const workspaceId = selected?.id.toString();
    const deletedWorkspace = recentlyDeletedWorkspace();
    useSettingsAnchor(workspaceId);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 4, '& > #browser-notifications': settingsAnchorSx }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            <SettingsSearch />
            <SettingsChanges />
            <Section title={updates.title} id='versions-updates'>
                <InstalledVersionDetails workspaceId={selected?.isDemo ? undefined : workspaceId} />
                <ReleaseCheckSettings />
                <Box><Button component={RouterLink} to={licencesPath}>{licences.title}</Button></Box>
            </Section>
            <Section title={page.setup} id='setup'>
                <GoalSetup workspace={selected} />
            </Section>
            <BrowserNotificationSettings />
            <Section title={page.importOnboarding} id='import-atlas'>
                <Box><Button component={RouterLink} to='/welcome'>{page.openWizard}</Button></Box>
                <Typography color='text.secondary'>{page.importIntro}</Typography>
                <UploadImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title={page.syndicator} id='import-syndicator'>
                <SyndicatorImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title={page.bagSync} id='import-bagsync'>
                <BagSyncImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title={page.dataStore} id='import-datastore'>
                <DataStoreImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title={page.journalator} id='import-journalator'>
                <JournalatorImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title={lootAddons.title} id='import-raid-loot'>
                <LootAddonImport key={workspaceId} workspaceId={selected?.isDemo ? undefined : workspaceId} />
            </Section>
            <Section title={page.quests} id='import-quests'>
                <QuestProgressImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title={page.demo} id='demo'>
                <Typography color='text.secondary'>{page.demoSample}</Typography>
                <Box><LoadDemoButton onLoaded={select} /></Box>
                <Typography color='text.secondary'>{page.demoWorkshop}</Typography>
                <Box><LoadWorkshopDemoButton onLoaded={select} /></Box>
            </Section>
            <Section title={page.importHistory} id='import-history'>
                <ImportHistoryList workspaceId={workspaceId} />
            </Section>
            <Section title={page.ahdb} id='import-ahdb'>
                <SavedPriceImportPanel key={workspaceId} workspaceId={selected?.id} sourceId='ahdb-scan' />
            </Section>
            <Section title={page.auctioneer} id='import-auctioneer'>
                <SavedPriceImportPanel key={workspaceId} workspaceId={selected?.id} sourceId='auctioneer-classic-era-scan' />
            </Section>
            <Section title={page.coverage} id='coverage'>
                <Typography color='text.secondary'>{page.coverageIntro}</Typography>
                <Box>
                    <Button variant='outlined' component={RouterLink} to='/settings/coverage'>{page.openCoverage}</Button>
                    {' '}<Button variant='outlined' component={RouterLink} to={dataQualityPath}>{dataQualityTitle}</Button>
                    {' '}<Button variant='outlined' component={RouterLink} to={catalogCoveragePath}>{catalogCoverageTitle}</Button>
                </Box>
            </Section>
            <Section title={page.sources} id='sources'>
                <SourceHealth workspace={selected?.id} />
                <CharacterMapping key={workspaceId} workspace={selected?.id} />
            </Section>
            <Section title={recentChangesTitle} id='recent-changes'>
                <RecentChangesPanel workspaceId={selected?.id} />
            </Section>
            <Section title={page.workspaceData} id='workspace-data'>
                <Typography color='text.secondary'>{page.workspaceDataIntro}</Typography>
                <Typography color='text.secondary'>{multiComputer}</Typography>
                {selected && <>
                    <Box><WorkspaceExportDownload workspaceId={selected.id}>{page.downloadJson}</WorkspaceExportDownload></Box>
                    {!selected.isDemo && <ConnectorCredentialSettings key={selected.id.toString()} workspace={selected.id.toString()} />}
                    <WorkspaceDeletion key={workspaceId} id={selected.id} name={selected.name} />
                </>}
                {deletedWorkspace && <WorkspaceErasure key={deletedWorkspace} id={deletedWorkspace} />}
                <WorkspaceErasure />
                <WorkspaceImport key={workspaceId} onImported={select} workspace={selected && !selected.isDemo ? selected : undefined} />
            </Section>
            <Section title={page.addons} id='addons'>
                <Typography color='text.secondary'>{page.addonsIntro}</Typography>
                <Box><Button component={RouterLink} to='/settings/coverage'>{page.viewClientFacts}</Button></Box>
                <AddonCompatibilityPanel workspaceId={workspaceId} />
            </Section>
            <Section title={setupVault.title} id='addon-setup-vault'>
                <SetupVaultPanel key={workspaceId} workspaceId={hasDirectLoopbackSession() && !selected?.isDemo ? workspaceId : undefined} />
            </Section>
            <Section title={playersMet.title} id='players-met'>
                <PlayersMetPanel key={workspaceId} workspaceId={selected?.isDemo ? undefined : workspaceId} />
            </Section>
            <Section title={page.backups} id='backups'>
                <BackupInstructions />
            </Section>
            <Section title={storage.title} id='storage'>
                <Box><Button variant='outlined' component={RouterLink} to='/settings/storage'>{storage.open}</Button></Box>
            </Section>
            <Section title={page.diagnostics}>
                <Typography color='text.secondary'>{page.diagnosticsIntro}</Typography>
                <Box><Button variant='outlined' component={RouterLink} to='/settings/diagnostics'>{page.openDiagnostics}</Button></Box>
            </Section>
            <Section title={display.heading} id='display'>
                <LocaleSetting />
                <ShortcutSetting />
            </Section>
            {hasDirectLoopbackSession() && <Section title={blizzard.title} id='blizzard'>
                <BlizzardSettings key={workspaceId} workspace={selected?.isDemo ? undefined : workspaceId} />
            </Section>}
            {hasDirectLoopbackSession() && <Section title={page.aiAdvisor} id='ai-advisor'>
                {selected ? <AdvisorSettings key={selected.id.toString()} workspace={selected.id.toString()} /> : <Typography>{page.aiAdvisorSelect}</Typography>}
            </Section>}
            {hasDirectLoopbackSession() && <Section title={pairing.heading} id='device-pairing'>
                <DevicePairingSettings />
            </Section>}
            <Section title={page.theme} id='theme'>
                <Box><Button variant='outlined' onClick={toggle}>{mode === ThemeMode.Light ? page.switchToDark : page.switchToLight}</Button></Box>
            </Section>
            <Section title={tour.heading} id='tour'>
                <TourSettings />
            </Section>
            {selected && <>
                <Section title={equipment.title} id='group-run-equipment-warnings'>
                    <EquipmentWarningsPanel key={workspaceId} workspaceId={selected.id} />
                </Section>
                <Section title={age.title} id='evidence-age-limits'>
                    <EvidenceAgeLimitsPanel key={workspaceId} workspaceId={selected.id} />
                </Section>
                {!selected.isDemo && <Section title={welcomeBack.title} id='welcome-back'>
                    <WelcomeBackThresholdPanel key={workspaceId} workspaceId={selected.id} />
                </Section>}
            </>}
            <Section title={page.accessibility}>
                <Typography color='text.secondary'>{page.accessibilityIntro}</Typography>
                <Box><Button variant='outlined' component={RouterLink} to='/settings/accessibility'>{page.openAccessibility}</Button></Box>
            </Section>
        </Box>
    );
};
