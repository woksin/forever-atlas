// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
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

const row = { display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' } as const;

const Luck = ({ target }: { target: DropTargetProgress }) => {
    if (target.estimatedChance == null || target.chanceSeenByNow == null) {
        return <Typography variant='body2' color='text.secondary'>Drop chance unknown. Atlas ships no drop rates; add your own estimate to see a probability.</Typography>;
    }
    return (
        <Box>
            <Metric
                label='Chance of having seen it by now · based on your estimate'
                value={formatChance(target.chanceSeenByNow)}
                hint={`1 − (1 − p)^n with your estimate p = ${formatChance(target.estimatedChance)} per attempt and n = ${target.attempts.toLocaleString()} attempts`}
            />
            <Typography variant='caption' color='text.secondary'>
                Your estimate, not a known or official drop rate. Assumes every attempt has the same independent chance.
            </Typography>
        </Box>
    );
};

const Breakdown = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => (
    <Box component='details'>
        <Typography component='summary' variant='subtitle2' sx={{ cursor: 'pointer' }}>Attempts per character and account</Typography>
        {target.byCharacter.length === 0
            ? <Typography variant='body2' color='text.secondary'>No attempts counted yet.</Typography>
            : <>
                <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                    {target.byCharacter.map(entry => (
                        <Typography component='li' variant='body2' key={entry.characterId?.toString() ?? 'none'}>
                            {entry.characterId ? characters.nameOf(entry.characterId) : 'No character recorded'} · {entry.attempts.toLocaleString()}
                            {entry.evidence && ` · counted from ${entry.evidence}`}
                            {entry.lastAttemptAt && ` · last ${formatInstant(entry.lastAttemptAt)}`}
                        </Typography>
                    ))}
                </Box>
                <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                    {target.byAccount.map(entry => (
                        <Typography component='li' variant='body2' key={entry.accountAlias?.toString() ?? 'none'}>
                            {entry.accountAlias ? `Account ${entry.accountAlias}` : 'Account not known'} · {entry.attempts.toLocaleString()}
                        </Typography>
                    ))}
                </Box>
            </>}
    </Box>
);

const Timeline = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => (
    <Box component='details'>
        <Typography component='summary' variant='subtitle2' sx={{ cursor: 'pointer' }}>Timeline</Typography>
        <Box component='ol' sx={{ my: 0.5, pl: 3 }}>
            {target.timeline.map((entry, index) => (
                <Typography component='li' variant='body2' key={`${new Date(entry.at).getTime()}:${entry.kind}:${index}`}>
                    {formatInstant(entry.at)} · {timelineLabel(entry.kind, entry.count)}
                    {entry.characterId && ` · ${characters.nameOf(entry.characterId)}`}
                    {entry.evidence && ` · ${entry.evidence}`}
                </Typography>
            ))}
        </Box>
        {target.timelineEntries > target.timeline.length && (
            <Typography variant='caption' color='text.secondary'>
                Showing the latest {target.timeline.length.toLocaleString()} of {target.timelineEntries.toLocaleString()} entries.
            </Typography>
        )}
    </Box>
);

/** One hunted item: its count, the luck figure when the player gave an estimate, and the actions on it. */
export const DropTargetCard = ({ target, characters }: { target: DropTargetProgress; characters: CharacterNames }) => {
    const [record] = RecordDropAttempts.use();
    const [mark] = MarkDropTargetObtained.use();
    const [reopen] = ReopenDropTarget.use();
    const [estimate] = SetDropChanceEstimate.use();
    const [remove] = RemoveDropTarget.use();
    const runner = useCommandRunner();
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
    }, 'The attempts could not be added.');

    const markObtained = () => runner.run(() => {
        mark.targetId = target.id;
        mark.characterId = character;
        mark.obtainedAt = undefined as never;
        return mark.execute();
    }, 'The target could not be marked obtained.');

    const keepHunting = () => runner.run(() => {
        reopen.targetId = target.id;
        return reopen.execute();
    }, 'The target could not be reopened.');

    const saveEstimate = () => runner.run(() => {
        estimate.targetId = target.id;
        estimate.chance = (chance ?? undefined) as never;
        return estimate.execute();
    }, 'The estimate could not be saved.');

    const removeTarget = () => runner.run(() => {
        remove.targetId = target.id;
        return remove.execute();
    }, 'The target could not be removed.');

    return (
        <Paper component='article' variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Box sx={row}>
                <Typography variant='h3' component='h3' sx={{ fontSize: '1.05rem' }}>{target.name}</Typography>
                <Typography variant='caption' color='text.secondary'>Item {target.itemId}</Typography>
                {obtained
                    ? <Chip size='small' color='success' label={obtained.fromLootLog ? 'Seen in your loot log' : 'Obtained'} />
                    : <Chip size='small' variant='outlined' label='Hunting' />}
            </Box>
            <Typography variant='body2' color='text.secondary'>
                {basisLabel(target)}
                {target.countFrom ? ` · counted from ${formatInstant(target.countFrom)}` : ' · all your recorded history'}
            </Typography>

            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 3 }}>
                <Metric
                    label={obtained ? 'Attempts until obtained' : 'Attempts so far'}
                    value={target.attempts.toLocaleString()}
                    hint={`${target.observedAttempts.toLocaleString()} from your observations · ${target.manualAttempts.toLocaleString()} added by hand`}
                />
                <Luck target={target} />
            </Box>

            {obtained && (
                <Alert severity='success' action={<Button size='small' color='inherit' disabled={runner.busy} onClick={keepHunting}>Keep hunting</Button>}>
                    {obtained.fromLootLog
                        ? `The item was visible in a loot window on ${formatInstant(obtained.at)}. The loot log records visible loot, not confirmed pickups.`
                        : `Marked obtained by hand on ${formatInstant(obtained.at)}${obtained.characterId ? ` for ${characters.nameOf(obtained.characterId)}` : ''}.`}
                </Alert>
            )}

            <Box sx={row}>
                <TextField select label='Character' size='small' value={characterId} sx={{ minWidth: 180 }} onChange={event => setCharacterId(event.target.value)}>
                    <MenuItem value=''>No character</MenuItem>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <Button variant='contained' disabled={runner.busy || markedByHand} onClick={() => add(1)}>+1 attempt</Button>
                <TextField label='Attempts' size='small' value={countText} sx={{ width: 110 }} onChange={event => setCountText(event.target.value)}
                    helperText='Negative corrects' />
                <Button variant='outlined' disabled={runner.busy || markedByHand || count === 0} onClick={() => add(count)}>Add</Button>
                {!markedByHand && <Button variant='outlined' color='success' disabled={runner.busy} onClick={markObtained}>Mark obtained</Button>}
            </Box>

            <Box sx={row}>
                <TextField label='Your estimate, % per attempt' size='small' value={estimateText} sx={{ minWidth: 220 }}
                    onChange={event => setEstimateText(event.target.value)} error={chance === undefined}
                    helperText={chance === undefined ? 'Above 0 and up to 100, or empty for unknown.' : 'Empty means unknown'} />
                <Button variant='outlined' disabled={runner.busy || chance === undefined} onClick={saveEstimate}>Save estimate</Button>
                {confirmRemove
                    ? <>
                        <Button color='error' variant='contained' disabled={runner.busy} onClick={removeTarget}>Remove target and its hand-added attempts</Button>
                        <Button onClick={() => setConfirmRemove(false)}>Cancel</Button>
                    </>
                    : <Button color='error' onClick={() => setConfirmRemove(true)}>Remove</Button>}
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}

            <Breakdown target={target} characters={characters} />
            <Timeline target={target} characters={characters} />
        </Paper>
    );
};
