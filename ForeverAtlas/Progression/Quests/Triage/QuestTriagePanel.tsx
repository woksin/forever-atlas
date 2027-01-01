// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { NumberInput, Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { FoldedSection } from '../../../Design/FoldedSection';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { ExportAudience } from '../../../Exporting/ExportNotice';
import { fillTemplate } from '../../../Localization/fillTemplate';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { QuestTriageForCharacter } from './Triage';
import type { CharacterQuestTriage } from './Triage';
import { readyToTurnInFirst } from './readyToTurnInFirst';
import { triageText } from './triageText';
import '../Quests.css';

const dayInMilliseconds = 86_400_000;
type Text = ReturnType<typeof triageText.forLocale>;
type Entry = CharacterQuestTriage['entries'][number];

const progress = (entry: Entry, observedAt: Date | null | undefined, thresholdMs: number, { date, text }: {
    date: Intl.DateTimeFormat; text: Text;
}) => {
    if (!entry.objectivesSince || !observedAt) return { label: text.unobserved, flagged: false };
    const span = new Date(observedAt).getTime() - new Date(entry.objectivesSince).getTime();
    const flagged = span >= thresholdMs;
    const template = flagged ? text.flaggedSince : span > 0 ? text.sameSince : text.singleRead;
    return { label: fillTemplate(template, { when: date.format(new Date(entry.objectivesSince)) }), flagged };
};

const readiness = (entry: Entry, date: Intl.DateTimeFormat, text: Text) =>
    entry.ready == null || !entry.readyObservedAt ? text.unobserved
        : fillTemplate(entry.ready ? text.ready : text.notReady, { when: date.format(new Date(entry.readyObservedAt)) });

const readTime = (template: string, value: Date | null | undefined, date: Intl.DateTimeFormat, text: Text) =>
    fillTemplate(template, { when: value ? date.format(new Date(value)) : text.unobserved });

const TriageZone = ({ rows, level, copyHeader, text }: {
    rows: { id: number; title: string; ready: string; isReady: boolean; progress: ReturnType<typeof progress> }[];
    level: string;
    copyHeader: string[];
    text: Text;
}) => {
    const heading = useId();
    const copyText = [...copyHeader, '', text.zoneHeading, text.turnInHint, ...rows.map(row => fillTemplate(text.copyEntry, {
        quest: row.title, level: text.level, levels: level, readiness: text.readiness, ready: row.ready,
        progressLabel: text.progress, progress: row.progress.label,
    }))].join('\n');
    return (
        <section aria-labelledby={heading} className='quests-grid'>
            <h3 id={heading} className='quests-heading'>{text.zoneHeading}</h3>
            <NativeCardTable aria-labelledby={heading} layout='brief' className='quests-brief-table' observeRows>
                <thead>
                    <tr>
                        <th scope='col'>{text.quest}</th>
                        <th scope='col'>{text.level}</th>
                        <th scope='col'>{text.readiness}</th>
                        <th scope='col'>{text.progress}</th>
                    </tr>
                </thead>
                <tbody>
                    {rows.map(row => {
                        const objective = row.progress.flagged ? <Tag severity='warn' value={row.progress.label} /> : row.progress.label;
                        return <tr key={row.id}>
                            <th scope='row' className='quests-wrap'>{row.title}</th>
                            <td className='quests-brief-desktop'>{level}</td>
                            <td>{row.isReady ? <Tag severity='success' value={row.ready} /> : row.ready}</td>
                            <td className='quests-brief-details'>
                                <span className='quests-brief-desktop'>{objective}</span>
                                <details className='quests-brief-mobile'>
                                    <summary>{text.details}</summary>
                                    <dl>
                                        <dt>{text.level}</dt><dd>{level}</dd>
                                        <dt>{text.progress}</dt><dd>{objective}</dd>
                                    </dl>
                                </details>
                            </td>
                        </tr>;
                    })}
                </tbody>
            </NativeCardTable>
            <PrintActions audience={ExportAudience.Private} print={false} text={copyText} />
        </section>
    );
};

