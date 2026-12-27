// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Chip, Message } from '@cratis/components/Display';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import type { DropTargetProgress } from './Tracking';
import { basisLabel, formatChance, timelineLabel } from './dropAttemptText';
import { SetDropChanceEstimate } from '../Estimating/Estimating';
import { MarkDropTargetObtained } from '../MarkingObtained/MarkingObtained';
import { RecordDropAttempts } from '../RecordingAttempts/RecordingAttempts';
import { RemoveDropTarget } from '../Removing/Removing';
import { ReopenDropTarget } from '../Reopening/Reopening';
import { DropTargetCardViewModel } from './DropTargetCardViewModel';
import { LuckCrowd } from './LuckCrowd';
import { Metric } from '../../../Design/Planning';
import { CharacterNames } from '../../useCharacterNames';
import { formatInstant } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import './DropTargetCard.css';

const Luck = ({ target }: { target: DropTargetProgress }) => {
    const { luck } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    if (target.estimatedChance == null || target.chanceSeenByNow == null) {
        return <p className='drop-target-card__secondary'>{luck.unknown}</p>;
    }
    return (
        <div>
            <Metric
                label={luck.label}
                value={formatChance(target.chanceSeenByNow, locale)}
                hint={fillTemplate(luck.hint, { chance: formatChance(target.estimatedChance, locale), attempts: target.attempts.toLocaleString(locale) })}
            />
            <span className='drop-target-card__caption'>
                {luck.note}
            </span>
        </div>
    );
};

const Breakdown = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => {
    const { breakdown } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    return (
    <details>
        <summary className='drop-target-card__summary'>{breakdown.summary}</summary>
        {target.byCharacter.length === 0
            ? <p className='drop-target-card__secondary'>{breakdown.none}</p>
            : <>
                <ul className='drop-target-card__list'>
                    {target.byCharacter.map(entry => (
                        <li key={entry.characterId?.toString() ?? 'none'}>
                            {entry.characterId ? characters.nameOf(entry.characterId) : breakdown.noCharacter} · {entry.attempts.toLocaleString(locale)}
                            {entry.evidence && fillTemplate(breakdown.countedFrom, { evidence: entry.evidence })}
                            {entry.lastAttemptAt && fillTemplate(breakdown.last, { when: formatInstant(entry.lastAttemptAt, undefined, locale) })}
                        </li>
                    ))}
                </ul>
                <ul className='drop-target-card__list'>
                    {target.byAccount.map(entry => (
                        <li key={entry.accountAlias?.toString() ?? 'none'}>
                            {entry.accountAlias ? fillTemplate(breakdown.account, { alias: entry.accountAlias.toString() }) : breakdown.accountUnknown} · {entry.attempts.toLocaleString(locale)}
                        </li>
                    ))}
                </ul>
            </>}
    </details>
    );
};

const Timeline = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => {
    const { timeline, timelineKinds } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    return (
    <details>
        <summary className='drop-target-card__summary'>{timeline.summary}</summary>
        <ol className='drop-target-card__list'>
            {target.timeline.map((entry, index) => (
                <li key={`${new Date(entry.at).getTime()}:${entry.kind}:${index}`}>
                    {formatInstant(entry.at, undefined, locale)} · {timelineLabel(timelineKinds, entry.kind, entry.count, locale)}
                    {entry.characterId && ` · ${characters.nameOf(entry.characterId)}`}
                    {entry.evidence && ` · ${entry.evidence}`}
                </li>
            ))}
        </ol>
        {target.timelineEntries > target.timeline.length && (
            <span className='drop-target-card__caption'>
                {fillTemplate(timeline.showing, { shown: target.timeline.length.toLocaleString(locale), total: target.timelineEntries.toLocaleString(locale) })}
            </span>
        )}
    </details>
    );
};

