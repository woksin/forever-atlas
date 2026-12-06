// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { readStatus } from '../../recapBlocks';
import { weeklyReviewText } from '../weeklyReviewText';
import { ReflectionForWeek, SaveWeeklyReflection } from './Reflection';

type Fields = { worked: string; didNotWork: string; nextFocus: string };
const blank: Fields = { worked: '', didNotWork: '', nextFocus: '' };
const fields = ['worked', 'didNotWork', 'nextFocus'] as const;

export const ReflectionPanel = ({ workspaceId, weekStart }: { workspaceId: Guid; weekStart: string }) => {
    const text = useTranslation(weeklyReviewText);
    const [query] = ReflectionForWeek.use({ workspaceId, weekStart });
    const [save] = SaveWeeklyReflection.use();
    const runner = useCommandRunner();
    const [draft, setDraft] = useState<Fields>();
    const [pending, setPending] = useState<Fields>();
    const [saved, setSaved] = useState(false);
    const read = query.data?.[0] ?? blank;
    const { worked, didNotWork, nextFocus } = read;
    const values = draft ?? pending ?? read;
    const status = readStatus(query);
    useEffect(() => {
        if (pending?.worked === worked && pending.didNotWork === didNotWork && pending.nextFocus === nextFocus) setPending(undefined);
    }, [pending, worked, didNotWork, nextFocus]);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!draft || runner.busy || status) return;
        const update = { worked: draft.worked.trim(), didNotWork: draft.didNotWork.trim(), nextFocus: draft.nextFocus.trim() };
        save.workspaceId = workspaceId as never;
        save.weekStart = weekStart;
        save.worked = update.worked;
        save.didNotWork = update.didNotWork;
        save.nextFocus = update.nextFocus;
        if (await runner.run(async () => ({ isSuccess: (await save.execute()).isSuccess }), text.saveFailed)) {
            setPending(update);
            setDraft(undefined);
            setSaved(true);
        }
    };

    return <Panel title={text.reflection}>
        <Typography color='text.secondary'>{text.privacy}</Typography>
        {status ? <Typography role='status'>{text[status]}</Typography> :
            <Box component='form' onSubmit={submit} sx={{ display: 'grid', gap: 2 }}>
                {fields.map(field => <TextField key={field} label={text[field]} value={values[field]}
                    multiline minRows={2} disabled={runner.busy} slotProps={{ htmlInput: { maxLength: 300 } }}
                    onChange={event => { setDraft({ ...values, [field]: event.target.value }); setSaved(false); runner.clear(); }} />)}
                <Box><Button type='submit' variant='contained' disabled={!draft || runner.busy}>{runner.busy ? text.saving : text.save}</Button></Box>
                {runner.error && <Alert severity='error'>{runner.error}</Alert>}
                {saved && <Typography role='status'>{text.saved}</Typography>}
            </Box>}
    </Panel>;
};
