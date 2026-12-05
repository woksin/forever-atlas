// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { DefineDropTarget } from './Defining';
import { AttemptBasis } from '../AttemptBasis';
import { parseEstimate } from '../Tracking/dropAttemptText';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { useCommandRunner } from '../../useCommandRunner';
import { fromLocalInput } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { panelPadding, stackedFormSx } from '../../../Design/responsive';

const row = { display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', ...stackedFormSx } as const;
const instanceListId = 'drop-target-observed-instances';

/** Adds an item to hunt. The drop chance is optional and always the player's own estimate. */
export const DefineDropTargetForm = ({ workspaceId, observedInstances }: { workspaceId: Guid; observedInstances: readonly string[] }) => {
    const [define] = DefineDropTarget.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const runner = useCommandRunner();
    const { form } = useTranslation(farmingText).drop;

    const [itemId, setItemId] = useState('');
    const [name, setName] = useState('');
    const [basis, setBasis] = useState<AttemptBasis>(AttemptBasis.instanceEntry);
    const [instanceName, setInstanceName] = useState('');
    const [sessionTag, setSessionTag] = useState('');
    const [estimateText, setEstimateText] = useState('');
    const [countFromText, setCountFromText] = useState('');

    const areas = [...new Set(routes.data.map(route => route.area))].sort();
    const item = /^\d{1,10}$/.test(itemId) ? Number(itemId) : 0;
    const estimate = parseEstimate(estimateText);
    const countFrom = fromLocalInput(countFromText);
    const basisReady = basis === AttemptBasis.manual
        || (basis === AttemptBasis.instanceEntry && !!instanceName.trim())
        || (basis === AttemptBasis.farmSession && !!sessionTag);
    const valid = item > 0 && item <= 2147483647 && !!name.trim() && basisReady && estimate !== undefined && (!countFromText || !!countFrom);

    const submit = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            const [tagKind, ...tagValue] = sessionTag.split(':');
            const tag = tagValue.join(':');
            define.workspaceId = workspaceId as never;
            define.itemId = item;
            define.name = name.trim();
            define.basis = basis;
            define.instanceName = (basis === AttemptBasis.instanceEntry ? instanceName.trim() : undefined) as never;
            define.routeId = (basis === AttemptBasis.farmSession && tagKind === 'route' ? tag : undefined) as never;
            define.area = (basis === AttemptBasis.farmSession && tagKind === 'area' ? tag : undefined) as never;
            define.estimatedChance = (estimate ?? undefined) as never;
            define.countFrom = countFrom as never;
            return define.execute();
        }, form.failed);
        if (done) {
            setItemId('');
            setName('');
            setEstimateText('');
        }
    };

    return (
        <Paper component='section' variant='outlined' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='h2' component='h2' sx={{ fontSize: '1.1rem' }}>{form.title}</Typography>
            <Box sx={row}>
                <TextField label={form.itemId} size='small' type='number' value={itemId} onChange={event => setItemId(event.target.value)}
                    slotProps={{ htmlInput: { min: 1, max: 2147483647, step: 1 } }} />
                <TextField label={form.name} size='small' value={name} onChange={event => setName(event.target.value)}
                    helperText={form.nameHint} slotProps={{ htmlInput: { maxLength: 120 } }} />
            </Box>
            <Box sx={row}>
                <TextField select label={form.basis} size='small' value={basis} sx={{ minWidth: 260 }}
                    onChange={event => setBasis(Number(event.target.value) as AttemptBasis)}>
                    <MenuItem value={AttemptBasis.instanceEntry}>{form.basisInstance}</MenuItem>
                    <MenuItem value={AttemptBasis.farmSession}>{form.basisSession}</MenuItem>
                    <MenuItem value={AttemptBasis.manual}>{form.basisManual}</MenuItem>
                </TextField>
                {basis === AttemptBasis.instanceEntry && <>
                    <TextField label={form.instanceName} size='small' value={instanceName} onChange={event => setInstanceName(event.target.value)}
                        helperText={form.instanceHint}
                        slotProps={{ htmlInput: { list: instanceListId, maxLength: 120 } }} />
                    <datalist id={instanceListId}>{observedInstances.map(instance => <option key={instance} value={instance} />)}</datalist>
                </>}
                {basis === AttemptBasis.farmSession && (
                    <TextField select label={form.routeOrArea} size='small' value={sessionTag} sx={{ minWidth: 260 }}
                        onChange={event => setSessionTag(event.target.value)} helperText={form.routeHint}>
                        {routes.data.map(route => <MenuItem key={`route:${route.routeId}`} value={`route:${route.routeId}`}>{fillTemplate(form.routeOption, { name: route.name })}</MenuItem>)}
                        {areas.map(area => <MenuItem key={`area:${area}`} value={`area:${area}`}>{fillTemplate(form.areaOption, { area })}</MenuItem>)}
                    </TextField>
                )}
            </Box>
            <Box sx={row}>
                <TextField label={form.estimate} size='small' value={estimateText} sx={{ minWidth: 260 }}
                    onChange={event => setEstimateText(event.target.value)} error={estimate === undefined}
                    helperText={estimate === undefined ? form.estimateInvalid : form.estimateHint} />
                <TextField label={form.countFrom} size='small' type='datetime-local' value={countFromText}
                    onChange={event => setCountFromText(event.target.value)} slotProps={{ inputLabel: { shrink: true } }}
                    helperText={form.countFromHint} />
            </Box>
            <Box sx={row}>
                <Button variant='contained' disabled={runner.busy || !valid} onClick={submit}>{form.submit}</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
