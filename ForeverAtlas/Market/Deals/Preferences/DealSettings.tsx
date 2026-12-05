// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useState } from 'react';
import {
    Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Checkbox, Chip, FormControlLabel, MenuItem, Switch, TextField, Typography,
} from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { stackedFormSx } from '../../../Design/responsive';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { formatPrice, parsePrice } from '../../marketFormat';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { computedKinds, confidenceLevels, dealLabel, dealText } from '../dealText';
import { SetDealItemExclusion } from '../Excluding/Excluding';
import { SetDealThresholds } from '../Setting/Setting';
import { DealPreferences } from './Preferences';

const formRow = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx };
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
    const { settings, kinds: kindLabels, confidence: confidenceLabels } = useTranslation(dealText);
    const [percent, setPercent] = useState(String(current.belowTypicalPercent));
    const [hours, setHours] = useState(String(current.maxScanAgeHours));
    const [showStale, setShowStale] = useState(current.showStale);
    const [samples, setSamples] = useState(String(current.minimumHistorySamples));
    const [confidence, setConfidence] = useState(current.minimumConfidence);
    // The price parser accepts g/s/c input but not grouping separators.
    const [profit, setProfit] = useState(formatPrice(current.minimumProfitCopper).replace(/,/g, ''));
    const [kinds, setKinds] = useState<string[]>([...current.kinds]);
    const [command] = SetDealThresholds.use();
    const { busy, errors, succeeded, run } = useCommandRunner(settings.saveFailure);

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
        <Typography variant='h3'>{settings.thresholds}</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label={settings.typical} value={percent} error={!percentValid}
                helperText={settings.typicalHelp} onChange={event => setPercent(event.target.value)} sx={{ minWidth: { sm: 260 } }} />
            <TextField size='small' type='number' label={settings.age} value={hours} error={!hoursValid}
                helperText={settings.ageHelp} onChange={event => setHours(event.target.value)} />
            <TextField size='small' type='number' label={settings.history} value={samples} error={!samplesValid}
                helperText={settings.historyHelp} onChange={event => setSamples(event.target.value)} />
            <TextField select size='small' label={settings.confidence} value={confidence} helperText={settings.confidenceHelp}
                onChange={event => setConfidence(event.target.value)} sx={{ minWidth: { sm: 180 } }}>
                {confidenceLevels.map(level => <MenuItem key={level} value={level}>{dealLabel(confidenceLabels, level)}</MenuItem>)}
            </TextField>
            <TextField size='small' label={settings.gap} value={profit} error={!profitValid}
                helperText={settings.gapHelp} onChange={event => setProfit(event.target.value)} />
        </Box>
        <Box sx={formRow}>
            {computedKinds.map(kind => <FormControlLabel key={kind} label={dealLabel(kindLabels, kind)}
                control={<Checkbox checked={kinds.includes(kind)} onChange={event => toggleKind(kind, event.target.checked)} />} />)}
            <FormControlLabel control={<Switch checked={showStale} onChange={event => setShowStale(event.target.checked)} />}
                label={settings.showStale} />
            <Button disabled={busy || !valid} onClick={save}>{settings.save}</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>{settings.saved}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

const ExcludedItems = ({ workspaceId, itemIds }: { workspaceId: Guid; itemIds: number[] }) => {
    const { settings } = useTranslation(dealText);
    const format = useMessageFormat();
    const [itemId, setItemId] = useState('');
    const [command] = SetDealItemExclusion.use();
    const { busy, errors, run } = useCommandRunner(settings.exclusionFailure);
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
        <Typography variant='h3'>{settings.exclusions}</Typography>
        <Typography variant='body2'>{settings.exclusionsHelp}</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label={settings.itemId} value={itemId} onChange={event => setItemId(event.target.value)} />
            <Button disabled={!valid || busy || itemIds.includes(id)} onClick={() => setExcluded(id, true)}>{settings.addExclusion}</Button>
        </Box>
        <Box sx={formRow}>
            {itemIds.length === 0 && <Typography variant='body2'>{settings.noExclusions}</Typography>}
            {itemIds.map(item => <Chip key={item} label={format.fill(settings.excludedItem, { id: item })} disabled={busy} onDelete={() => setExcluded(item, false)} />)}
        </Box>
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

/** Deal thresholds and excluded items of the workspace. Saving them recomputes the list. */
export const DealSettings = ({ workspaceId, preferences }: { workspaceId: Guid; preferences?: DealPreferences }) => {
    const { settings } = useTranslation(dealText);
    const thresholds = preferences?.thresholds ?? defaultThresholds;
    return <Accordion variant='outlined' disableGutters>
        <AccordionSummary><Typography>{settings.title}</Typography></AccordionSummary>
        <AccordionDetails sx={{ display: 'grid', gap: 3 }}>
            <ThresholdEditor key={JSON.stringify(thresholds)} workspaceId={workspaceId} current={thresholds} />
            <ExcludedItems workspaceId={workspaceId} itemIds={preferences?.excludedItemIds ?? []} />
        </AccordionDetails>
    </Accordion>;
};
