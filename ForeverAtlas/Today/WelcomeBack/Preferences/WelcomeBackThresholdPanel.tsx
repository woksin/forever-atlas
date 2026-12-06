// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { EvidenceAgeLimitsInWorkspace } from '../../../Settings/Evidence/Preferences/Preferences';
import { welcomeBackText } from '../welcomeBackText';
import { SetWelcomeBackThreshold } from './Preferences';

export const defaultWelcomeBackDays = 14;
export const welcomeBackSettingPath = '/settings#welcome-back';

export const WelcomeBackThresholdPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const { setting: text } = useTranslation(welcomeBackText);
    const [query] = EvidenceAgeLimitsInWorkspace.use({ workspaceId });
    const [command] = SetWelcomeBackThreshold.use();
    const runner = useCommandRunner();
    const saved = query.data[0]?.limits.welcomeBackDays ?? defaultWelcomeBackDays;
    const [draft, setDraft] = useState(String(saved));
    useEffect(() => setDraft(String(saved)), [saved]);
    const days = Number(draft);
    const valid = /^\d+$/.test(draft) && days >= 1 && days <= 365;

    const save = async (value: number) => {
        const done = await runner.run(() => {
            command.workspaceId = workspaceId;
            command.days = value;
            return command.execute();
        }, text.failure);
        if (done) setDraft(String(value));
    };

    return <QueryState {...query} isEmpty={false}>
        <Stack component='form' spacing={1} sx={{ maxWidth: 520 }} onSubmit={event => {
            event.preventDefault();
            if (valid && !runner.busy) void save(days);
        }}>
            <Typography color='text.secondary'>{text.description}</Typography>
            <TextField label={text.days} value={draft} onChange={event => setDraft(event.target.value)}
                helperText={text.range} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
            <Stack direction='row' spacing={1}>
                <Button type='submit' variant='outlined' disabled={runner.busy || !valid || days === saved}>{text.save}</Button>
                <Button disabled={runner.busy} onClick={() => void save(defaultWelcomeBackDays)}>{text.reset}</Button>
            </Stack>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    </QueryState>;
};
