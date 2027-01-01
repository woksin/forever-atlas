// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { FoldedSection } from '../../../Design/FoldedSection';
import { formatRelative } from '../../../Design/format';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { WatchedQuestsInWorkspace, type CharacterWatchedQuests, type QuestWatch } from './Watching';
import { watchedQuestText } from './watchedQuestText';
import '../Quests.css';

type Props = { workspaceId: Guid; characters: readonly CharacterDirectoryEntry[]; isDemo: boolean };

const groupsOf = (evidence: readonly CharacterWatchedQuests[]) => {
    const quests = new Map<number, QuestWatch>();
    const groups = new Map<string, QuestWatch[]>();
    // If installations disagree, display the newest authored label and group for each id.
    const byRevision = [...evidence].sort((left, right) =>
        new Date(right.evidence.configuredAt).getTime() - new Date(left.evidence.configuredAt).getTime() ||
        right.evidence.revision - left.evidence.revision || left.id.toString().localeCompare(right.id.toString()));
    for (const row of byRevision) {
        for (const watch of row.evidence.watches) if (!quests.has(watch.questId)) quests.set(watch.questId, watch);
    }
    for (const watch of [...quests.values()].sort((left, right) => left.questId - right.questId)) {
        const group = watch.group ?? '';
        const existing = groups.get(group);
        if (existing) existing.push(watch);
        else groups.set(group, [watch]);
    }
    return [...groups].sort(([a], [b]) => a.localeCompare(b));
};

type QuestProps = { watch: QuestWatch; characters: Props['characters']; byCharacter: ReadonlyMap<string, CharacterWatchedQuests> };

const Quest = ({ watch, characters, byCharacter }: QuestProps) => {
    const text = useTranslation(watchedQuestText);
    const { fill, locale } = useMessageFormat();
    const label = fill(text.quest, { id: watch.questId, label: watch.label });
    const flag = (value?: boolean | null) => value == null ? text.unknown : value ? text.yes : text.no;
    return <details className='quests-details'>
        <summary className='quests-details__summary'><span className='quests-body'>{label}</span></summary>
        <div className='quests-details__body'>
            <NativeCardTable layout='brief' aria-label={label} observeRows>
                <thead><tr>
                    <th scope='col'>{text.character}</th><th scope='col'>{text.inLog}</th><th scope='col'>{text.ready}</th>
                    <th scope='col'>{text.turnedIn}</th><th scope='col'>{text.read}</th>
                </tr></thead>
                <tbody>{characters.map(character => {
                    const id = character.id.toString();
                    const reading = byCharacter.get(id)?.evidence.rows.find(row => row.questId === watch.questId);
                    return <tr key={id}>
                        <th scope='row'>
                            {character.name}<EntityCardTrigger entity={{ kind: 'character', id }} name={character.name} />
                            {reading?.name && <span className='quests-primary quests-caption'>{fill(text.clientName, { name: reading.name })}</span>}
                        </th>
                        <td>{flag(reading?.inLog)}</td><td>{flag(reading?.ready)}</td>
                        <td>{reading?.turnedIn === false ? text.needs : flag(reading?.turnedIn)}</td>
                        <td>{reading ? formatRelative(reading.at, undefined, locale) : text.noRead}</td>
                    </tr>;
                })}</tbody>
            </NativeCardTable>
        </div>
    </details>;
};

export const WatchedQuestsPanel = ({ workspaceId, characters, isDemo }: Props) => {
    const text = useTranslation(watchedQuestText);
    const { fill, number } = useMessageFormat();
    const [choice, setChoice] = useState<boolean>();
    const [result] = WatchedQuestsInWorkspace.use({ workspaceId });
    const active = new Set(characters.map(character => character.id.toString()));
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId.toString() && active.has(row.id.toString()));
    const groups = groupsOf(rows);
    const byCharacter = new Map(rows.map(row => [row.id.toString(), row]));
    const count = groups.reduce((total, [, watches]) => total + watches.length, 0);
    const title = result.isReady && result.isAuthorized && result.isSuccess && result.hasData ? `${text.title} (${number(count)})` : text.title;
    return <FoldedSection level='h2' title={title} choice={choice} onChoose={setChoice}>
        <div className='quests-grid'>
            {isDemo && <span className='quests-caption'>{text.synthetic}</span>}
            <p className='quests-body quests-muted'>{text.how}</p>
            <span className='quests-caption quests-muted'>{text.context} {text.history}</span>
            <QueryState {...result} hasData={rows.length > 0} isEmpty={groups.length === 0} emptyMessage={text.empty}>
                {groups.map(([group, watches]) => <section key={group}>
                    <h3 className='quests-heading'>{fill(text.group, { group: group || text.none, count: watches.length })}</h3>
                    {watches.map(watch => <Quest key={watch.questId} watch={watch} characters={characters} byCharacter={byCharacter} />)}
                </section>)}
            </QueryState>
        </div>
    </FoldedSection>;
};
