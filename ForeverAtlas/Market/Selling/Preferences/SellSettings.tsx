// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Chip, FormControlLabel, MenuItem, Switch, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { stackedFormSx } from '../../../Design/responsive';
import { useSellLabels } from '../useSellLabels';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { SetSellKeepItem } from '../Keeping/Keeping';
import { SetSellThresholds } from '../Thresholds/Thresholds';
import { AuctionAssumptionsEditor } from '../Assumptions/AuctionAssumptionsEditor';
import { SellMarketEvidence } from './SellMarketEvidence';
import { SellPreferences, SellThreshold } from './Preferences';

const defaults = { maxAgeHours: 4, minimumConfidence: 'medium', includeFixture: false };
const formRow = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx };

const ThresholdEditor = ({ workspaceId, current }: { workspaceId: Guid; current: SellThreshold }) => {
    const { text } = useSellLabels();
    const [hours, setHours] = useState(String(current.maxAgeHours));
    const [confidence, setConfidence] = useState(current.minimumConfidence);
    const [includeFixture, setIncludeFixture] = useState(current.includeFixture);
    const [command] = SetSellThresholds.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.settings.thresholds.failure);
    const valid = Number.isInteger(Number(hours)) && Number(hours) >= 1 && Number(hours) <= 168;
    const save = () => run(() => {
        command.workspaceId = workspaceId;
        command.maxAgeHours = Number(hours);
        command.minimumConfidence = confidence;
        command.includeFixture = includeFixture;
        return command.execute();
    });
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>{text.settings.thresholds.title}</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label={text.settings.thresholds.maxAge} value={hours} error={!valid} onChange={event => setHours(event.target.value)} />
            <TextField select size='small' label={text.settings.thresholds.confidence} value={confidence} onChange={event => setConfidence(event.target.value)} sx={{ minWidth: { sm: 180 } }}>
                {(['low', 'medium', 'high'] as const).map(level => <MenuItem key={level} value={level}>{text.settings.thresholds[level]}</MenuItem>)}
            </TextField>
            <FormControlLabel control={<Switch checked={includeFixture} onChange={event => setIncludeFixture(event.target.checked)} />} label={text.settings.thresholds.includeFixture} />
            <Button disabled={busy || !valid} onClick={save}>{text.settings.thresholds.save}</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>{text.settings.thresholds.saved}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

const KeepList = ({ workspaceId, itemIds }: { workspaceId: Guid; itemIds: number[] }) => {
    const { text, format } = useSellLabels();
    const [itemId, setItemId] = useState('');
    const [command] = SetSellKeepItem.use();
    const { busy, errors, run } = useCommandRunner(text.settings.keep.failure);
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
        <Typography variant='h3'>{text.settings.keep.title}</Typography>
        <Typography variant='body2'>{text.settings.keep.note}</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label={text.settings.keep.itemId} value={itemId} onChange={event => setItemId(event.target.value)} />
            <Button disabled={!valid || busy || itemIds.includes(id)} onClick={() => setKeep(id, true)}>{text.settings.keep.keepItem}</Button>
        </Box>
        <Box sx={formRow}>
            {itemIds.length === 0 && <Typography variant='body2'>{text.settings.keep.empty}</Typography>}
            {itemIds.map(item => <Chip key={item} label={format.fill(text.settings.keep.item, { id: item })} disabled={busy} onDelete={() => setKeep(item, false)} />)}
        </Box>
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

export const SellSettings = ({ workspaceId, preferences, marketKeys }: {
    workspaceId: Guid; preferences?: SellPreferences; marketKeys: string[];
}) => {
    const { text } = useSellLabels();
    return <Accordion variant='outlined' disableGutters>
    <AccordionSummary><Typography>{text.settings.title}</Typography></AccordionSummary>
    <AccordionDetails sx={{ display: 'grid', gap: 3 }}>
        <KeepList workspaceId={workspaceId} itemIds={preferences?.keepItemIds ?? []} />
        <ThresholdEditor workspaceId={workspaceId} current={preferences?.threshold ?? defaults} />
        <AuctionAssumptionsEditor key={`${workspaceId}:${JSON.stringify(preferences?.auctionAssumptions ?? null)}`} workspaceId={workspaceId} current={preferences?.auctionAssumptions} />
        <SellMarketEvidence workspaceId={workspaceId} marketKeys={marketKeys} preferences={preferences} />
    </AccordionDetails>
</Accordion>;
};
