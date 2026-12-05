// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Button, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { Panel, formatInstant } from '../progressionShared';
import { ImportedQuestsForCharacter } from './Imported/Imported';
import { QuestJournalForCharacter } from './Journal/Journal';

const pageSize = 50;
const sourceName = (value?: string | null) => value === 'forever-atlas-addon' ? 'Forever Atlas addon' : value ?? 'Unknown';

const QuestIds = ({ ids, names }: { ids: number[]; names?: Map<number, string> }) => {
    const [page, setPage] = useState(0);
    const start = Math.min(page * pageSize, Math.max(0, Math.ceil(ids.length / pageSize) - 1) * pageSize);
    if (ids.length === 0) return null;
    return (
        <Box>
            <Box component='ul' sx={{ my: 1, pl: 3 }}>
                {ids.slice(start, start + pageSize).map(id => <li key={id}>{names?.has(id) ? `${names.get(id)} (#${id})` : `Quest #${id} — name unknown`}</li>)}
            </Box>
            {ids.length > pageSize && <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                <Button size='small' disabled={start === 0} onClick={() => setPage(start / pageSize - 1)}>Previous quests</Button>
                <Typography variant='caption'>{start + 1}–{Math.min(start + pageSize, ids.length)} of {ids.length}</Typography>
                <Button size='small' disabled={start + pageSize >= ids.length} onClick={() => setPage(start / pageSize + 1)}>Next quests</Button>
            </Box>}
        </Box>
    );
};

/** Shows observations independently of the fixture catalog and of manual completions. */
export const QuestObservations = ({ characterId }: { characterId: Guid }) => {
    const [logs] = QuestJournalForCharacter.use({ characterId });
    const [imports] = ImportedQuestsForCharacter.use({ characterId });
    const log = logs.data[0];
    const imported = imports.data[0]?.sources ?? [];
    const active = [...new Set(log?.observedActive ?? [])].filter(id => id > 0);
    const completed = [...new Set(log?.observedCompleted ?? [])].filter(id => id > 0);
    const names = new Map((log?.activeNames ?? []).flatMap(row => row.name ? [[row.questId, row.name] as const] : []));

    return (
        <Panel title='Quest progress'>
            <QueryState isPerforming={logs.isPerforming} hasData={logs.hasData} isAuthorized={logs.isAuthorized} isSuccess={logs.isSuccess}
                isEmpty={!log?.observedAt && active.length === 0 && completed.length === 0} emptyMessage='No quest log or completion history has been observed from the client.'>
                <Typography color='text.secondary'>The client exposes only part of quest progress. Missing quests are not assumed incomplete.</Typography>
                {log?.observedAt && log.activeObservedAt == null && log.completedObservedAt == null &&
                    <Typography variant='caption' color='text.secondary'>Section observed {formatInstant(log.observedAt)} ({sourceName(log.source)}); individual observation times were not recorded.</Typography>}
                <Box component='details'>
                    <Box component='summary'>Active log: {active.length || (log?.activeObservedAt ? 0 : 'unknown')} · Observed {log?.activeObservedAt ? formatInstant(log.activeObservedAt) : 'at an unknown time'}</Box>
                    <Typography variant='caption' color='text.secondary'>Source: {sourceName(log?.activeSource ?? log?.source)}</Typography>
                    <QuestIds key={`${characterId}-active`} ids={active} names={names} />
                </Box>
                <Box component='details'>
                    <Box component='summary'>Completed quests: {completed.length || (log?.completedObservedAt ? 0 : 'unknown')} · Observed {log?.completedObservedAt ? formatInstant(log.completedObservedAt) : 'at an unknown time'}</Box>
                    <Typography variant='caption' color='text.secondary'>Source: {sourceName(log?.completedSource ?? log?.source)}</Typography>
                    <QuestIds key={`${characterId}-completed`} ids={completed} names={names} />
                </Box>
            </QueryState>
            <QueryState isPerforming={imports.isPerforming} hasData={imports.hasData} isAuthorized={imports.isAuthorized} isSuccess={imports.isSuccess}
                isEmpty={imported.length === 0} emptyMessage='No quest progress from third-party addons has been imported.'>
                {imported.length > 0 && <Typography color='text.secondary'>Imported completions are partial evidence. They do not replace the client log or determine attunement eligibility.</Typography>}
                {imported.map(source => <Box component='details' key={`${characterId}-${source.source}`}>
                    <Box component='summary'>{source.source}: {source.completedQuestIds.length} {source.source === 'Questie' ? 'completion flags' : 'recorded turn-ins'} · Observation time unknown</Box>
                    <Typography variant='caption' color='text.secondary' title={`Pinned schema: ${source.sourceRevision}`}>Imported {formatInstant(source.importedAt)}</Typography>
                    <QuestIds ids={source.completedQuestIds} />
                </Box>)}
            </QueryState>
        </Panel>
    );
};
