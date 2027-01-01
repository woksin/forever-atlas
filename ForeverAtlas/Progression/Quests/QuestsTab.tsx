// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { ProgressBar, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QuestObservations } from './QuestObservations';
import { QuestLogForCharacter } from './Journal/Journal';
import { AttunementChainsForCharacter } from './Attunements/Attunements';
import { MarkQuestCompleteManually } from './ManualCompletion/ManualCompletion';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { QueryState } from '../../Design/QueryState';
import { RowWindowFooter, useRowWindow } from '../../Design/RowWindow';
import { useBreakpointDown } from '../../Design/useMediaQuery';
import { formatRelative } from '../../Design/format';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CatalogNotice, Panel, RunError, label, stateColor, useProgressionLabels, useRunner } from '../progressionShared';
import { CommandRunViewModel } from '../CommandRunViewModel';
import { progressionText } from '../progressionText';
import { questsText } from './questsText';
import './Quests.css';

const severities = { success: 'success', error: 'danger', warning: 'warn', info: 'info', default: 'secondary' } as const;

/** Quest journal and attunement chains of one character, with observed and manual state kept apart. */
export const QuestsTab = withViewModel<CommandRunViewModel, { characterId: Guid }>(CommandRunViewModel, ({ viewModel, props: { characterId } }) => {
    const { locale } = useMessageFormat();
    const { tab: text } = useTranslation(questsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [log, performLog] = QuestLogForCharacter.use({ characterId });
    const [chains, performChains] = AttunementChainsForCharacter.use({ characterId });
    const refresh = useCallback(() => { performLog({ characterId }); performChains({ characterId }); }, [performLog, performChains, characterId]);
    const [complete] = MarkQuestCompleteManually.use();
    const { run, error, busy } = useRunner(viewModel, refresh);
    const entries = log.data?.entries ?? [];
    const mobile = useBreakpointDown('sm');
    const rows = useRowWindow(entries, 5);

    const mark = (quest: unknown) => {
        complete.characterId = characterId as never;
        complete.quest = quest as never;
        run(complete);
    };

    return (
        <div className='quests-stack'>
            <CatalogNotice catalog={log.data?.catalog} />
            <RunError error={error} />
            <Panel title={text.attunements} action={<CompletenessChip completeness={chains.data?.attunementCompleteness} />}>
                <QueryState isReady={chains.isReady} isPerforming={chains.isPerforming} hasData={chains.hasData} isAuthorized={chains.isAuthorized} isSuccess={chains.isSuccess} isEmpty={(chains.data?.chains ?? []).length === 0} emptyMessage={text.noChains}>
                    {(chains.data?.chains ?? []).map(chain => (
                        <Surface key={String(chain.key)} as='div' className='quests-card'>
                            <div className='quests-row'>
                                <h3 className='quests-heading'>{chain.name}</h3>
                                <Tag severity='secondary' value={chain.contentName} />
                                <Tag severity={severities[stateColor(chain.observedState, 2, -1)]}
                                    value={chain.observed ? fillTemplate(text.observedState, { state: label(labels.attunementStates, chain.observedState, shared.unknown).toLowerCase() }) : text.notObserved} />
                            </div>
                            <ProgressBar mode='determinate' showValue={false} value={chain.stepCount > 0 ? (chain.stepsCountedComplete / chain.stepCount) * 100 : 0} aria-label={fillTemplate(text.chainSteps, { name: chain.name })} />
                            <span className='quests-caption quests-muted'>{fillTemplate(text.stepsComplete, { done: chain.stepsCountedComplete, total: chain.stepCount })}</span>
                            {chain.steps.map(step => (
                                <div key={String(step.quest)} className='quests-row'>
                                    <Tag severity={step.countsAsComplete ? 'success' : 'secondary'} value={label(labels.questEvidences, step.evidence, shared.unknown)} />
                                    <span>{step.name}{step.minLevel != null ? fillTemplate(text.levelPlus, { level: step.minLevel }) : ''}</span>
                                    {step.conflict && <Tag severity='warn' value={text.disagree} />}
                                </div>
                            ))}
                        </Surface>
                    ))}
                </QueryState>
            </Panel>
            <QuestObservations characterId={characterId} />
            <Panel title={text.journal} action={
                <div className='quests-row'>
                    <span className='quests-muted'>{fillTemplate(text.observedAt, { when: log.data?.observedAt ? formatRelative(log.data.observedAt, undefined, locale) : text.never })}</span>
                    <CompletenessChip completeness={log.data?.completeness} />
                </div>
            }>
                <QueryState isReady={log.isReady} isPerforming={log.isPerforming} hasData={log.hasData} isAuthorized={log.isAuthorized} isSuccess={log.isSuccess} isEmpty={entries.length === 0} emptyMessage={text.noQuests}>
                    {(log.data?.conflicts ?? 0) > 0 && <span className='quests-warning'>{fillTemplate(text.conflicts, { count: log.data?.conflicts ?? 0 })}</span>}
                    {(log.data?.observedCompletedOutsideCatalog ?? 0) > 0 && <span className='quests-caption quests-muted'>{fillTemplate(text.outsideCatalog, { count: log.data?.observedCompletedOutsideCatalog ?? 0 })}</span>}
                    <NativeCardTable layout='brief' aria-label={text.journal} observeRows>
                        <thead>
                            <tr>{[...Object.values(text.columns), ''].map((h, i) => <th scope='col' key={i}>{h}</th>)}</tr>
                        </thead>
                        <tbody>
                            {(mobile ? rows.shown : entries).map(entry => (
                                <tr key={String(entry.quest)}>
                                    <th scope='row'>{entry.name}</th>
                                    <td>{entry.zone ?? text.unknown}</td>
                                    <td>{entry.minLevel ?? text.unknown}</td>
                                    <td>
                                        <Tag severity={entry.countsAsComplete ? 'success' : 'secondary'} value={label(labels.questEvidences, entry.evidence, shared.unknown)} />
                                        {entry.manuallyMarked && Number(entry.evidence) !== 4 && <Tag className='quests-tag-gap' severity='secondary' value={entry.markedAt ? fillTemplate(text.alsoMarkedAt, { when: formatRelative(entry.markedAt, undefined, locale) }) : text.alsoMarked} />}
                                        {entry.conflict && <Tag className='quests-tag-gap' severity='warn' value={text.conflict} />}
                                    </td>
                                    <td>
                                        {!entry.manuallyMarked && Number(entry.evidence) !== 1 && entry.inCatalog && <Button size='small' disabled={busy} onClick={() => mark(entry.quest)}>{text.markComplete}</Button>}
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </NativeCardTable>
                    {mobile && <RowWindowFooter rows={rows} />}
                </QueryState>
            </Panel>
        </div>
    );
});
