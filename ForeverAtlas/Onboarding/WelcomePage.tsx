// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Link as RouterLink, useSearchParams } from 'react-router-dom';
import { Alert, Button, Checkbox, FormControlLabel, MenuItem, Paper, Stack, Step, StepLabel, Stepper, TextField, Typography } from '@mui/material';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharacterMapping } from './Setup/Mapping/CharacterMapping';
import { SourceHealth } from './Setup/SourceHealth';
import { SetupChecklist } from './Checklist/SetupChecklist';

type Source = 'atlas' | 'alts' | 'portable' | 'demo';
const steps = ['Connection', 'Privacy', 'Source', 'Review & mapping', 'Checklist'];

const ConnectorInstructions = ({ workspace }: { workspace?: string }) => (
    <Alert severity='info'>Optional companion: run <code>discover</code> locally, add only the desired <code>WTF/Account</code> files to your connector config, then use <code>import --dry-run 1</code> before <code>sync</code>. Pair to workspace <code>{workspace ?? 'not selected'}</code> and the local app address. Save observations by logging out or reloading the game manually. Remote pairing is not available in M1.</Alert>
);

export const WelcomePage = () => {
    const [params] = useSearchParams();
    const [step, setStep] = useState(0);
    const [consent, setConsent] = useState(false);
    const [source, setSource] = useState<Source>(params.get('source') === 'demo' ? 'demo' : 'atlas');
    const { selected, select } = useSelectedWorkspace();
    const workspace = selected?.id.toString();

    return (
        <Stack gap={2.5} component='section'>
            <Typography variant='h1' component='h1'>Welcome to Forever Atlas</Typography>
            <Stepper activeStep={step} alternativeLabel sx={{ display: { xs: 'none', md: 'flex' } }}>
                {steps.map(label => <Step key={label}><StepLabel>{label}</StepLabel></Step>)}
            </Stepper>
            <Paper variant='outlined' sx={{ p: 2.5 }}>
                <Stack gap={2}>
                    <Typography variant='h2' component='h2'>{step + 1}. {steps[step]}</Typography>
                    {step === 0 && <>
                        <Typography>Local workspace · Up and running without a game connection, keys or an online account.</Typography>
                        <Button disabled sx={{ alignSelf: 'flex-start' }}>Connect to a remote server</Button>
                        <Typography variant='body2' color='text.secondary'>Planned: invite a device to an authenticated self-hosted workspace over TLS. Remote pairing is disabled in this milestone.</Typography>
                    </>}
                    {step === 1 && <>
                        <Typography>Forever Atlas reads user-selected files, not game memory. Imports can contain character names, inventory and money, and are stored locally. Never upload credentials or a whole WTF folder. Review and confirm before recording observations.</Typography>
                        <FormControlLabel control={<Checkbox checked={consent} onChange={event => setConsent(event.target.checked)} />} label='I choose to store the selected observations in this local app.' />
                        <Typography variant='body2' color='text.secondary'>You can skip imports and optional connections. Deleting a workspace from Settings removes it from the app; historical event data requires local store cleanup.</Typography>
                    </>}
                    {step === 2 && <>
                        <TextField select label='Choose a source' value={source} onChange={event => setSource(event.target.value as Source)} sx={{ maxWidth: 340 }}>
                            <MenuItem value='atlas'>Forever Atlas addon</MenuItem><MenuItem value='alts'>Alts Forever addon</MenuItem>
                            <MenuItem value='portable'>Portable JSON</MenuItem><MenuItem value='demo'>Demo (no game needed)</MenuItem>
                        </TextField>
                        {source === 'atlas' && <Typography>Install the Forever Atlas addon in the client’s AddOns folder, log in, then log out or reload to write the file.</Typography>}
                        {source === 'alts' && <Typography>Use the Alts Forever file after a normal logout or reload. Keep an opaque account token per original game account; do not reuse it for a different account.</Typography>}
                        {(source === 'atlas' || source === 'alts') && <ConnectorInstructions workspace={workspace} />}
                        {source === 'portable' && <Typography>Pick a canonical v1 account export or a workspace JSON export. You will review one account snapshot at a time.</Typography>}
                        {source === 'demo' && <Typography>Explore synthetic observations in a separate workspace marked Demo.</Typography>}
                    </>}
                    {step === 3 && <>
                        {source === 'demo' ? <Stack alignItems='flex-start'><LoadDemoButton onLoaded={select} /></Stack> : <>
                            <UploadImport key={`${workspace}:${source}`} workspaceId={workspace} source={source} />
                            <Typography variant='h3' component='h3'>Unknown character context</Typography>
                            <Typography color='text.secondary'>Confirm only what you know. Unknown region, ruleset or faction does not imply a shared market.</Typography>
                            <CharacterMapping key={workspace} workspace={selected?.id} />
                        </>}
                    </>}
                    {step === 4 && <>
                        <Stack component='ul' sx={{ pl: 3, my: 0 }}>
                            <Typography component='li'>Local workspace: {selected?.name ?? 'not selected'}.</Typography>
                            <Typography component='li'>Privacy: {consent ? 'confirmed for this setup' : 'no personal source consent recorded'}.</Typography>
                            <Typography component='li'>Source: {source === 'demo' ? 'demo (synthetic)' : source === 'portable' ? 'portable JSON' : source === 'alts' ? 'Alts Forever' : 'Forever Atlas addon'}.</Typography>
                            <Typography component='li'>Mapping: leave unknown values unmapped unless you can confirm them.</Typography>
                        </Stack>
                        <SourceHealth workspace={selected?.id} />
                        <SetupChecklist workspaceId={workspace} />
                        <Alert severity='info'>Partial observations do not imply empty banks or missing items. The connector sees only files flushed to disk.</Alert>
                    </>}
                </Stack>
            </Paper>
            <Stack direction='row' gap={1} flexWrap='wrap'>
                <Button disabled={step === 0} onClick={() => setStep(step - 1)}>Back</Button>
                {step < 4 && <Button variant='contained' disabled={(step === 1 || step === 2) && !consent && source !== 'demo'} onClick={() => setStep(step + 1)}>{step === 3 ? 'View checklist' : 'Continue'}</Button>}
                {step === 1 && !consent && <>
                    <Button onClick={() => { setSource('demo'); setStep(2); }}>Use demo instead</Button>
                    <Button onClick={() => setStep(4)}>Skip imports</Button>
                </>}
                {step === 4 && <Button variant='contained' component={RouterLink} to='/today'>Go to Today</Button>}
                <Button component={RouterLink} to='/settings'>Settings</Button>
            </Stack>
        </Stack>
    );
};
