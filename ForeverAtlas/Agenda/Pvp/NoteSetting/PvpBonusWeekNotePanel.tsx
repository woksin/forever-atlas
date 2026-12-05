// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Paper, TextField, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { pvpText } from '../../../Progression/Pvp/pvpText';
import { PvpBonusWeekNoteInWorkspace, SetPvpBonusWeekNote } from './NoteSetting';

export const PvpBonusWeekNotePanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = PvpBonusWeekNoteInWorkspace.use({ workspaceId });
    const [command] = SetPvpBonusWeekNote.use();
    const runner = useCommandRunner();
    const { note: text } = useTranslation(pvpText);
    const [draft, setDraft] = useState<{ date: string; note: string }>();
    const saved = result.data[0];
    const save = async (date?: string, note?: string) => {
        const done = await runner.run(() => {
            command.workspaceId = workspaceId as never;
            command.resetDate = date as never;
            command.text = note as never;
            return command.execute();
        }, text.failed);
        if (done) setDraft(undefined);
    };
    const canSave = !!draft && /^\d{4}-\d{2}-\d{2}$/.test(draft.date) && !!draft.note.trim();

    return <Paper variant='outlined' component='section' aria-labelledby='pvp-bonus-note' sx={{ p: 2, display: 'grid', gap: 1 }}>
        <Typography id='pvp-bonus-note' variant='h2' component='h2'>{text.heading}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.explanation}</Typography>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {saved && <Box>
                <Typography variant='caption' color='text.secondary'>{fillTemplate(text.entered, { date: saved.resetDate })}</Typography>
                <Typography variant='body2' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{saved.text}</Typography>
            </Box>}
            {draft ? <Box component='form' onSubmit={event => { event.preventDefault(); if (canSave) void save(draft.date, draft.note); }}
                sx={{ display: 'flex', alignItems: 'flex-start', gap: 1, flexWrap: 'wrap' }}>
                <TextField required type='date' size='small' label={text.date} value={draft.date} onChange={event => setDraft({ ...draft, date: event.target.value })}
                    slotProps={{ inputLabel: { shrink: true } }} />
                <TextField required multiline minRows={2} size='small' label={text.text} value={draft.note} onChange={event => setDraft({ ...draft, note: event.target.value })}
                    slotProps={{ htmlInput: { maxLength: 300 } }} sx={{ flex: '1 1 220px' }} />
                <Button type='submit' variant='contained' disabled={runner.busy || !canSave}>{text.save}</Button>
                <Button disabled={runner.busy} onClick={() => { runner.clear(); setDraft(undefined); }}>{text.cancel}</Button>
            </Box> : <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button disabled={runner.busy} onClick={() => { runner.clear(); setDraft({ date: saved?.resetDate ?? '', note: saved?.text ?? '' }); }}>
                    {saved ? text.edit : text.add}
                </Button>
                {saved && <Button disabled={runner.busy} onClick={() => void save()}>{text.remove}</Button>}
            </Box>}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </QueryState>
    </Paper>;
};
