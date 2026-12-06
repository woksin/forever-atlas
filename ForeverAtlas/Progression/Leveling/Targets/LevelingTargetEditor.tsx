// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { dateInZone } from '../../../Agenda/Week/weekItems';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ClearLevelingTarget } from '../TargetClearing/TargetClearing';
import { SetLevelingTarget } from '../TargetSetting/TargetSetting';
import { LevelingTargetSummary, type TargetClock } from './LevelingTargetSummary';
import type { LevelingTargetOutlook } from './Targets';
import { levelingTargetText } from './levelingTargetText';

interface Props {
    workspaceId: Guid;
    characterId: Guid;
    maximumLevel: number;
    target?: LevelingTargetOutlook;
    clock: TargetClock;
}

export const LevelingTargetEditor = ({ workspaceId, characterId, maximumLevel, target, clock }: Props) => {
    const text = useTranslation(levelingTargetText);
    const { fill } = useMessageFormat();
    const [set, setValues] = SetLevelingTarget.use();
    const [clear, clearValues] = ClearLevelingTarget.use();
    const { run, busy, errors } = useCommandRunner(text.failed);
    const [draft, setDraft] = useState<{ level: string; date: string }>();
    const today = dateInZone(clock.now, clock.zone);
    const inFiveYears = new Date(`${today}T00:00:00Z`);
    inFiveYears.setUTCFullYear(inFiveYears.getUTCFullYear() + 5);
    const last = inFiveYears.toISOString().slice(0, 10);
    const level = Number(draft?.level);
    const valid = draft && Number.isInteger(level) && level >= 1 && level <= maximumLevel && draft.date >= today && draft.date <= last;

    const save = async () => {
        if (!draft || !valid) return;
        const accepted = await run(async () => {
            setValues({ workspaceId, characterId, level, date: draft.date });
            return { isSuccess: (await set.execute()).isSuccess };
        });
        if (accepted) setDraft(undefined);
    };

    const remove = async () => {
        const accepted = await run(async () => {
            clearValues({ workspaceId, characterId });
            return { isSuccess: (await clear.execute()).isSuccess };
        });
        if (accepted) setDraft(undefined);
    };

    return <Stack spacing={1} alignItems='flex-start'>
        {target && <LevelingTargetSummary target={target} clock={clock} />}
        {draft ? <>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                <TextField size='small' label={text.level} type='number' value={draft.level} disabled={busy}
                    slotProps={{ htmlInput: { min: 1, max: maximumLevel } }} onChange={e => setDraft({ ...draft, level: e.target.value })} />
                <TextField size='small' label={text.date} type='date' value={draft.date} disabled={busy}
                    slotProps={{ inputLabel: { shrink: true }, htmlInput: { min: today, max: last } }} onChange={e => setDraft({ ...draft, date: e.target.value })} />
            </Stack>
            {!valid && <Typography variant='caption'>{fill(text.invalid, { max: maximumLevel })}</Typography>}
            <Stack direction='row' gap={1} flexWrap='wrap'>
                <Button size='small' variant='contained' disabled={busy || !valid} onClick={() => void save()}>{text.save}</Button>
                {target && <Button size='small' disabled={busy} onClick={() => void remove()}>{text.clear}</Button>}
                <Button size='small' disabled={busy} onClick={() => setDraft(undefined)}>{text.cancel}</Button>
            </Stack>
        </> : <Button size='small' onClick={() => setDraft({ level: String(target?.target.level ?? maximumLevel), date: target?.target.date ?? today })}>
            {target ? text.edit : text.add}
        </Button>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Stack>;
};
