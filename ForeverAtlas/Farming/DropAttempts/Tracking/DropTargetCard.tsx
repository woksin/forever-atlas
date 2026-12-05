// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import type { DropTargetProgress } from './Tracking';
import { basisLabel, formatChance, parseEstimate, timelineLabel } from './dropAttemptText';
import { SetDropChanceEstimate } from '../Estimating/Estimating';
import { MarkDropTargetObtained } from '../MarkingObtained/MarkingObtained';
import { RecordDropAttempts } from '../RecordingAttempts/RecordingAttempts';
import { RemoveDropTarget } from '../Removing/Removing';
import { ReopenDropTarget } from '../Reopening/Reopening';
import { Metric } from '../../../Design/Planning';
import { CharacterNames } from '../../useCharacterNames';
import { useCommandRunner } from '../../useCommandRunner';
import { formatInstant } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { panelPadding, stackedFormSx } from '../../../Design/responsive';

const row = { display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', ...stackedFormSx } as const;

const Luck = ({ target }: { target: DropTargetProgress }) => {
    const { luck } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    if (target.estimatedChance == null || target.chanceSeenByNow == null) {
        return <Typography variant='body2' color='text.secondary'>{luck.unknown}</Typography>;
    }
    return (
        <Box>
            <Metric
                label={luck.label}
                value={formatChance(target.chanceSeenByNow, locale)}
                hint={fillTemplate(luck.hint, { chance: formatChance(target.estimatedChance, locale), attempts: target.attempts.toLocaleString(locale) })}
            />
            <Typography variant='caption' color='text.secondary'>
                {luck.note}
            </Typography>
        </Box>
    );
};

const Breakdown = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => {
    const { breakdown } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    return (
    <Box component='details'>
        <Typography component='summary' variant='subtitle2' sx={{ cursor: 'pointer' }}>{breakdown.summary}</Typography>
        {target.byCharacter.length === 0
            ? <Typography variant='body2' color='text.secondary'>{breakdown.none}</Typography>
            : <>
                <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                    {target.byCharacter.map(entry => (
                        <Typography component='li' variant='body2' key={entry.characterId?.toString() ?? 'none'}>
                            {entry.characterId ? characters.nameOf(entry.characterId) : breakdown.noCharacter} · {entry.attempts.toLocaleString(locale)}
                            {entry.evidence && fillTemplate(breakdown.countedFrom, { evidence: entry.evidence })}
                            {entry.lastAttemptAt && fillTemplate(breakdown.last, { when: formatInstant(entry.lastAttemptAt, undefined, locale) })}
                        </Typography>
                    ))}
                </Box>
                <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                    {target.byAccount.map(entry => (
                        <Typography component='li' variant='body2' key={entry.accountAlias?.toString() ?? 'none'}>
                            {entry.accountAlias ? fillTemplate(breakdown.account, { alias: entry.accountAlias.toString() }) : breakdown.accountUnknown} · {entry.attempts.toLocaleString(locale)}
                        </Typography>
                    ))}
                </Box>
            </>}
    </Box>
    );
};

const Timeline = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => {
    const { timeline, timelineKinds } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    return (
    <Box component='details'>
        <Typography component='summary' variant='subtitle2' sx={{ cursor: 'pointer' }}>{timeline.summary}</Typography>
        <Box component='ol' sx={{ my: 0.5, pl: 3 }}>
            {target.timeline.map((entry, index) => (
                <Typography component='li' variant='body2' key={`${new Date(entry.at).getTime()}:${entry.kind}:${index}`}>
                    {formatInstant(entry.at, undefined, locale)} · {timelineLabel(timelineKinds, entry.kind, entry.count, locale)}
                    {entry.characterId && ` · ${characters.nameOf(entry.characterId)}`}
                    {entry.evidence && ` · ${entry.evidence}`}
                </Typography>
            ))}
        </Box>
        {target.timelineEntries > target.timeline.length && (
            <Typography variant='caption' color='text.secondary'>
                {fillTemplate(timeline.showing, { shown: target.timeline.length.toLocaleString(locale), total: target.timelineEntries.toLocaleString(locale) })}
            </Typography>
        )}
    </Box>
    );
};

/** One hunted item: its count, the luck figure when the player gave an estimate, and the actions on it. */
export const DropTargetCard = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => {
    const [record] = RecordDropAttempts.use();
    const [mark] = MarkDropTargetObtained.use();
    const [reopen] = ReopenDropTarget.use();
    const [estimate] = SetDropChanceEstimate.use();
    const [remove] = RemoveDropTarget.use();
    const runner = useCommandRunner();
    const { card, basis: basisText } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    const [characterId, setCharacterId] = useState('');
    const [countText, setCountText] = useState('1');
    const [estimateText, setEstimateText] = useState(target.estimatedChance == null ? '' : String(Number((target.estimatedChance * 100).toPrecision(10))));
    const [confirmRemove, setConfirmRemove] = useState(false);

    const character = (characterId ? Guid.parse(characterId) : undefined) as never;
    const count = /^-?\d{1,5}$/.test(countText) ? Number(countText) : 0;
    const chance = parseEstimate(estimateText);
    const obtained = target.obtained;
    const markedByHand = !!obtained && !obtained.fromLootLog;

    const add = (amount: number) => runner.run(() => {
        record.targetId = target.id;
        record.characterId = character;
        record.count = amount;
        return record.execute();
    }, card.addFailed);

    const markObtained = () => runner.run(() => {
        mark.targetId = target.id;
        mark.characterId = character;
        mark.obtainedAt = undefined as never;
        return mark.execute();
    }, card.markFailed);

    const keepHunting = () => runner.run(() => {
        reopen.targetId = target.id;
        return reopen.execute();
    }, card.reopenFailed);

    const saveEstimate = () => runner.run(() => {
        estimate.targetId = target.id;
        estimate.chance = (chance ?? undefined) as never;
        return estimate.execute();
    }, card.estimateFailed);

    const removeTarget = () => runner.run(() => {
        remove.targetId = target.id;
        return remove.execute();
    }, card.removeFailed);

    return (
        <Paper component='article' variant='outlined' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Box sx={row}>
                <Typography variant='h3' component='h3' sx={{ fontSize: '1.05rem' }}>{target.name}</Typography>
                <Typography variant='caption' color='text.secondary'>{fillTemplate(card.item, { id: target.itemId })}</Typography>
                {obtained
                    ? <Chip size='small' color='success' label={obtained.fromLootLog ? card.seenInLootLog : card.obtained} />
                    : <Chip size='small' variant='outlined' label={card.hunting} />}
            </Box>
            <Typography variant='body2' color='text.secondary'>
                {basisLabel(basisText, target)}
                {target.countFrom ? fillTemplate(card.countedFrom, { when: formatInstant(target.countFrom, undefined, locale) }) : card.allHistory}
            </Typography>

            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 3 }}>
                <Metric
                    label={obtained ? card.attemptsUntil : card.attemptsSoFar}
                    value={target.attempts.toLocaleString(locale)}
                    hint={fillTemplate(card.attemptsHint, { observed: target.observedAttempts.toLocaleString(locale), manual: target.manualAttempts.toLocaleString(locale) })}
                />
                <Luck target={target} />
            </Box>

            {obtained && (
                <Alert severity='success' action={<Button size='small' color='inherit' disabled={runner.busy} onClick={keepHunting}>{card.keepHunting}</Button>}>
                    {obtained.fromLootLog
                        ? fillTemplate(card.lootLogAlert, { when: formatInstant(obtained.at, undefined, locale) })
                        : fillTemplate(card.manualAlert, { when: formatInstant(obtained.at, undefined, locale), who: obtained.characterId ? fillTemplate(card.manualAlertFor, { name: characters.nameOf(obtained.characterId) }) : '' })}
                </Alert>
            )}

            <Box sx={row}>
                <TextField select label={card.character} size='small' value={characterId} sx={{ minWidth: 180 }} onChange={event => setCharacterId(event.target.value)}>
                    <MenuItem value=''>{card.noCharacter}</MenuItem>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <Button variant='contained' disabled={runner.busy || markedByHand} onClick={() => add(1)}>{card.plusOne}</Button>
                <TextField label={card.attempts} size='small' value={countText} sx={{ width: 110 }} onChange={event => setCountText(event.target.value)}
                    helperText={card.negativeCorrects} />
                <Button variant='outlined' disabled={runner.busy || markedByHand || count === 0} onClick={() => add(count)}>{card.add}</Button>
                {!markedByHand && <Button variant='outlined' color='success' disabled={runner.busy} onClick={markObtained}>{card.markObtained}</Button>}
            </Box>

            <Box sx={row}>
                <TextField label={card.estimate} size='small' value={estimateText} sx={{ minWidth: 220 }}
                    onChange={event => setEstimateText(event.target.value)} error={chance === undefined}
                    helperText={chance === undefined ? card.estimateInvalid : card.estimateEmpty} />
                <Button variant='outlined' disabled={runner.busy || chance === undefined} onClick={saveEstimate}>{card.saveEstimate}</Button>
                {confirmRemove
                    ? <>
                        <Button color='error' variant='contained' disabled={runner.busy} onClick={removeTarget}>{card.removeConfirm}</Button>
                        <Button onClick={() => setConfirmRemove(false)}>{card.cancel}</Button>
                    </>
                    : <Button color='error' onClick={() => setConfirmRemove(true)}>{card.remove}</Button>}
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}

            <Breakdown target={target} characters={characters} />
            <Timeline target={target} characters={characters} />
        </Paper>
    );
};