const DropTargetCardView = ({ viewModel, props: { target, characters } }: IViewContext<DropTargetCardViewModel, { target: DropTargetProgress; characters: CharacterNames }>) => {
    const [record] = RecordDropAttempts.use();
    const [mark] = MarkDropTargetObtained.use();
    const [reopen] = ReopenDropTarget.use();
    const [estimate] = SetDropChanceEstimate.use();
    const [remove] = RemoveDropTarget.use();
    const id = useId();
    const { card, basis: basisText } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    const { characterId, countText, estimateText, confirmRemove, count, chance, busy, error } = viewModel;
    const obtained = target.obtained;
    const markedByHand = viewModel.markedByHand(target);

    return (
        <Surface as='article' className='drop-target-card'>
            <div className='drop-target-card__row'>
                <h3 className='drop-target-card__title'>{target.name}</h3>
                <span className='drop-target-card__caption'>{fillTemplate(card.item, { id: target.itemId })}</span>
                {obtained
                    ? <Chip className='drop-target-card__chip drop-target-card__chip--obtained' label={obtained.fromLootLog ? card.seenInLootLog : card.obtained} />
                    : <Chip className='drop-target-card__chip' label={card.hunting} />}
            </div>
            <p className='drop-target-card__secondary'>
                {basisLabel(basisText, target)}
                {target.countFrom ? fillTemplate(card.countedFrom, { when: formatInstant(target.countFrom, undefined, locale) }) : card.allHistory}
            </p>

            <div className='drop-target-card__metrics'>
                <Metric
                    label={obtained ? card.attemptsUntil : card.attemptsSoFar}
                    value={target.attempts.toLocaleString(locale)}
                    hint={fillTemplate(card.attemptsHint, { observed: target.observedAttempts.toLocaleString(locale), manual: target.manualAttempts.toLocaleString(locale) })}
                />
                <Luck target={target} />
            </div>
            {target.estimatedChance != null && target.chanceSeenByNow != null && target.attempts > 0 && (
                <LuckCrowd chance={target.estimatedChance} chanceSeenByNow={target.chanceSeenByNow} attempts={target.attempts} obtained={!!obtained} />
            )}

            {obtained && (
                <div role='alert'>
                    <Message severity='success' live={false}>
                        {obtained.fromLootLog
                            ? fillTemplate(card.lootLogAlert, { when: formatInstant(obtained.at, undefined, locale) })
                            : fillTemplate(card.manualAlert, { when: formatInstant(obtained.at, undefined, locale), who: obtained.characterId ? fillTemplate(card.manualAlertFor, { name: characters.nameOf(obtained.characterId) }) : '' })}
                        {' '}
                        <Button size='small' variant='ghost' disabled={busy} onClick={() => void viewModel.keepHunting(target, reopen, card)}>{card.keepHunting}</Button>
                    </Message>
                </div>
            )}

            <div className='drop-target-card__row drop-target-card__row--form'>
                <LabeledDropdown label={card.character} value={characterId} onChange={value => { viewModel.characterId = value; }} width='180px'
                    options={[{ value: '', label: card.noCharacter }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
                <Button disabled={busy || markedByHand} onClick={() => void viewModel.add(target, record, 1, card)}>{card.plusOne}</Button>
                <div className='drop-target-card__field drop-target-card__field--count'>
                    <label htmlFor={`${id}-attempts`}>{card.attempts}</label>
                    <TextInput id={`${id}-attempts`} aria-describedby={`${id}-attempts-help`} value={countText} onChange={value => { viewModel.countText = value; }} />
                    <small id={`${id}-attempts-help`}>{card.negativeCorrects}</small>
                </div>
                <Button variant='outline' disabled={busy || markedByHand || count === 0} onClick={() => void viewModel.add(target, record, count, card)}>{card.add}</Button>
                {!markedByHand && <Button variant='outline' tone='positive' disabled={busy} onClick={() => void viewModel.markObtained(target, mark, card)}>{card.markObtained}</Button>}
            </div>

            <div className='drop-target-card__row drop-target-card__row--form'>
                <div className='drop-target-card__field drop-target-card__field--estimate'>
                    <label htmlFor={`${id}-estimate`}>{card.estimate}</label>
                    <TextInput id={`${id}-estimate`} aria-describedby={`${id}-estimate-help`} value={estimateText} onChange={value => { viewModel.estimateText = value; }} invalid={chance === undefined} />
                    <small id={`${id}-estimate-help`} className={chance === undefined ? 'drop-target-card__invalid' : undefined}>{chance === undefined ? card.estimateInvalid : card.estimateEmpty}</small>
                </div>
                <Button variant='outline' disabled={busy || chance === undefined} onClick={() => void viewModel.saveEstimate(target, estimate, card)}>{card.saveEstimate}</Button>
                {confirmRemove
                    ? <>
                        <Button tone='critical' disabled={busy} onClick={() => void viewModel.removeTarget(target, remove, card)}>{card.removeConfirm}</Button>
                        <Button variant='ghost' onClick={() => { viewModel.confirmRemove = false; }}>{card.cancel}</Button>
                    </>
                    : <Button variant='ghost' tone='critical' onClick={() => { viewModel.confirmRemove = true; }}>{card.remove}</Button>}
            </div>
            {error && <Message severity='error' text={error} />}

            <Breakdown target={target} characters={characters} />
            <Timeline target={target} characters={characters} />
        </Surface>
    );
};

/** One hunted item: its count, the luck figure when the player gave an estimate, and the actions on it. */
export const DropTargetCard = withViewModel(DropTargetCardViewModel, DropTargetCardView);
