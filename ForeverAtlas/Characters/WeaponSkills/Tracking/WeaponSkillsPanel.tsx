// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Paper, Stack, TextField, Typography } from '@mui/material';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { SetTrackedWeaponType, WeaponSkillsForCharacter } from './Tracking';
import { weaponSkillsText } from './weaponSkillsText';

type Character = { workspaceId: Guid; characterId: Guid };

const TrackingForm = ({ workspaceId, characterId, tracked }: Character & { tracked: string }) => {
    const text = useTranslation(weaponSkillsText);
    const [draft, setDraft] = useState<string>();
    const [command, setValues] = SetTrackedWeaponType.use();
    const { run, busy, errors } = useCommandRunner(text.failed);
    const name = draft ?? tracked;
    const save = async () => {
        if (await run(async () => {
            setValues({ workspaceId, characterId, weaponType: name.trim() });
            return { isSuccess: (await command.execute()).isSuccess };
        })) setDraft(undefined);
    };

    return <Stack component='form' spacing={1} onSubmit={event => { event.preventDefault(); void save(); }}>
        <TextField size='small' label={text.track} helperText={text.trackHelp} value={name} disabled={busy}
            slotProps={{ htmlInput: { maxLength: 96 } }} onChange={event => setDraft(event.target.value)} />
        <Button type='submit' variant='outlined' disabled={busy || name.trim() === tracked} sx={{ alignSelf: 'start' }}>{text.save}</Button>
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Stack>;
};

export const WeaponSkillsPanel = ({ workspaceId, characterId, isDemo, canEdit }: Character & { isDemo: boolean; canEdit: boolean }) => {
    const text = useTranslation(weaponSkillsText);
    const format = useMessageFormat();
    const [result] = WeaponSkillsForCharacter.use({ workspaceId, characterId });
    const row = result.data[0];
    const skills = row?.skills;
    const name = row?.trackedWeaponType;
    const visit = row?.untrainedAt;

    return <Paper component='section' variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1}>
            <Typography component='h2' variant='h6'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.method}</Typography>
            {isDemo && skills && <Typography variant='caption'>{text.synthetic}</Typography>}
            <QueryState {...result} isEmpty={!row}>
                {skills ? <>
                    <Typography variant='caption' color='text.secondary'>{format.fill(text.age, { age: formatRelative(skills.observedAt, undefined, format.locale) })}</Typography>
                    <Stack component='ul' spacing={0.25} sx={{ my: 0, pl: 3 }}>
                        {skills.lines.map(line => <Typography key={JSON.stringify([line.header, line.name])} component='li' variant='body2'>
                            {format.fill(text.line, {
                                name: line.name, header: line.header,
                                rank: line.maxRank == null ? format.number(line.rank) : `${format.number(line.rank)} / ${format.number(line.maxRank)}`,
                            })}
                        </Typography>)}
                    </Stack>
                </> : <Typography variant='body2'>{text.noSkills}</Typography>}
                {name && (visit ? <Alert severity='info'>{format.fill(text.untrained, {
                    name, trainer: visit.trainer, age: formatRelative(visit.at, undefined, format.locale),
                })}</Alert> : <Typography variant='body2'>{format.fill(text.unknown, { name })}</Typography>)}
                {canEdit && <TrackingForm workspaceId={workspaceId} characterId={characterId} tracked={name ?? ''} />}
            </QueryState>
        </Stack>
    </Paper>;
};
