// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import {
    Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Checkbox, Chip, FormControlLabel, MenuItem, Switch, TextField, Typography,
} from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { formatPrice, parsePrice } from '../../marketFormat';
import { computedKinds, kindLabel } from '../dealText';
import { SetDealItemExclusion } from '../Excluding/Excluding';
import { SetDealThresholds } from '../Setting/Setting';
import { DealPreferences } from './Preferences';

const formRow = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center' };
const maxProfitCopper = 100_000_000_000;

/** The server defaults, shown until the workspace saves its own thresholds. */
export const defaultThresholds = {
    belowTypicalPercent: 60, maxScanAgeHours: 24, showStale: false, minimumHistorySamples: 6, minimumConfidence: 'medium',
    minimumProfitCopper: 0, kinds: computedKinds,
};

type Thresholds = typeof defaultThresholds;

const wholeBetween = (text: string, minimum: number, maximum: number) =>
    text.trim() !== '' && Number.isInteger(Number(text)) && Number(text) >= minimum && Number(text) <= maximum;

const ThresholdEditor = ({ workspaceId, current }: { workspaceId: Guid; current: Thresholds }) => {
    const [percent, setPercent] = useState(String(current.belowTypicalPercent));
    const [hours, setHours] = useState(String(current.maxScanAgeHours));
    const [showStale, setShowStale] = useState(current.showStale);
    const [samples, setSamples] = useState(String(current.minimumHistorySamples));
    const [confidence, setConfidence] = useState(current.minimumConfidence);
    const [profit, setProfit] = useState(formatPrice(current.minimumProfitCopper));
    const [kinds, setKinds] = useState<string[]>([...current.kinds]);
    const [command] = SetDealThresholds.use();
    const { busy, errors, succeeded, run } = useCommandRunner('Could not save the deal thresholds.');

    const profitCopper = parsePrice(profit);
    const percentValid = wholeBetween(percent, 1, 99);
    const hoursValid = wholeBetween(hours, 1, 168);
    const samplesValid = wholeBetween(samples, 3, 500);
    const profitValid = profitCopper !== undefined && profitCopper <= maxProfitCopper;
    const valid = percentValid && hoursValid && samplesValid && profitValid;

    const toggleKind = (kind: string, on: boolean) => setKinds(on ? [...kinds.filter(other => other !== kind), kind] : kinds.filter(other => other !== kind));
    const save = () => run(() => {
        command.workspaceId = workspaceId;
        command.belowTypicalPercent = Number(percent);
        command.maxScanAgeHours = Number(hours);
        command.showStale = showStale;
        command.minimumHistorySamples = Number(samples);
        command.minimumConfidence = confidence;
        command.minimumProfitCopper = profitCopper ?? 0;
        command.kinds = computedKinds.filter(kind => kinds.includes(kind));
        return command.execute();
    });

    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>Thresholds</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label='Below typical: ask under % of typical' value={percent} error={!percentValid}
                helperText='1 to 99' onChange={event => setPercent(event.target.value)} sx={{ minWidth: 260 }} />
            <TextField size='small' type='number' label='Max scan age in hours' value={hours} error={!hoursValid}
                helperText='1 to 168' onChange={event => setHours(event.target.value)} />
            <TextField size='small' type='number' label='Minimum earlier priced scans' value={samples} error={!samplesValid}
                helperText='3 to 500, within 7 days' onChange={event => setSamples(event.target.value)} />
            <TextField select size='small' label='Minimum confidence' value={confidence} helperText='Of the typical price'
                onChange={event => setConfidence(event.target.value)} sx={{ minWidth: 180 }}>
                {['low', 'medium', 'high'].map(level => <MenuItem key={level} value={level}>{level}</MenuItem>)}
            </TextField>
            <TextField size='small' label='Minimum gap' value={profit} error={!profitValid}
                helperText='For example 50s or 1g 20s' onChange={event => setProfit(event.target.value)} />
        </Box>
        <Box sx={formRow}>
            {computedKinds.map(kind => <FormControlLabel key={kind} label={kindLabel(kind)}
                control={<Checkbox checked={kinds.includes(kind)} onChange={event => toggleKind(kind, event.target.checked)} />} />)}
            <FormControlLabel control={<Switch checked={showStale} onChange={event => setShowStale(event.target.checked)} />}
                label='List deals from stale scans, marked stale' />
            <Button disabled={busy || !valid} onClick={save}>Save thresholds</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>Thresholds saved.</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

const ExcludedItems = ({ workspaceId, itemIds }: { workspaceId: Guid; itemIds: number[] }) => {
    const [itemId, setItemId] = useState('');
    const [command] = SetDealItemExclusion.use();
    const { busy, errors, run } = useCommandRunner('Could not update the excluded items.');
    const id = Number(itemId);
    const valid = Number.isInteger(id) && id > 0 && id <= 2147483647;
    const setExcluded = async (item: number, excluded: boolean) => {
        if (await run(() => {
            command.workspaceId = workspaceId;
            command.itemId = item;
            command.excluded = excluded;
            return command.execute();
        }) && excluded) setItemId('');
    };
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>Excluded items</Typography>
        <Typography variant='body2'>An excluded item never appears as a deal in this workspace. Remove an entry to consider it again.</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label='Item ID' value={itemId} onChange={event => setItemId(event.target.value)} />
            <Button disabled={!valid || busy || itemIds.includes(id)} onClick={() => setExcluded(id, true)}>Exclude item</Button>
        </Box>
        <Box sx={formRow}>
            {itemIds.length === 0 && <Typography variant='body2'>No excluded items.</Typography>}
            {itemIds.map(item => <Chip key={item} label={`Item ${item}`} disabled={busy} onDelete={() => setExcluded(item, false)} />)}
        </Box>
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

/** Deal thresholds and excluded items of the workspace. Saving them recomputes the list. */
export const DealSettings = ({ workspaceId, preferences }: { workspaceId: Guid; preferences?: DealPreferences }) => {
    const thresholds = preferences?.thresholds ?? defaultThresholds;
    return <Accordion variant='outlined' disableGutters>
        <AccordionSummary><Typography>Deal settings</Typography></AccordionSummary>
        <AccordionDetails sx={{ display: 'grid', gap: 3 }}>
            <ThresholdEditor key={JSON.stringify(thresholds)} workspaceId={workspaceId} current={thresholds} />
            <ExcludedItems workspaceId={workspaceId} itemIds={preferences?.excludedItemIds ?? []} />
        </AccordionDetails>
    </Accordion>;
};
