// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Box, Button, Chip, LinearProgress, Paper, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AddonCompatibilityForWorkspace } from '../../Settings/Addons/Report/Report';
import { ImportHistory } from '../../Accounts/Import/History/History';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { cellOf, summarize } from '../../Settings/Coverage/coverage';
import { buildChecklist, ChecklistInput, StepState } from './checklist';

const stateLabel: Record<StepState, string> = { done: 'Done', todo: 'To do', na: 'Not applicable' };
const stateColor: Record<StepState, 'success' | 'warning' | 'default'> = { done: 'success', todo: 'warning', na: 'default' };

const dismissKey = (workspaceId?: string) => `forever-atlas.setup-checklist.dismissed.${workspaceId ?? 'none'}`;

/** Setup progress derived from existing reads only. Dismissal is stored in this browser per workspace. */
export const SetupChecklist = ({ workspaceId }: { workspaceId?: string }) => {
    const id = workspaceId ? Guid.parse(workspaceId) : undefined;
    const [report] = AddonCompatibilityForWorkspace.when(!!id).use(id ? { workspaceId: id } : undefined);
    const [history] = ImportHistory.when(!!id).use(id ? { workspaceId: id } : undefined);
    const [roster] = CharactersInWorkspace.when(!!id).use(id ? { workspaceId: id } : undefined);
    const notifications = useContext(BrowserNotificationContext);
    const [dismissed, setDismissed] = useState(() => localStorage.getItem(dismissKey(workspaceId)) === '1');

    const setDismiss = (value: boolean) => {
        if (value) localStorage.setItem(dismissKey(workspaceId), '1'); else localStorage.removeItem(dismissKey(workspaceId));
        setDismissed(value);
    };

    const latest = report.data[0];
    const characters = roster.hasData ? roster.data : [];
    const input: ChecklistInput = {
        hasWorkspace: !!workspaceId,
        report: latest && {
            targetInterface: latest.targetInterface, scannedAt: latest.scannedAt,
            addons: latest.addons.map(addon => ({
                folder: addon.folder, title: addon.title, interfaceMatch: addon.interfaceMatch, hasFiles: addon.files.length > 0,
                known: addon.known && { name: addon.known.name, adapter: addon.known.adapter, importPath: addon.known.importPath },
            })),
        },
        imports: (history.hasData ? history.data : []).map(batch => ({ sourceName: String(batch.sourceName), viaConnector: !!batch.viaConnector, isDemo: batch.isDemo })),
        characters: characters.map(c => ({ region: String(c.region ?? ''), ruleset: String(c.ruleset ?? ''), faction: c.faction ?? undefined })),
        notifications: !notifications ? 'unavailable' : notifications.enabled ? 'enabled' : 'disabled',
        coverage: summarize(Object.fromEntries(characters.map(c => [c.id.toString(), [
            cellOf('bags', { completeness: c.bagsCompleteness, observedAt: c.bagsObservedAt }),
            cellOf('bank', { completeness: c.bankCompleteness, observedAt: c.bankObservedAt }),
            cellOf('currency', { completeness: c.currencyCompleteness, observedAt: c.currencyObservedAt }),
        ]]))),
    };
    const steps = buildChecklist(input);
    const applicable = steps.filter(step => step.state !== 'na');
    const done = applicable.filter(step => step.state === 'done').length;

    if (dismissed) return <Box><Button size='small' onClick={() => setDismiss(false)}>Show setup checklist</Button></Box>;
    return (
        <Paper variant='outlined' component='section' aria-label='Setup checklist' sx={{ p: 2 }}>
            <Stack gap={1.5}>
                <Stack direction='row' justifyContent='space-between' alignItems='center' gap={2}>
                    <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>Setup checklist · {done} of {applicable.length}</Typography>
                    <Button size='small' onClick={() => setDismiss(true)}>Dismiss</Button>
                </Stack>
                <LinearProgress variant='determinate' value={applicable.length === 0 ? 0 : (done / applicable.length) * 100} aria-label='Setup progress' />
                <Typography variant='body2' color='text.secondary'>Derived from this workspace's current data. Everything here is optional; unknown stays unknown.</Typography>
                <Stack component='ul' gap={1.5} sx={{ m: 0, p: 0, listStyle: 'none' }}>
                    {steps.map(step => (
                        <Box component='li' key={step.id}>
                            <Stack direction='row' gap={1} alignItems='center' flexWrap='wrap'>
                                <Chip size='small' color={stateColor[step.state]} label={stateLabel[step.state]} />
                                <Typography variant='subtitle2'>{step.title}</Typography>
                            </Stack>
                            <Typography variant='body2' color='text.secondary'>{step.why}{step.next ? ` ${step.next}` : ''}</Typography>
                            {step.link && step.state !== 'done' && <Button size='small' component={RouterLink} to={step.link}>{step.linkLabel ?? 'Open'}</Button>}
                        </Box>
                    ))}
                </Stack>
            </Stack>
        </Paper>
    );
};
