// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { SourceHealth } from '../Onboarding/Setup/SourceHealth';
import { CharacterMapping } from '../Onboarding/Setup/Mapping/CharacterMapping';
import { ConnectorCredentialSettings } from '../Workspaces/Workspace/Erasure/ConnectorCredentialSettings';
import { recentlyDeletedWorkspace, WorkspaceErasure } from '../Workspaces/Workspace/Erasure/WorkspaceErasure';
import { WorkspaceDeletion } from '../Workspaces/Workspace/Deletion/WorkspaceDeletion';
import { WorkspaceImport } from '../Workspaces/Workspace/Import/WorkspaceImport';
import { Button as ActionButton } from '@cratis/components/Common';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { QuestProgressImport } from '../Accounts/Import/QuestProgress/QuestProgressImport';
import { SyndicatorImportPanel } from '../Accounts/Import/Syndicator/SyndicatorImportPanel';
import { LootAddonImport } from '../Accounts/Import/LootAddons/LootAddonImport';
import { lootAddonText } from '../Accounts/Import/LootAddons/lootAddonText';
import { BagSyncImportPanel } from '../Accounts/Import/BagSync/BagSyncImportPanel';
import { DataStoreImportPanel } from '../Accounts/Import/DataStore/DataStoreImportPanel';
import { JournalatorImport } from '../Accounts/Import/Journalator/JournalatorImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { LoadWorkshopDemoButton } from '../Workshop/Demo/Load/LoadWorkshopDemoButton';
import { ImportHistoryList } from '../Accounts/Import/History/ImportHistoryList';
import { AddonCompatibilityPanel } from './Addons/AddonCompatibilityPanel';
import { AddonErrorDigestPanel } from './Addons/ErrorDigest/AddonErrorDigestPanel';
import { SavedPriceImportPanel } from '../Market/Sources/SavedPriceImporting/SavedPriceImportPanel';
import { AtlasLink, AtlasLinkButton } from '../Design/AtlasLink';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';
import { ShortcutSetting } from '../Layout/Shortcuts/ShortcutSetting';
import { BrowserNotificationSettings } from '../Notifications/BrowserNotificationSettings';
import { notificationsText } from '../Notifications/notificationsText';
import { GoalSetup } from '../Onboarding/Presets/GoalSetup';
import { CalmTodaySetting } from '../Today/Calm/CalmTodaySetting';
import { LocaleSetting } from './Display/LocaleSetting';
import { displayText } from './Display/displayText';
import { WorkspaceExportDownload } from '../Workspaces/Workspace/Exporting/WorkspaceExportDownload';
import { MarkdownExportDownload } from './MarkdownExport/MarkdownExportDownload';
import { HoldingsExportDownload } from './HoldingsExport/HoldingsExportDownload';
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
import { useScrollToAnchor } from '../Design/useScrollToAnchor';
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
import './SettingsPage.css';

/** A setting that starts closed. A link to its id opens it, see followAnchor. */
const Section = ({ title, id, open, children }: { title: string; id: string; open?: boolean; children: ReactNode }) => (
    <details id={id} tabIndex={-1} open={open} className='settings-section'>
        <summary className='settings-section__summary'><h3 className='settings-section__title'>{title}</h3></summary>
        <div className='settings-section__body'>{children}</div>
    </details>
);

/** A setting with a page of its own, shown as a row between the sections. */
const PageLink = ({ title, id, to, intro }: { title: string; id?: string; to: string; intro?: string }) => (
    <div id={id} tabIndex={id ? -1 : undefined} className='settings-section settings-section--link'>
        <AtlasLink to={to}>{title}</AtlasLink>
        {intro && <p className='settings-page__text settings-page__text--secondary'>{intro}</p>}
    </div>
);

const Group = ({ title, children }: { title: string; children: ReactNode }) => {
    const headingId = useId();
    return (
        <section aria-labelledby={headingId} className='settings-group'>
            <h2 id={headingId} className='settings-group__title'>{title}</h2>
            {children}
        </section>
    );
};

