// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Link as RouterLink, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { onboardingText } from './onboardingText';
import { Alert, Button, Checkbox, FormControlLabel, MenuItem, Paper, Stack, Step, StepLabel, Stepper, TextField, Typography } from '@mui/material';
import { UploadImport } from '../Accounts/Import/Upload/UploadImport';
import { LoadDemoButton } from '../Accounts/Import/Demo/LoadDemoButton';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharacterMapping } from './Setup/Mapping/CharacterMapping';
import { SourceHealth } from './Setup/SourceHealth';
import { GoalSetup } from './Presets/GoalSetup';
import { OwnAddonInstallCheck } from '../Settings/Addons/Report/OwnAddonInstallCheck';

type Source = 'atlas' | 'alts' | 'portable' | 'demo';

const ConnectorInstructions = ({ workspace }: { workspace?: string }) => {
    const { welcome: text } = useTranslation(onboardingText);
    const format = useMessageFormat();
    return <Alert severity='info'>{format.parts(text.connectorInstructions, {
        discover: <code>discover</code>,
        files: <code>WTF/Account</code>,
        dryRun: <code>import --dry-run 1</code>,
        sync: <code>sync</code>,
        workspace: <code>{workspace ?? text.workspaceNotSelected}</code>,
    })}</Alert>;
};

export const WelcomePage = () => {
    const { welcome: text } = useTranslation(onboardingText);
    const format = useMessageFormat();
    const steps = text.steps;
    const [params] = useSearchParams();
    const [step, setStep] = useState(0);
    const [consent, setConsent] = useState(false);
    const [source, setSource] = useState<Source>(params.get('source') === 'demo' ? 'demo' : 'atlas');
    const { selected, select } = useSelectedWorkspace();
    const workspace = selected?.id.toString();

    return (
        <Stack gap={2.5} component='section'>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Stepper activeStep={step} alternativeLabel sx={{ display: { xs: 'none', md: 'flex' } }}>
                {steps.map(label => <Step key={label}><StepLabel>{label}</StepLabel></Step>)}
            </Stepper>
            <Paper variant='outlined' sx={{ p: { xs: 1.5, sm: 2.5 } }}>
                <Stack gap={2}>
                    <Typography variant='h2' component='h2'>{step + 1}. {steps[step]}</Typography>
                    {step === 0 && <>
                        <Typography>{text.localWorkspace}</Typography>
                        <Button disabled sx={{ alignSelf: 'flex-start' }}>{text.connectRemote}</Button>
                        <Typography variant='body2' color='text.secondary'>{text.remotePlanned}</Typography>
                    </>}
                    {step === 1 && <>
                        <Typography>{text.privacy}</Typography>
                        <FormControlLabel control={<Checkbox checked={consent} onChange={event => setConsent(event.target.checked)} />} label={text.consent} />
                        <Typography variant='body2' color='text.secondary'>{text.skipNote}</Typography>
                    </>}
                    {step === 2 && <>
                        <TextField select label={text.chooseSource} value={source} onChange={event => setSource(event.target.value as Source)} sx={{ maxWidth: { sm: 340 } }}>
                            <MenuItem value='atlas'>{text.sourceAtlas}</MenuItem><MenuItem value='alts'>{text.sourceAlts}</MenuItem>
                            <MenuItem value='portable'>{text.sourcePortable}</MenuItem><MenuItem value='demo'>{text.sourceDemo}</MenuItem>
                        </TextField>
                        {source === 'atlas' && <>
                            <Typography>{text.atlasHelp}</Typography>
                            <OwnAddonInstallCheck workspace={selected?.id} />
                        </>}
                        {source === 'alts' && <Typography>{text.altsHelp}</Typography>}
                        {(source === 'atlas' || source === 'alts') && <ConnectorInstructions workspace={workspace} />}
                        {source === 'portable' && <Typography>{text.portableHelp}</Typography>}
                        {source === 'demo' && <Typography>{text.demoHelp}</Typography>}
                    </>}
                    {step === 3 && <>
                        {source === 'demo' ? <Stack alignItems='flex-start'><LoadDemoButton onLoaded={select} /></Stack> : <>
                            <UploadImport key={`${workspace}:${source}`} workspaceId={workspace} source={source} />
                            <Typography variant='h3' component='h3'>{text.unknownContext}</Typography>
                            <Typography color='text.secondary'>{text.unknownContextHelp}</Typography>
                            <CharacterMapping key={workspace} workspace={selected?.id} />
                        </>}
                    </>}
                    {step === 4 && <>
                        <Stack component='ul' sx={{ pl: 3, my: 0 }}>
                            <Typography component='li'>{format.fill(text.summaryWorkspace, { name: selected?.name ?? text.workspaceNotSelected })}</Typography>
                            <Typography component='li'>{format.fill(text.summaryPrivacy, { state: consent ? text.privacyConfirmed : text.privacyNone })}</Typography>
                            <Typography component='li'>{format.fill(text.summarySource, { source: source === 'demo' ? text.summaryDemo : source === 'portable' ? text.summaryPortable : source === 'alts' ? text.summaryAlts : text.summaryAtlas })}</Typography>
                            <Typography component='li'>{text.summaryMapping}</Typography>
                        </Stack>
                        <SourceHealth workspace={selected?.id} />
                        <GoalSetup workspace={selected} onboarding />
                        <Alert severity='info'>{text.partial}</Alert>
                    </>}
                </Stack>
            </Paper>
            <Stack direction='row' gap={1} flexWrap='wrap'>
                <Button disabled={step === 0} onClick={() => setStep(step - 1)}>{text.back}</Button>
                {step < 4 && <Button variant='contained' disabled={(step === 1 || step === 2) && !consent && source !== 'demo'} onClick={() => setStep(step + 1)}>{step === 3 ? text.viewChecklist : text.next}</Button>}
                {step === 1 && !consent && <>
                    <Button onClick={() => { setSource('demo'); setStep(2); }}>{text.useDemo}</Button>
                    <Button onClick={() => setStep(4)}>{text.skipImports}</Button>
                </>}
                {step === 4 && <Button variant='contained' component={RouterLink} to='/today'>{text.goToToday}</Button>}
                <Button component={RouterLink} to='/settings'>{text.settings}</Button>
            </Stack>
        </Stack>
    );
};
