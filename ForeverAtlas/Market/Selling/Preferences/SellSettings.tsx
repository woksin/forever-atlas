// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Chip, FormControlLabel, MenuItem, Switch, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { SetSellKeepItem } from '../Keeping/Keeping';
import { SetSellThresholds } from '../Thresholds/Thresholds';
import { SellMarketEvidence } from './SellMarketEvidence';
import { SellPreferences, SellThreshold } from './Preferences';

const defaults = { maxAgeHours: 4, minimumConfidence: 'medium', includeFixture: false };
const formRow = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center' };

const ThresholdEditor = ({ workspaceId, current }: { workspaceId: Guid; current: SellThreshold }) => {
    const [hours, setHours] = useState(String(current.maxAgeHours));
    const [confidence, setConfidence] = useState(current.minimumConfidence);
    const [includeFixture, setIncludeFixture] = useState(current.includeFixture);
    const [command] = SetSellThresholds.use();
    const { busy, errors, succeeded, run } = useCommandRunner('Could not save the auction thresholds.');
    const valid = Number.isInteger(Number(hours)) && Number(hours) >= 1 && Number(hours) <= 168;
    const save = () => run(() => {
        command.workspaceId = workspaceId;
        command.maxAgeHours = Number(hours);
        command.minimumConfidence = confidence;
        command.includeFixture = includeFixture;
        return command.execute();
    });
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>Auction thresholds</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label='Max ask age in hours' value={hours} error={!valid} onChange={event => setHours(event.target.value)} />
            <TextField select size='small' label='Minimum confidence' value={confidence} onChange={event => setConfidence(event.target.value)} sx={{ minWidth: 180 }}>
                {['low', 'medium', 'high'].map(level => <MenuItem key={level} value={level}>{level}</MenuItem>)}
            </TextField>
            <FormControlLabel control={<Switch checked={includeFixture} onChange={event => setIncludeFixture(event.target.checked)} />} label='Allow synthetic fixtures in the app only' />
            <Button disabled={busy || !valid} onClick={save}>Save thresholds</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>Thresholds saved.</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

const KeepList = ({ workspaceId, itemIds }: { workspaceId: Guid; itemIds: number[] }) => {
    const [itemId, setItemId] = useState('');
    const [command] = SetSellKeepItem.use();
    const { busy, errors, run } = useCommandRunner('Could not update the keep-list.');
    const id = Number(itemId);
    const valid = Number.isInteger(id) && id > 0 && id <= 2147483647;
    const setKeep = async (item: number, keep: boolean) => {
        if (await run(() => {
            command.workspaceId = workspaceId;
            command.itemId = item;
            command.keep = keep;
            return command.execute();
        }) && keep) setItemId('');
    };
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>Workspace keep-list</Typography>
        <Typography variant='body2'>Items here are kept on every character. Remove an entry to let the advisor evaluate those stacks again.</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label='Item ID' value={itemId} onChange={event => setItemId(event.target.value)} />
            <Button disabled={!valid || busy || itemIds.includes(id)} onClick={() => setKeep(id, true)}>Keep item</Button>
        </Box>
        <Box sx={formRow}>
            {itemIds.length === 0 && <Typography variant='body2'>No keep-list items.</Typography>}
            {itemIds.map(item => <Chip key={item} label={`Item ${item}`} disabled={busy} onDelete={() => setKeep(item, false)} />)}
        </Box>
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

export const SellSettings = ({ workspaceId, preferences, marketKeys }: {
    workspaceId: Guid; preferences?: SellPreferences; marketKeys: string[];
}) => <Accordion variant='outlined' disableGutters>
    <AccordionSummary><Typography>Sell advisor settings and price evidence</Typography></AccordionSummary>
    <AccordionDetails sx={{ display: 'grid', gap: 3 }}>
        <KeepList workspaceId={workspaceId} itemIds={preferences?.keepItemIds ?? []} />
        <ThresholdEditor workspaceId={workspaceId} current={preferences?.threshold ?? defaults} />
        <SellMarketEvidence workspaceId={workspaceId} marketKeys={marketKeys} preferences={preferences} />
    </AccordionDetails>
</Accordion>;
