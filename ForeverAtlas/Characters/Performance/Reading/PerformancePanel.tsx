// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { MenuItem, Paper, TableContainer, TextField, Typography } from '@mui/material';
import { useId, useState } from 'react';
import { useNow } from '../../../Agenda/useNow';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { PerformanceTrend } from './PerformanceTrend';
import { PerformanceHistoryForCharacter } from './Reading';
import { performanceText } from './performanceText';

export const PerformancePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(performanceText);
    const format = useMessageFormat();
    const titleId = useId();
    const now = useNow();
    const [selected, setSelected] = useState<number>();
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const [result] = PerformanceHistoryForCharacter.use({ workspaceId, characterId, timeZoneId });
    const history = result.data.find(row => row.id.toString() === characterId.toString() && row.workspaceId.toString() === workspaceId.toString());
    const encounters = new Map<number, string>();
    for (const { encounter } of history?.points ?? []) {
        if (!encounters.has(encounter.encounterId)) encounters.set(encounter.encounterId, encounter.encounterName);
    }
    const encounterId = selected !== undefined && encounters.has(selected) ? selected : encounters.keys().next().value;
    const points = history?.points.filter(point => point.encounter.encounterId === encounterId).reverse() ?? [];
    return <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1, minWidth: 0 }}>
        <Typography id={titleId} component='h2' variant='h2'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        <QueryState {...result} isEmpty={!history || points.length === 0} emptyMessage={text.notObserved}>
            {history && <>
                <Typography variant='body2' color='text.secondary'>{format.fill(text.fileAge, {
                    when: format.instant(history.fileModifiedAt), age: formatRelative(history.fileModifiedAt, now, format.locale),
                })}</Typography>
                <TextField select size='small' label={text.encounter} value={encounterId ?? ''}
                    onChange={event => setSelected(Number(event.target.value))} sx={{ justifySelf: 'start', minWidth: 200 }}>
                    {[...encounters].map(([id, name]) => <MenuItem key={id} value={id}>{`${name} (#${id})`}</MenuItem>)}
                </TextField>
                <Typography variant='body2' color='text.secondary'>{text.contextNote}</Typography>
                <TableContainer><PerformanceTrend points={points} /></TableContainer>
            </>}
        </QueryState>
    </Paper>;
};
