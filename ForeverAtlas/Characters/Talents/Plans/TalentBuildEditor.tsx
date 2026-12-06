// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, FormControlLabel, Checkbox, TextField, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { PlannedTalent, TalentBuild } from './planTypes';
import { sameTalent, talentKey } from './talentPlanComparison';
import { useTalentLabel } from './TalentPlanDiff';
import { talentPlansText } from './talentPlansText';

export const TalentBuildEditor = ({ build, observed, busy, onSave }: {
    build?: TalentBuild;
    observed: PlannedTalent[];
    busy: boolean;
    onSave: (name: string, ranks: PlannedTalent[]) => void;
}) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const label = useTalentLabel();
    const [name, setName] = useState(build?.name ?? '');
    const [ranks, setRanks] = useState<Record<string, string>>({});
    const [removed, setRemoved] = useState<ReadonlySet<string>>(new Set());
    const editable = observed.filter(row => !build?.talents.some(prior => talentKey(prior) === talentKey(row) && !sameTalent(prior, row)));
    const retained = (build?.talents ?? []).filter(row => !editable.some(latest => sameTalent(row, latest)));
    const before = new Map(build?.talents.map(row => [talentKey(row), row.rank]));
    const input = (row: PlannedTalent) => ranks[talentKey(row)] ?? String(build ? before.get(talentKey(row)) ?? 0 : row.rank);
    const valid = (row: PlannedTalent) => /^\d{1,2}$/.test(input(row)) && Number(input(row)) <= row.maxRank;
    const canSave = (Boolean(build) || (Boolean(name.trim()) && observed.length > 0)) && editable.every(valid);
    const save = () => onSave(name.trim(), [
        ...editable.map(row => ({ ...row, rank: Number(input(row)) })).filter(row => row.rank > 0),
        ...retained.filter(row => !removed.has(talentKey(row))),
    ]);

    return <Box component='form' onSubmit={event => { event.preventDefault(); if (canSave && !busy) save(); }} sx={{ display: 'grid', gap: 1 }}>
        {!build && <TextField label={text.name} required size='small' value={name} onChange={event => setName(event.target.value)}
            slotProps={{ htmlInput: { maxLength: 80 } }} />}
        {editable.length === 0 && <Typography variant='body2'>{text.noRows}</Typography>}
        <Box sx={{ display: 'grid', gap: 1, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 225px), 1fr))' }}>
            {editable.map(row => <TextField key={talentKey(row)} size='small' type='number' label={label(row)}
                value={input(row)} error={!valid(row)} helperText={format.fill(text.rankRange, { max: row.maxRank })}
                slotProps={{ htmlInput: { min: 0, max: row.maxRank, step: 1 } }}
                onChange={event => setRanks({ ...ranks, [talentKey(row)]: event.target.value })} />)}
        </Box>
        {retained.map(row => <Box key={talentKey(row)}>
            <Typography variant='body2'>{format.fill(text.retained, { talent: label(row), rank: row.rank })}</Typography>
            <FormControlLabel label={format.fill(text.removeRank, { talent: label(row) })} control={<Checkbox
                checked={removed.has(talentKey(row))} onChange={(_, checked) => {
                    const next = new Set(removed);
                    if (checked) next.add(talentKey(row));
                    else next.delete(talentKey(row));
                    setRemoved(next);
                }} />} />
        </Box>)}
        <Box><Button type='submit' variant='contained' disabled={!canSave || busy}>{text.save}</Button></Box>
    </Box>;
};
