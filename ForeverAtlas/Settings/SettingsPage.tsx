// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Box, Button, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { LoadWorkshopDemoButton } from '../Workshop/Demo/Load/LoadWorkshopDemoButton';
import { ImportHistoryList } from '../Accounts/Import/History/ImportHistoryList';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';

const Section = ({ title, children }: { title: string; children: ReactNode }) => (
    <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{title}</Typography>
        {children}
    </Box>
);

export const SettingsPage = () => {
    const { selected, select } = useSelectedWorkspace();
    const { mode, toggle } = useThemeMode();
    const workspaceId = selected?.id.toString();

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
            <Typography variant='h1' component='h1'>Settings</Typography>
            <Section title='Import & onboarding'>
                <Typography color='text.secondary'>Import the SavedVariables file written by the ForeverAtlas addon. You see a preview before anything is recorded.</Typography>
                <UploadImport workspaceId={workspaceId} />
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
            <Section title='Theme'>
                <Box><Button variant='outlined' onClick={toggle}>{mode === ThemeMode.Light ? 'Switch to dark theme' : 'Switch to light theme'}</Button></Box>
            </Section>
        </Box>
    );
};
