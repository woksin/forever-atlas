// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { FoldedSection } from '../../Design/FoldedSection';
import { QueryState } from '../../Design/QueryState';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatInstant } from '../progressionShared';
import { QuestsText, questsText } from './questsText';
import { ImportedQuestsForCharacter } from './Imported/Imported';
import { QuestJournalForCharacter } from './Journal/Journal';
import { formatRange } from '../../Design/evidence';
import './Quests.css';

const pageSize = 50;
const sourceName = (value: string | null | undefined, text: QuestsText['observations']) => value === 'forever-atlas-addon' ? text.sourceAddon : value ?? text.unknown;

const QuestIds = ({ ids, names }: { ids: number[]; names?: Map<number, string> }) => {
    const { observations: text } = useTranslation(questsText);
    const { locale } = useMessageFormat();
    const [page, setPage] = useState(0);
    const start = Math.min(page * pageSize, Math.max(0, Math.ceil(ids.length / pageSize) - 1) * pageSize);
    if (ids.length === 0) return null;
    return (
        <div>
            <ul className='quests-plain-list'>
                {ids.slice(start, start + pageSize).map(id => <li key={id}>{names?.has(id) ? fillTemplate(text.questName, { name: names.get(id) ?? '', id }) : fillTemplate(text.questNameUnknown, { id })}</li>)}
            </ul>
            {ids.length > pageSize && <div className='quests-row quests-row--nowrap'>
                <Button size='small' disabled={start === 0} onClick={() => setPage(start / pageSize - 1)}>{text.previous}</Button>
                <span className='quests-caption'>{fillTemplate(text.range, { range: formatRange(String(start + 1), String(Math.min(start + pageSize, ids.length)), locale), total: ids.length })}</span>
                <Button size='small' disabled={start + pageSize >= ids.length} onClick={() => setPage(start / pageSize + 1)}>{text.next}</Button>
            </div>}
        </div>
    );
};

/** Shows observations independently of the fixture catalog and of manual completions. */
export const QuestObservations = ({ characterId }: { characterId: Guid }) => {
    const { observations: text } = useTranslation(questsText);
    const { locale, number } = useMessageFormat();
    const [choice, setChoice] = useState<boolean>();
    const [logs] = QuestJournalForCharacter.use({ characterId });
    const [imports] = ImportedQuestsForCharacter.use({ characterId });
    const log = logs.data[0];
    const imported = imports.data[0]?.sources ?? [];
    const active = [...new Set(log?.observedActive ?? [])].filter(id => id > 0);
    const completed = [...new Set(log?.observedCompleted ?? [])].filter(id => id > 0);
    const names = new Map((log?.activeNames ?? []).flatMap(row => row.name ? [[row.questId, row.name] as const] : []));

    const hasLog = logs.isReady && logs.isAuthorized && logs.isSuccess && !!log;
    const hasImports = imports.isReady && imports.isAuthorized && imports.isSuccess && imported.length > 0;
    const knownIds = new Set([
        ...(hasLog ? [...active, ...completed] : []),
        ...(hasImports ? imported.flatMap(source => source.completedQuestIds) : []),
    ]);
    const countKnown = knownIds.size > 0 || (hasLog && !!log?.activeObservedAt && !!log.completedObservedAt);
    const title = countKnown ? `${text.title} (${number(knownIds.size)})` : text.title;

    return (
        <FoldedSection title={title} level='h2' choice={choice} onChoose={setChoice}>
            <QueryState isReady={logs.isReady} isPerforming={logs.isPerforming} hasData={logs.hasData} isAuthorized={logs.isAuthorized} isSuccess={logs.isSuccess}
                isEmpty={!log?.observedAt && active.length === 0 && completed.length === 0} emptyMessage={text.none}>
                <p className='quests-text quests-muted'>{text.partial}</p>
                {log?.observedAt && log.activeObservedAt == null && log.completedObservedAt == null &&
                    <span className='quests-caption quests-muted'>{fillTemplate(text.sectionObserved, { when: formatInstant(log.observedAt, undefined, locale), source: sourceName(log.source, text) })}</span>}
                <details>
                    <summary>{fillTemplate(text.activeLog, { count: active.length || (log?.activeObservedAt ? 0 : text.unknownCount), when: log?.activeObservedAt ? formatInstant(log.activeObservedAt, undefined, locale) : text.unknownTime })}</summary>
                    <span className='quests-caption quests-muted'>{fillTemplate(text.source, { source: sourceName(log?.activeSource ?? log?.source, text) })}</span>
                    <QuestIds key={`${characterId}-active`} ids={active} names={names} />
                </details>
                <details>
                    <summary>{fillTemplate(text.completedLog, { count: completed.length || (log?.completedObservedAt ? 0 : text.unknownCount), when: log?.completedObservedAt ? formatInstant(log.completedObservedAt, undefined, locale) : text.unknownTime })}</summary>
                    <span className='quests-caption quests-muted'>{fillTemplate(text.source, { source: sourceName(log?.completedSource ?? log?.source, text) })}</span>
                    <QuestIds key={`${characterId}-completed`} ids={completed} names={names} />
                </details>
            </QueryState>
            <QueryState isReady={imports.isReady} isPerforming={imports.isPerforming} hasData={imports.hasData} isAuthorized={imports.isAuthorized} isSuccess={imports.isSuccess}
                isEmpty={imported.length === 0} emptyMessage={text.noImports}>
                {imported.length > 0 && <p className='quests-text quests-muted'>{text.importedPartial}</p>}
                {imported.map(source => <details key={`${characterId}-${source.source}`}>
                    <summary>{fillTemplate(text.importedSummary, { source: source.source, count: source.completedQuestIds.length, kind: source.source === 'Questie' ? text.completionFlags : text.turnIns })}</summary>
                    <span className='quests-caption quests-muted' title={fillTemplate(text.pinnedSchema, { revision: source.sourceRevision })}>{fillTemplate(text.imported, { when: formatInstant(source.importedAt, undefined, locale) })}</span>
                    <QuestIds ids={source.completedQuestIds} />
                </details>)}
            </QueryState>
        </FoldedSection>
    );
};