export const SettingsPage = () => {
    const { setting: welcomeBack } = useTranslation(welcomeBackText);
    const { equipment, age } = useTranslation(workspaceSettingsText);
    const { selected, select } = useSelectedWorkspace();
    const { mode, toggle } = useThemeMode();
    const display = useTranslation(displayText);
    const pairing = useTranslation(pairingText);
    const { settings: notifications } = useTranslation(notificationsText);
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
    useScrollToAnchor();

    return (
        <div className='settings-page'>
            <h1 className='settings-page__title'>{page.title}</h1>
            <SettingsSearch />
            <SettingsChanges />
            <Group title={page.groups.start}>
                <Section title={page.setup} id='setup'>
                    <GoalSetup workspace={selected} />
                </Section>
                <Section title={page.demo} id='demo'>
                    <p className='settings-page__text settings-page__text--secondary'>{page.demoSample}</p>
                    <div><LoadDemoButton onLoaded={select} /></div>
                    <p className='settings-page__text settings-page__text--secondary'>{page.demoWorkshop}</p>
                    <div><LoadWorkshopDemoButton onLoaded={select} /></div>
                </Section>
                <Section title={tour.heading} id='tour'>
                    <TourSettings />
                </Section>
            </Group>
            <Group title={page.groups.imports}>
                <Section title={page.importOnboarding} id='import-atlas'>
                    <div><AtlasLinkButton variant='ghost' to='/welcome'>{page.openWizard}</AtlasLinkButton></div>
                    <p className='settings-page__text settings-page__text--secondary'>{page.importIntro}</p>
                    <UploadImport key={workspaceId} workspaceId={workspaceId} />
                </Section>
                <Section title={page.syndicator} id='import-syndicator'>
                    <SyndicatorImportPanel key={workspaceId} workspaceId={workspaceId} />
                </Section>
                <Section title={page.bagSync} id='import-bagsync'>
                    <BagSyncImportPanel key={workspaceId} workspaceId={workspaceId} />
                </Section>
                <Section title={page.dataStore} id='import-datastore'>
                    <DataStoreImportPanel key={workspaceId} workspaceId={workspaceId} />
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
                <Section title={page.ahdb} id='import-ahdb'>
                    <SavedPriceImportPanel key={workspaceId} workspaceId={selected?.id} sourceId='ahdb-scan' />
                </Section>
                <Section title={page.auctioneer} id='import-auctioneer'>
                    <SavedPriceImportPanel key={workspaceId} workspaceId={selected?.id} sourceId='auctioneer-classic-era-scan' />
                </Section>
                <Section title={page.importHistory} id='import-history'>
                    <ImportHistoryList workspaceId={workspaceId} />
                </Section>
            </Group>
            <Group title={page.groups.data}>
                <Section title={page.coverage} id='coverage'>
                    <p className='settings-page__text settings-page__text--secondary'>{page.coverageIntro}</p>
                    <div className='settings-page__links'>
                        <AtlasLinkButton variant='outline' to='/settings/coverage'>{page.openCoverage}</AtlasLinkButton>
                        <AtlasLinkButton variant='outline' to={dataQualityPath}>{dataQualityTitle}</AtlasLinkButton>
                        <AtlasLinkButton variant='outline' to={catalogCoveragePath}>{catalogCoverageTitle}</AtlasLinkButton>
                    </div>
                </Section>
                <Section title={page.sources} id='sources'>
                    <SourceHealth workspace={selected?.id} />
                    <CharacterMapping key={workspaceId} workspace={selected?.id} />
                </Section>
                <Section title={recentChangesTitle} id='recent-changes'>
                    <RecentChangesPanel workspaceId={selected?.id} />
                </Section>
                <Section title={page.workspaceData} id='workspace-data' open={!!deletedWorkspace}>
                    <p className='settings-page__text settings-page__text--secondary'>{page.workspaceDataIntro}</p>
                    <p className='settings-page__text settings-page__text--secondary'>{multiComputer}</p>
                    {selected && <>
                        <div><WorkspaceExportDownload workspaceId={selected.id.toString()}>{page.downloadJson}</WorkspaceExportDownload></div>
                        {!selected.isDemo && <>
                            <MarkdownExportDownload key={workspaceId} workspaceId={selected.id} />
                            <HoldingsExportDownload key={`holdings-${workspaceId}`} workspaceId={selected.id} />
                        </>}
                        {!selected.isDemo && <ConnectorCredentialSettings key={selected.id.toString()} workspace={selected.id.toString()} />}
                        <WorkspaceDeletion key={workspaceId} id={selected.id} name={selected.name} />
                    </>}
                    {deletedWorkspace && <WorkspaceErasure key={deletedWorkspace} id={deletedWorkspace} />}
                    <WorkspaceErasure />
                    <WorkspaceImport key={workspaceId} onImported={select} workspace={selected && !selected.isDemo ? selected : undefined} />
                </Section>
                <PageLink title={storage.title} id='storage' to='/settings/storage' />
                <Section title={playersMet.title} id='players-met'>
                    <PlayersMetPanel key={workspaceId} workspaceId={selected?.isDemo ? undefined : workspaceId} />
                </Section>
            </Group>
            <Group title={page.groups.app}>
                <Section title={display.heading} id='display'>
                    <LocaleSetting />
                    <ShortcutSetting />
                    <CalmTodaySetting />
                    <div id='theme' tabIndex={-1}><ActionButton variant='outline' onClick={toggle} label={mode === ThemeMode.Light ? page.switchToDark : page.switchToLight} /></div>
                </Section>
                <PageLink title={page.accessibility} to='/settings/accessibility' intro={page.accessibilityIntro} />
                <Section title={notifications.title} id='browser-notifications'>
                    <BrowserNotificationSettings />
                </Section>
                {selected && <Section title={equipment.title} id='group-run-equipment-warnings'>
                    <EquipmentWarningsPanel key={workspaceId} workspaceId={selected.id} />
                </Section>}
                {selected && <Section title={age.title} id='evidence-age-limits'>
                    <EvidenceAgeLimitsPanel key={workspaceId} workspaceId={selected.id} />
                </Section>}
                {selected && !selected.isDemo && <Section title={welcomeBack.title} id='welcome-back'>
                    <WelcomeBackThresholdPanel key={workspaceId} workspaceId={selected.id} />
                </Section>}
            </Group>
            <Group title={page.groups.addons}>
                <Section title={page.addons} id='addons'>
                    <p className='settings-page__text settings-page__text--secondary'>{page.addonsIntro}</p>
                    <div><AtlasLinkButton variant='ghost' to='/settings/coverage'>{page.viewClientFacts}</AtlasLinkButton></div>
                    <AddonCompatibilityPanel workspaceId={workspaceId} />
                    {hasDirectLoopbackSession() && workspaceId && !selected?.isDemo && <AddonErrorDigestPanel key={workspaceId} workspaceId={workspaceId} />}
                </Section>
                <Section title={setupVault.title} id='addon-setup-vault'>
                    <SetupVaultPanel key={workspaceId} workspaceId={hasDirectLoopbackSession() && !selected?.isDemo ? workspaceId : undefined} />
                </Section>
                <Section title={page.backups} id='backups'>
                    <BackupInstructions />
                </Section>
                <Section title={updates.title} id='versions-updates'>
                    <InstalledVersionDetails workspaceId={selected?.isDemo ? undefined : workspaceId} />
                    <ReleaseCheckSettings />
                    <div><AtlasLinkButton variant='ghost' to={licencesPath}>{licences.title}</AtlasLinkButton></div>
                </Section>
                <PageLink title={page.diagnostics} to='/settings/diagnostics' intro={page.diagnosticsIntro} />
            </Group>
            {hasDirectLoopbackSession() && <Group title={page.groups.connections}>
                <Section title={blizzard.title} id='blizzard'>
                    <BlizzardSettings key={workspaceId} workspace={selected?.isDemo ? undefined : workspaceId} />
                </Section>
                <Section title={page.aiAdvisor} id='ai-advisor'>
                    {selected ? <AdvisorSettings key={selected.id.toString()} workspace={selected.id.toString()} /> : <p className='settings-page__text'>{page.aiAdvisorSelect}</p>}
                </Section>
                <Section title={pairing.heading} id='device-pairing'>
                    <DevicePairingSettings />
                </Section>
            </Group>}
        </div>
    );
};
