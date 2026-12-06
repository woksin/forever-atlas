// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Checkbox, FormControlLabel, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ProfessionSpecialization, RecordProfessionSpecialization, SpecializationForProfession } from './Recording';
import { specializationsText } from '../specializationsText';

interface Scope {
    workspaceId: Guid;
    characterId: Guid;
    professionKey: string;
}

const NoteEditor = ({ scope, entry }: { scope: Scope; entry?: ProfessionSpecialization }) => {
    const { entry: text } = useTranslation(specializationsText);
    const format = useMessageFormat();
    const [name, setName] = useState<string>();
    const [useTrainer, setUseTrainer] = useState<boolean>();
    const [command] = RecordProfessionSpecialization.use();
    const { busy, errors, run, succeeded } = useCommandRunner(text.failed);
    const trainer = entry?.trainerEvidence;
    const draftName = name ?? entry?.name ?? '';
    const draftTrainer = useTrainer ?? !!trainer;

    const save = async (clear: boolean) => {
        if (await run(() => {
            command.workspaceId = scope.workspaceId;
            command.characterId = scope.characterId;
            command.professionKey = scope.professionKey;
            command.name = clear ? '' : draftName.trim();
            command.useTrainerEvidence = !clear && draftTrainer;
            return command.execute();
        })) {
            setName(undefined);
            setUseTrainer(undefined);
        }
    };

    return (
        <Stack component='form' spacing={1} onSubmit={event => { event.preventDefault(); if (!busy && draftName.trim()) void save(false); }}>
            <Typography variant='h3'>{text.heading}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.unverified}</Typography>
            <Typography variant='body2'>
                {entry ? `${entry.name} · ${trainer ? format.fill(text.observed, { trainer: trainer.trainer, date: format.dateTime(trainer.observedAt) }) : text.manual}` : text.unknown}
            </Typography>
            <TextField size='small' label={text.name} value={draftName} onChange={event => setName(event.target.value)} disabled={busy} slotProps={{ htmlInput: { maxLength: 128 } }} />
            <FormControlLabel label={text.trainer} control={<Checkbox checked={draftTrainer} onChange={(_, checked) => setUseTrainer(checked)} disabled={busy} />} />
            <Stack direction='row' spacing={1}>
                <Button type='submit' variant='outlined' disabled={busy || !draftName.trim()}>{text.save}</Button>
                {entry && <Button type='button' onClick={() => { void save(true); }} disabled={busy}>{text.clear}</Button>}
            </Stack>
            {succeeded && <Typography role='status' variant='body2'>{text.saved}</Typography>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Stack>
    );
};

export const SpecializationNote = (scope: Scope) => {
    const [result] = SpecializationForProfession.use(scope);
    const row = result.hasData ? result.data?.[0] : undefined;
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {row && <NoteEditor scope={scope} entry={row.entry ?? undefined} />}
        </QueryState>
    );
};
