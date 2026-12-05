// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { ContrastPreference, DisplayPreferences, MotionPreference, TimePreference, formatDateTime, textScaleSteps } from '../../Design/DisplayPreferences';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SetAccessibilityPreferences } from './Preferences/Preferences';
import { contrastToServer, motionToServer, timeToServer } from './preferenceMapping';

const AccessibilityForm = ({ workspaceId, initial }: { workspaceId: string; initial: DisplayPreferences }) => {
    const [command] = SetAccessibilityPreferences.use();
    const runner = useCommandRunner();
    const [draft, setDraft] = useState(initial);
    const [saved, setSaved] = useState(false);
    // The stored preferences can arrive after the form first renders, and change when saved.
    useEffect(() => setDraft(initial), [initial]);
    const change = (patch: Partial<DisplayPreferences>) => { setDraft(current => ({ ...current, ...patch })); setSaved(false); };

    const save = async () => {
        const done = await runner.run(() => {
            command.workspaceId = workspaceId as never;
            command.reducedMotion = motionToServer[draft.reducedMotion];
            command.contrast = contrastToServer[draft.contrast];
            command.textScalePercent = draft.textScalePercent;
            command.timeFormat = timeToServer[draft.timeFormat];
            return command.execute();
        }, 'The accessibility preferences could not be saved.');
        setSaved(done);
    };

    return (
        <Stack spacing={2.5} sx={{ maxWidth: 520 }}>
            <TextField select label='Reduced motion' value={draft.reducedMotion} onChange={e => change({ reducedMotion: e.target.value as MotionPreference })}
                helperText='System follows your operating system. On disables transitions and animation.'>
                <MenuItem value='system'>Follow system</MenuItem>
                <MenuItem value='on'>On</MenuItem>
                <MenuItem value='off'>Off</MenuItem>
            </TextField>
            <TextField select label='Contrast' value={draft.contrast} onChange={e => change({ contrast: e.target.value as ContrastPreference })}
                helperText='High contrast uses stronger text and border colours in both light and dark themes.'>
                <MenuItem value='standard'>Standard</MenuItem>
                <MenuItem value='high'>High</MenuItem>
            </TextField>
            <TextField select label='Text size' value={draft.textScalePercent} onChange={e => change({ textScalePercent: Number(e.target.value) })}
                helperText='Scales text across the app.'>
                {textScaleSteps.map(step => <MenuItem key={step} value={step}>{step}%</MenuItem>)}
            </TextField>
            <TextField select label='Time format' value={draft.timeFormat} onChange={e => change({ timeFormat: e.target.value as TimePreference })}
                helperText={`Example: ${formatDateTime(new Date(2026, 0, 31, 17, 5), draft.timeFormat)}`}>
                <MenuItem value='system'>Follow system</MenuItem>
                <MenuItem value='hour24'>24-hour</MenuItem>
                <MenuItem value='hour12'>12-hour</MenuItem>
            </TextField>
            <Box><Button variant='contained' disabled={runner.busy} onClick={save}>Save preferences</Button></Box>
            <Box role='status'>{saved && <Alert severity='success'>Preferences saved for this workspace.</Alert>}</Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    );
};

export const AccessibilitySettingsPage = () => {
    const { selected } = useSelectedWorkspace();
    const { preferences } = useAccessibility();
    const workspaceId = selected?.id.toString();

    return (
        <Stack spacing={2.5}>
            <Typography variant='h1' component='h1'>Accessibility</Typography>
            <Box><Button component={RouterLink} to='/settings'>Back to settings</Button></Box>
            <Typography color='text.secondary'>These display preferences are stored per workspace and apply while it is selected. They change how the app looks, not what it records.</Typography>
            {workspaceId
                ? <AccessibilityForm key={workspaceId} workspaceId={workspaceId} initial={preferences} />
                : <Alert severity='info'>No workspace is selected, so motion, contrast and time format follow your operating system. Create or select a workspace to save preferences.</Alert>}
            <Typography variant='body2' color='text.secondary'>The interface language is English only. Language selection is planned separately.</Typography>
        </Stack>
    );
};
