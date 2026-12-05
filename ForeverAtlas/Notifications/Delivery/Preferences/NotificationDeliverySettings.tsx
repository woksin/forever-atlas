// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, Checkbox, FormControl, FormControlLabel, FormGroup, FormLabel, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { stackedFormSx } from '../../../Design/responsive';
import { notificationsText } from '../../notificationsText';
import { DeliveryPolicy, groupingThreshold } from './DeliveryPolicy';
import { SetNotificationDeliveryPreferences } from './Preferences';

const asTime = (minute: number) => `${Math.floor(minute / 60).toString().padStart(2, '0')}:${(minute % 60).toString().padStart(2, '0')}`;
const asMinute = (time: string) => {
    const [hours, minutes] = time.split(':').map(Number);
    return hours * 60 + minutes;
};
const toDraft = (policy: DeliveryPolicy) => ({ ...policy, start: asTime(policy.startMinute), end: asTime(policy.endMinute) });

export const NotificationDeliverySettings = ({ workspaceId, policy, readOnly = false }: { workspaceId: Guid; policy: DeliveryPolicy; readOnly?: boolean }) => {
    const { delivery: text } = useTranslation(notificationsText);
    const [command] = SetNotificationDeliveryPreferences.use();
    const [edits, setEdits] = useState<Partial<ReturnType<typeof toDraft>>>({});
    const draft = { ...toDraft(policy), ...edits };
    const [feedback, setFeedback] = useState<'idle' | 'saving' | 'saved' | 'failed'>('idle');

    const change = (patch: Partial<typeof draft>) => {
        setEdits(previous => ({ ...previous, ...patch }));
        setFeedback('idle');
    };
    const validTimes = draft.start !== '' && draft.end !== '' && (!draft.quietEnabled || draft.start !== draft.end);
    const validDays = !draft.quietEnabled || draft.daysMask !== 0;
    const saving = feedback === 'saving';
    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (readOnly || !validTimes || !validDays || saving) return;
        setFeedback('saving');
        command.workspaceId = workspaceId;
        command.quietEnabled = draft.quietEnabled;
        command.startMinute = asMinute(draft.start);
        command.endMinute = asMinute(draft.end);
        command.daysMask = draft.daysMask;
        command.groupingEnabled = draft.groupingEnabled;
        try {
            setFeedback((await command.execute()).isSuccess ? 'saved' : 'failed');
        } catch {
            setFeedback('failed');
        }
    };

    return (
        <Stack component='form' gap={1.5} onSubmit={save}>
            <Typography component='h3' variant='h6'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.description}</Typography>
            <FormControlLabel label={text.quietEnabled} control={<Checkbox checked={draft.quietEnabled} disabled={readOnly || saving}
                onChange={(_, quietEnabled) => change({ quietEnabled })} />} />
            <Stack direction={{ xs: 'column', sm: 'row' }} gap={1.5} sx={stackedFormSx}>
                <TextField type='time' size='small' label={text.start} value={draft.start} required disabled={readOnly || saving}
                    error={!validTimes} slotProps={{ inputLabel: { shrink: true } }} onChange={event => change({ start: event.target.value })} />
                <TextField type='time' size='small' label={text.end} value={draft.end} required disabled={readOnly || saving}
                    error={!validTimes} slotProps={{ inputLabel: { shrink: true } }} onChange={event => change({ end: event.target.value })} />
            </Stack>
            {!validTimes && <Alert severity='warning'>{text.validTimes}</Alert>}
            <FormControl component='fieldset' error={!validDays} disabled={readOnly || saving}>
                <FormLabel component='legend'>{text.days}</FormLabel>
                <FormGroup row>
                    {Object.values(text.weekdays).map((label, day) => (
                        <FormControlLabel key={day} label={label} control={<Checkbox disabled={readOnly || saving} checked={!!(draft.daysMask & (1 << day))}
                            onChange={() => change({ daysMask: draft.daysMask ^ (1 << day) })} />} />
                    ))}
                </FormGroup>
            </FormControl>
            {!validDays && <Alert severity='warning'>{text.validDays}</Alert>}
            <FormControlLabel label={fillTemplate(text.groupingEnabled, { threshold: groupingThreshold })}
                control={<Checkbox checked={draft.groupingEnabled} disabled={readOnly || saving} onChange={(_, groupingEnabled) => change({ groupingEnabled })} />} />
            {!readOnly && <Box><Button type='submit' variant='outlined' disabled={saving || !validTimes || !validDays}>{saving ? text.saving : text.save}</Button></Box>}
            {feedback === 'saved' && <Typography role='status' color='text.secondary'>{text.saved}</Typography>}
            {feedback === 'failed' && <Alert severity='error'>{text.failed}</Alert>}
        </Stack>
    );
};
