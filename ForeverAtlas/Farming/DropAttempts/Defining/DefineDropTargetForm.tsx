// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { DefineDropTarget } from './Defining';
import { AttemptBasis } from '../AttemptBasis';
import { parseEstimate } from '../Tracking/dropAttemptText';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { useCommandRunner } from '../../useCommandRunner';
import { fromLocalInput } from '../../money';

const row = { display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' } as const;
const instanceListId = 'drop-target-observed-instances';

/** Adds an item to hunt. The drop chance is optional and always the player's own estimate. */
export const DefineDropTargetForm = ({ workspaceId, observedInstances }: { workspaceId: Guid; observedInstances: readonly string[] }) => {
    const [define] = DefineDropTarget.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const runner = useCommandRunner();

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
        }, 'The drop target could not be added.');
        if (done) {
            setItemId('');
            setName('');
            setEstimateText('');
        }
    };

    return (
        <Paper component='section' variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='h2' component='h2' sx={{ fontSize: '1.1rem' }}>Hunt an item</Typography>
            <Box sx={row}>
                <TextField label='Item ID' size='small' type='number' value={itemId} onChange={event => setItemId(event.target.value)}
                    slotProps={{ htmlInput: { min: 1, max: 2147483647, step: 1 } }} />
                <TextField label='Name' size='small' value={name} onChange={event => setName(event.target.value)}
                    helperText='Mount, pet, recipe or rare drop' slotProps={{ htmlInput: { maxLength: 120 } }} />
            </Box>
            <Box sx={row}>
                <TextField select label='What counts as an attempt' size='small' value={basis} sx={{ minWidth: 260 }}
                    onChange={event => setBasis(Number(event.target.value) as AttemptBasis)}>
                    <MenuItem value={AttemptBasis.instanceEntry}>Each entry into an instance</MenuItem>
                    <MenuItem value={AttemptBasis.farmSession}>Each ended farm session on a route or area</MenuItem>
                    <MenuItem value={AttemptBasis.manual}>Only attempts I add by hand</MenuItem>
                </TextField>
                {basis === AttemptBasis.instanceEntry && <>
                    <TextField label='Instance name' size='small' value={instanceName} onChange={event => setInstanceName(event.target.value)}
                        helperText='As it appears in your imported or logged instance entries'
                        slotProps={{ htmlInput: { list: instanceListId, maxLength: 120 } }} />
                    <datalist id={instanceListId}>{observedInstances.map(instance => <option key={instance} value={instance} />)}</datalist>
                </>}
                {basis === AttemptBasis.farmSession && (
                    <TextField select label='Route or area' size='small' value={sessionTag} sx={{ minWidth: 260 }}
                        onChange={event => setSessionTag(event.target.value)} helperText='The route catalog is a synthetic placeholder'>
                        {routes.data.map(route => <MenuItem key={`route:${route.routeId}`} value={`route:${route.routeId}`}>Route: {route.name}</MenuItem>)}
                        {areas.map(area => <MenuItem key={`area:${area}`} value={`area:${area}`}>Area: {area} (any route)</MenuItem>)}
                    </TextField>
                )}
            </Box>
            <Box sx={row}>
                <TextField label='Your estimate, % per attempt (optional)' size='small' value={estimateText} sx={{ minWidth: 260 }}
                    onChange={event => setEstimateText(event.target.value)} error={estimate === undefined}
                    helperText={estimate === undefined ? 'Enter a percentage above 0 and up to 100, or leave empty.' : 'Leave empty if unknown. Atlas has no drop rates.'} />
                <TextField label='Count from (optional)' size='small' type='datetime-local' value={countFromText}
                    onChange={event => setCountFromText(event.target.value)} slotProps={{ inputLabel: { shrink: true } }}
                    helperText='Empty counts all your recorded history' />
            </Box>
            <Box sx={row}>
                <Button variant='contained' disabled={runner.busy || !valid} onClick={submit}>Add target</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
