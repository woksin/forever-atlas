// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Button, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { Panel, formatInstant } from '../progressionShared';
import { QuestsText, questsText } from './questsText';
import { ImportedQuestsForCharacter } from './Imported/Imported';
import { QuestJournalForCharacter } from './Journal/Journal';
import { formatRange } from '../../Design/evidence';

const pageSize = 50;
const sourceName = (value: string | null | undefined, text: QuestsText['observations']) => value === 'forever-atlas-addon' ? text.sourceAddon : value ?? text.unknown;

const QuestIds = ({ ids, names }: { ids: number[]; names?: Map<number, string> }) => {
    const { observations: text } = useTranslation(questsText);
    const { locale } = useMessageFormat();
    const [page, setPage] = useState(0);
    const start = Math.min(page * pageSize, Math.max(0, Math.ceil(ids.length / pageSize) - 1) * pageSize);
    if (ids.length === 0) return null;
    return (
        <Box>
            <Box component='ul' sx={{ my: 1, pl: 3 }}>
                {ids.slice(start, start + pageSize).map(id => <li key={id}>{names?.has(id) ? fillTemplate(text.questName, { name: names.get(id) ?? '', id }) : fillTemplate(text.questNameUnknown, { id })}</li>)}
            </Box>
            {ids.length > pageSize && <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                <Button size='small' disabled={start === 0} onClick={() => setPage(start / pageSize - 1)}>{text.previous}</Button>
                <Typography variant='caption'>{fillTemplate(text.range, { range: formatRange(String(start + 1), String(Math.min(start + pageSize, ids.length)), locale), total: ids.length })}</Typography>
                <Button size='small' disabled={start + pageSize >= ids.length} onClick={() => setPage(start / pageSize + 1)}>{text.next}</Button>
            </Box>}
        </Box>
    );
};

/** Shows observations independently of the fixture catalog and of manual completions. */
export const QuestObservations = ({ characterId }: { characterId: Guid }) => {
    const { observations: text } = useTranslation(questsText);
    const { locale } = useMessageFormat();
    const [logs] = QuestJournalForCharacter.use({ characterId });
    const [imports] = ImportedQuestsForCharacter.use({ characterId });
    const log = logs.data[0];
    const imported = imports.data[0]?.sources ?? [];
    const active = [...new Set(log?.observedActive ?? [])].filter(id => id > 0);
    const completed = [...new Set(log?.observedCompleted ?? [])].filter(id => id > 0);
    const names = new Map((log?.activeNames ?? []).flatMap(row => row.name ? [[row.questId, row.name] as const] : []));

    return (
        <Panel title={text.title}>
            <QueryState isPerforming={logs.isPerforming} hasData={logs.hasData} isAuthorized={logs.isAuthorized} isSuccess={logs.isSuccess}
                isEmpty={!log?.observedAt && active.length === 0 && completed.length === 0} emptyMessage={text.none}>
                <Typography color='text.secondary'>{text.partial}</Typography>
                {log?.observedAt && log.activeObservedAt == null && log.completedObservedAt == null &&
                    <Typography variant='caption' color='text.secondary'>{fillTemplate(text.sectionObserved, { when: formatInstant(log.observedAt, undefined, locale), source: sourceName(log.source, text) })}</Typography>}
                <Box component='details'>
                    <Box component='summary'>{fillTemplate(text.activeLog, { count: active.length || (log?.activeObservedAt ? 0 : text.unknownCount), when: log?.activeObservedAt ? formatInstant(log.activeObservedAt, undefined, locale) : text.unknownTime })}</Box>
                    <Typography variant='caption' color='text.secondary'>{fillTemplate(text.source, { source: sourceName(log?.activeSource ?? log?.source, text) })}</Typography>
                    <QuestIds key={`${characterId}-active`} ids={active} names={names} />
                </Box>
                <Box component='details'>
                    <Box component='summary'>{fillTemplate(text.completedLog, { count: completed.length || (log?.completedObservedAt ? 0 : text.unknownCount), when: log?.completedObservedAt ? formatInstant(log.completedObservedAt, undefined, locale) : text.unknownTime })}</Box>
                    <Typography variant='caption' color='text.secondary'>{fillTemplate(text.source, { source: sourceName(log?.completedSource ?? log?.source, text) })}</Typography>
                    <QuestIds key={`${characterId}-completed`} ids={completed} names={names} />
                </Box>
            </QueryState>
            <QueryState isPerforming={imports.isPerforming} hasData={imports.hasData} isAuthorized={imports.isAuthorized} isSuccess={imports.isSuccess}
                isEmpty={imported.length === 0} emptyMessage={text.noImports}>
                {imported.length > 0 && <Typography color='text.secondary'>{text.importedPartial}</Typography>}
                {imported.map(source => <Box component='details' key={`${characterId}-${source.source}`}>
                    <Box component='summary'>{fillTemplate(text.importedSummary, { source: source.source, count: source.completedQuestIds.length, kind: source.source === 'Questie' ? text.completionFlags : text.turnIns })}</Box>
                    <Typography variant='caption' color='text.secondary' title={fillTemplate(text.pinnedSchema, { revision: source.sourceRevision })}>{fillTemplate(text.imported, { when: formatInstant(source.importedAt, undefined, locale) })}</Typography>
                    <QuestIds ids={source.completedQuestIds} />
                </Box>)}
            </QueryState>
        </Panel>
    );
};
