// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { SourceHealth } from '../Onboarding/Setup/SourceHealth';
import { CharacterMapping } from '../Onboarding/Setup/Mapping/CharacterMapping';
import { WorkspaceDeletion } from '../Workspaces/Workspace/Deletion/WorkspaceDeletion';
import { WorkspaceImport } from '../Workspaces/Workspace/Import/WorkspaceImport';
import { Box, Button, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { QuestProgressImport } from '../Accounts/Import/QuestProgress/QuestProgressImport';
import { SyndicatorImport } from '../Accounts/Import/Syndicator/SyndicatorImport';
import { BagSyncImport } from '../Accounts/Import/BagSync/BagSyncImport';
import { DataStoreImport } from '../Accounts/Import/DataStore/DataStoreImport';
import { JournalatorImport } from '../Accounts/Import/Journalator/JournalatorImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { LoadWorkshopDemoButton } from '../Workshop/Demo/Load/LoadWorkshopDemoButton';
import { ImportHistoryList } from '../Accounts/Import/History/ImportHistoryList';
import { AddonCompatibilityPanel } from './Addons/AddonCompatibilityPanel';
import { SavedPriceImportPanel } from '../Market/Sources/SavedPriceImporting/SavedPriceImportPanel';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';
import { BrowserNotificationSettings } from '../Notifications/BrowserNotificationSettings';
import { SetupChecklist } from '../Onboarding/Checklist/SetupChecklist';
import { LocaleSetting } from './Display/LocaleSetting';
import { displayText } from './Display/displayText';
import { BackupInstructions } from './Backups/BackupInstructions';

const Section = ({ title, id, children }: { title: string; id?: string; children: ReactNode }) => (
    <Box component='section' id={id} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{title}</Typography>
        {children}
    </Box>
);

export const SettingsPage = () => {
    const { selected, select } = useSelectedWorkspace();
    const { mode, toggle } = useThemeMode();
    const display = useTranslation(displayText);
    const workspaceId = selected?.id.toString();
    const { hash } = useLocation();
    useEffect(() => {
        if (hash) document.getElementById(hash.slice(1))?.scrollIntoView();
    }, [hash, workspaceId]);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
            <Typography variant='h1' component='h1'>Settings</Typography>
            <Section title='Setup' id='setup'>
                <SetupChecklist workspaceId={workspaceId} />
            </Section>
            <BrowserNotificationSettings />
            <Section title='Import & onboarding' id='import-atlas'>
                <Box><Button component={RouterLink} to='/welcome'>Open setup wizard</Button></Box>
                <Typography color='text.secondary'>Import a SavedVariables file from Forever Atlas, Alts Forever, Nova Instance Tracker, NovaWorldBuffs or AltStable. You see a preview before anything is recorded.</Typography>
                <UploadImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title='Syndicator inventory' id='import-syndicator'>
                <SyndicatorImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title='BagSync inventory' id='import-bagsync'>
                <BagSyncImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title='Altoholic / DataStore inventory' id='import-datastore'>
                <DataStoreImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title='Journalator auction log' id='import-journalator'>
                <JournalatorImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title='Quest progress import' id='import-quests'>
                <QuestProgressImport key={workspaceId} workspaceId={workspaceId} />
            </Section>
            <Section title='Demo'>
                <Typography color='text.secondary'>Loads clearly labelled sample characters into a separate demo workspace.</Typography>
                <Box><LoadDemoButton onLoaded={select} /></Box>
                <Typography color='text.secondary'>The workshop demo adds synthetic holdings, professions, a reserve and a cooldown for Inventory, Professions and Workshop.</Typography>
                <Box><LoadWorkshopDemoButton onLoaded={select} /></Box>
            </Section>
            <Section title='Import history'>
                <ImportHistoryList workspaceId={workspaceId} />
            </Section>
            <Section title='Auction House DataBase prices' id='import-ahdb'>
                <SavedPriceImportPanel key={workspaceId} sourceId='ahdb-scan' />
            </Section>
            <Section title='Auctioneer scan prices' id='import-auctioneer'>
                <SavedPriceImportPanel key={workspaceId} sourceId='auctioneer-classic-era-scan' />
            </Section>
            <Section title='Data coverage' id='coverage'>
                <Typography color='text.secondary'>Which sections each character's imports observed, how complete and how old, with what to do in game for each gap.</Typography>
                <Box><Button variant='outlined' component={RouterLink} to='/settings/coverage'>Open data coverage</Button></Box>
            </Section>
            <Section title='Sources & sync health' id='sources'>
                <SourceHealth workspace={selected?.id} />
                <CharacterMapping key={workspaceId} workspace={selected?.id} />
            </Section>
            <Section title='Workspace data'>
                <Typography color='text.secondary'>Exports current account snapshots, not import history, notes or connector settings. Treat the download as private.</Typography>
                {selected && <>
                    <Box><Button variant='outlined' component='a' href={`/api/workspaces/${selected.id}/export`}>Download canonical JSON</Button></Box>
                    <WorkspaceDeletion key={workspaceId} id={selected.id} name={selected.name} />
                </>}
                <WorkspaceImport onImported={select} />
            </Section>
            <Section title='Addons' id='addons'>
                <Typography color='text.secondary'>Which addons are installed, whether they declare the game's Interface number, how fresh their SavedVariables are and where Forever Atlas overlaps with them. Only addon metadata and file ages are read, never SavedVariables content.</Typography>
                <Box><Button component={RouterLink} to='/settings/coverage'>View observed client facts in Data coverage</Button></Box>
                <AddonCompatibilityPanel workspaceId={workspaceId} />
            </Section>
            <Section title='Backups' id='backups'>
                <BackupInstructions />
            </Section>
            <Section title='Diagnostics'>
                <Typography color='text.secondary'>Health checks and a redacted support bundle you can preview before saving.</Typography>
                <Box><Button variant='outlined' component={RouterLink} to='/settings/diagnostics'>Open diagnostics</Button></Box>
            </Section>
            <Section title={display.heading} id='display'>
                <LocaleSetting />
            </Section>
            <Section title='Theme'>
                <Box><Button variant='outlined' onClick={toggle}>{mode === ThemeMode.Light ? 'Switch to dark theme' : 'Switch to light theme'}</Button></Box>
            </Section>
            <Section title='Accessibility'>
                <Typography color='text.secondary'>Reduced motion, contrast, text size and time format for this workspace.</Typography>
                <Box><Button variant='outlined' component={RouterLink} to='/settings/accessibility'>Open accessibility settings</Button></Box>
            </Section>
        </Box>
    );
};
