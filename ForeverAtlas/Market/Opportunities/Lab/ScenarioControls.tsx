// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Checkbox, FormControlLabel, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { AcquisitionStrategy } from '../AcquisitionStrategy';
import { ScenarioPreset } from './Lab';
import { labText } from './labText';

const horizons = [2, 6, 24, 72, 168];

type Fields = Pick<ScenarioPreset, 'amount' | 'cashCapCopper' | 'targetCopper' | 'fallbackCopper' | 'feeBasisPoints' |
    'lostFeesCopper' | 'openDepositCopper' | 'baseTargetUnits' | 'optimisticTargetUnits'>;

export type ScenarioDraft = Record<keyof Fields, string> & Pick<ScenarioPreset, 'strategy' | 'horizonHours'> & {
    liquidateFallback: boolean;
    replayExpired: boolean;
};

export const initialDraft = (preset: ScenarioPreset): ScenarioDraft => ({
    strategy: preset.strategy,
    amount: String(preset.amount),
    horizonHours: preset.horizonHours,
    cashCapCopper: preset.cashCapCopper,
    targetCopper: preset.targetCopper,
    fallbackCopper: preset.fallbackCopper,
    feeBasisPoints: String(preset.feeBasisPoints),
    lostFeesCopper: preset.lostFeesCopper,
    openDepositCopper: preset.openDepositCopper,
    baseTargetUnits: String(preset.baseTargetUnits),
    optimisticTargetUnits: String(preset.optimisticTargetUnits),
    liquidateFallback: false,
    replayExpired: false,
});

export const ScenarioControls = ({ draft, onChange }: { draft: ScenarioDraft; onChange: (draft: ScenarioDraft) => void }) => {
    const text = useTranslation(labText);
    const prefix = draft.strategy === AcquisitionStrategy.priceGapScenario;
    const fields: readonly [keyof Fields, string][] = [
        ['amount', prefix ? text.tiers : text.requested], ['cashCapCopper', text.cap], ['targetCopper', text.target],
        ['fallbackCopper', text.fallback], ['feeBasisPoints', text.fee], ['lostFeesCopper', text.lost],
        ['openDepositCopper', text.open], ['baseTargetUnits', text.baseSold], ['optimisticTargetUnits', text.optimisticSold],
    ];

    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={2}>
            <Typography variant='h6' component='h2'>{text.controls}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.controlsNote}</Typography>
            <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))', lg: 'repeat(3, minmax(0, 1fr))' } }}>
                <TextField select size='small' label={text.strategy} value={draft.strategy}
                    onChange={event => onChange({ ...draft, strategy: Number(event.target.value) === AcquisitionStrategy.fixedQuantity
                        ? AcquisitionStrategy.fixedQuantity : AcquisitionStrategy.priceGapScenario })}>
                    <MenuItem value={AcquisitionStrategy.priceGapScenario}>{text.prefix}</MenuItem>
                    <MenuItem value={AcquisitionStrategy.fixedQuantity}>{text.fixed}</MenuItem>
                </TextField>
                <TextField select size='small' label={text.horizon} value={draft.horizonHours}
                    onChange={event => onChange({ ...draft, horizonHours: Number(event.target.value) })}>
                    {horizons.map(hours => <MenuItem key={hours} value={hours}>{hours}</MenuItem>)}
                </TextField>
                {fields.map(([field, label]) => <TextField key={field} size='small' label={label} value={draft[field]}
                    slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 16 } }}
                    onChange={event => onChange({ ...draft, [field]: event.target.value })} />)}
            </Box>
            <Box>
                <FormControlLabel label={text.liquidate} control={<Checkbox checked={draft.liquidateFallback}
                    onChange={(_, checked) => onChange({ ...draft, liquidateFallback: checked })} />} />
                <FormControlLabel label={text.expired} control={<Checkbox checked={draft.replayExpired}
                    onChange={(_, checked) => onChange({ ...draft, replayExpired: checked })} />} />
            </Box>
        </Stack>
    </Paper>;
};
