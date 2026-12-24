// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { AboutNumbers } from '../../../Design/AboutNumbers';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { AltQuestOverlapInWorkspace } from './Overlap';
import { overlapText } from './overlapText';
import '../Quests.css';

const stateKeys = ['inProgress', 'completedInLog', 'notInLog', 'notObserved'] as const;

/** Quests that two or more of the player's own characters carry, grouped by zone, with each character's state and last-read age. */
export const AltQuestOverlapPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(overlapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [result] = AltQuestOverlapInWorkspace.use({ workspaceId });
    const rows = [...result.data];
    const zones = new Map<string, typeof rows>();
    for (const row of rows) {
        const zone = row.zone ?? '';
        zones.set(zone, [...(zones.get(zone) ?? []), row]);
    }
    const now = new Date();

    return (
        <Surface as='section' className='quests-panel' aria-labelledby='alt-quest-overlap'>
            <h2 id='alt-quest-overlap' className='quests-title'>{text.title}</h2>
            <div role='alert'><Message severity='info' text={text.caution} live={false} /></div>
            <AboutNumbers summary={text.aboutLabel}>{text.cautionDetails}</AboutNumbers>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.empty}>
                {[...zones.entries()].map(([zone, quests]) => {
                    const heading = `alt-quest-zone-${zone || 'unknown'}`;
                    return (
                        <section key={zone} aria-labelledby={heading} className='quests-grid'>
                            <h3 id={heading} className='quests-heading'>
                                {fillTemplate(text.zoneCount, { zone: zone || text.unknownZone, count: quests.length })}
                            </h3>
                            {quests.map(quest => {
                                const name = quest.name ?? fillTemplate(text.unknownName, { id: quest.questId });
                                return (
                                    <div key={quest.id} className='quests-grid quests-grid--tight'>
                                        <h4 className='quests-heading'>{name}</h4>
                                        <NativeCardTable aria-label={fillTemplate(text.characters, { name })}>
                                            <thead>
                                                <tr>
                                                    <th scope='col'>{text.character}</th>
                                                    <th scope='col'>{text.level}</th>
                                                    <th scope='col'>{text.state}</th>
                                                    <th scope='col'>{text.read}</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                {[...quest.characters].map(character => {
                                                    const state = stateKeys[Number(character.state)];
                                                    return (
                                                        <tr key={character.character.toString()}>
                                                            <th scope='row'>{String(character.name)}</th>
                                                            <td>{character.level ?? text.unknown}</td>
                                                            <td>
                                                                <Tag severity={state === 'inProgress' ? 'info' : 'secondary'} value={text.states[state] ?? text.unknown} />
                                                            </td>
                                                            <td>{character.readAt ? formatRelative(character.readAt, now, locale) : text.unknown}</td>
                                                        </tr>
                                                    );
                                                })}
                                            </tbody>
                                        </NativeCardTable>
                                    </div>
                                );
                            })}
                        </section>
                    );
                })}
            </QueryState>
        </Surface>
    );
};