type SelectedCharacter = Pick<CharacterDirectoryEntry, 'id' | 'name' | 'level' | 'isDemo' | 'retiredAt'>;

const TriageReadings = ({ view, character }: { view: CharacterQuestTriage; character: SelectedCharacter }) => {
    const text = useTranslation(triageText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [days, setDays] = useState<number | null>(7);
    const [choice, setChoice] = useState<boolean>();
    const threshold = useId();
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    const level = fillTemplate(text.levelPair, {
        quest: text.unobserved,
        character: character.level == null ? text.unobserved : new Intl.NumberFormat(locale).format(character.level),
    });
    const slots = fillTemplate(text.slots, { used: text.unobserved, total: text.unobserved });
    const logRead = readTime(text.activeRead, view.activeObservedAt, date, text);
    const objectivesRead = readTime(text.objectiveRead, view.objectivesObservedAt, date, text);
    const thresholdMs = (days ?? Infinity) * dayInMilliseconds;
    const rows = readyToTurnInFirst(view.entries).map(entry => ({
        id: entry.questId,
        title: entry.title || fillTemplate(text.questId, { id: entry.questId }),
        ready: readiness(entry, date, text),
        isReady: entry.ready === true,
        progress: progress(entry, view.objectivesObservedAt, thresholdMs, { date, text }),
    }));
    const copyTitle = fillTemplate(text.sectionTitle, { title: text.title, character: String(character.name), demo: character.isDemo ? ` (${text.demo})` : '' });

    return <>
        {rows.length > 0
            ? <TriageZone rows={rows} level={level} copyHeader={[copyTitle, slots, text.slotHint, logRead, objectivesRead]} text={text} />
            : <p role='status' className='quests-text quests-muted'>{view.activeObservedAt ? text.empty : text.noEvidence}</p>}
        <FoldedSection level='h3' title={text.about} choice={choice} onChoose={setChoice}>
            <div>
                <p className='quests-body'>{slots}</p>
                <p className='quests-body quests-muted'>{text.slotHint}</p>
                <p className='quests-body quests-muted'>{logRead}</p>
                <p className='quests-body quests-muted'>{objectivesRead}</p>
            </div>
            {rows.length > 0 && <>
                <div>
                    <label htmlFor={threshold} className='quests-body'>{text.ageThreshold}</label>
                    <NumberInput id={threshold} formatLocale={locale} value={days} onChange={setDays} min={1} maximumFractionDigits={0} description={text.ageHelp} />
                </div>
                <p className='quests-body quests-muted'>{text.turnInHint}</p>
                <p className='quests-body quests-muted'>{text.readinessHelp}</p>
            </>}
        </FoldedSection>
    </>;
};

const ActiveCharacterTriage = ({ workspaceId, character }: { workspaceId: Guid; character: SelectedCharacter }) => {
    const text = useTranslation(triageText);
    const [result] = QuestTriageForCharacter.use({ workspaceId, characterId: character.id });
    const heading = useId();
    const view = result.data.find(row => String(row.id) === String(character.id));

    return (
        <Surface as='section' className='quests-panel' aria-labelledby={heading}>
            <div className='quests-row'>
                <h2 id={heading} className='quests-title'>{text.title}</h2>
                {character.isDemo && <Tag severity='secondary' value={text.demo} />}
            </div>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!view} emptyMessage={text.noCharacter}>
                {view && <TriageReadings view={view} character={character} />}
            </QueryState>
        </Surface>
    );
};

/** A read-only triage list for the character selected in Progression. */
export const QuestTriagePanel = ({ workspaceId, character }: { workspaceId: Guid; character?: SelectedCharacter }) =>
    character && character.retiredAt == null
        ? <ActiveCharacterTriage key={`${workspaceId}-${character.id}`} workspaceId={workspaceId} character={character} />
        : null;
