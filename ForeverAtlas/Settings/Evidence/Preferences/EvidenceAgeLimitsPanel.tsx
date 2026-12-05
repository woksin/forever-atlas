// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { clampAgeHours, defaultAgeHours, evidenceSources, type EvidenceAgeHours } from '../../../Design/evidence';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspaceSettingsText } from '../../workspaceSettingsText';
import { EvidenceAgeLimitsInWorkspace, SetEvidenceAgeLimits } from './Preferences';

const toDraft = (hours: EvidenceAgeHours) => Object.fromEntries(evidenceSources.map(source => [source, String(hours[source])]));

export const EvidenceAgeLimitsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const { age: text } = useTranslation(workspaceSettingsText);
    const format = useMessageFormat();
    const [query] = EvidenceAgeLimitsInWorkspace.use({ workspaceId });
    const [command] = SetEvidenceAgeLimits.use();
    const runner = useCommandRunner();
    const initial = query.data[0]?.limits ?? defaultAgeHours;
    const [draft, setDraft] = useState(() => toDraft(initial));
    useEffect(() => setDraft(toDraft(initial)), [initial]);
    const valid = evidenceSources.every(source => /^-?\d+$/.test(draft[source]));

    const save = async (hours: EvidenceAgeHours) => {
        const done = await runner.run(() => {
            command.workspaceId = workspaceId;
            for (const source of evidenceSources) command[source] = hours[source];
            return command.execute();
        }, text.saveFailed);
        if (done) setDraft(toDraft(hours));
    };

    return <QueryState {...query} isEmpty={false}>
        <Stack component='form' spacing={1} sx={{ maxWidth: 520 }} onSubmit={event => {
            event.preventDefault();
            if (!valid || runner.busy) return;
            const hours = Object.fromEntries(evidenceSources.map(source => [source, clampAgeHours(source, Number(draft[source]))])) as EvidenceAgeHours;
            void save(hours);
        }}>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {evidenceSources.map(source => <TextField key={source} label={text[source]} value={draft[source]}
                onChange={event => setDraft(current => ({ ...current, [source]: event.target.value }))}
                helperText={format.fill(text.range, { hours: defaultAgeHours[source], max: 2 * defaultAgeHours[source] })}
                slotProps={{ htmlInput: { inputMode: 'numeric' } }} />)}
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                <Button type='submit' variant='outlined' disabled={runner.busy || !valid}>{text.save}</Button>
                <Button disabled={runner.busy} onClick={() => void save(defaultAgeHours)}>{text.reset}</Button>
            </Stack>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    </QueryState>;
};
