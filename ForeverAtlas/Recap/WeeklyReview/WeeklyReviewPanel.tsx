// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { clockTime } from '../../Agenda/Week/weekPlan';
import { WeekBlocksInWorkspace } from '../../Agenda/WeekPlan/Listing/Listing';
import type { WeekBlock } from '../../Agenda/WeekPlan/Listing/Listing';
import { PlaceWeekBlock } from '../../Agenda/WeekPlan/Placing/Placing';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { Panel } from '../../Design/Planning';
import { formatSignedCopper } from '../../Farming/money';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { readStatus } from '../recapBlocks';
import { formatInZone, RecapPeriod } from '../recapPeriod';
import { WeeklyComparisonInWorkspace } from './Comparison/Comparison';
import { WeekBlockOutcome } from './Comparison/WeekBlockOutcome';
import { WeeklyActivityKind } from './Comparison/WeeklyActivityKind';
import type { WeeklyActivity } from './Comparison/Comparison';
import { RecordedWeeklyGold } from './Money/Money';
import { ReflectionPanel } from './Reflection/ReflectionPanel';
import { weeklyReviewText } from './weeklyReviewText';

const nextDay = (day: string) => {
    const date = new Date(`${day}T00:00:00Z`);
    date.setUTCDate(date.getUTCDate() + 7);
    return date.toISOString().slice(0, 10);
};

const matchesCopy = (other: WeekBlock, block: WeekBlock) =>
    other.day === nextDay(block.day) && other.startMinute === block.startMinute && other.minutes === block.minutes &&
    other.kind === block.kind && other.title === block.title && other.source === block.source &&
    other.sourceId?.toString() === block.sourceId?.toString() && other.characterId?.toString() === block.characterId?.toString();

export const WeeklyReviewPanel = ({ workspaceId, period, isDemo, canCarry }: { workspaceId: Guid; period: RecapPeriod; isDemo: boolean; canCarry: boolean }) => {
    const text = useTranslation(weeklyReviewText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { preferences } = useAccessibility();
    const [comparison] = WeeklyComparisonInWorkspace.use({ workspaceId, weekStart: period.start, timeZoneId: period.timeZone });
    const [gold] = RecordedWeeklyGold.use({ workspaceId, weekStart: period.start, weekEnd: period.end, timeZoneId: period.timeZone });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [plan] = WeekBlocksInWorkspace.use({ workspaceId });
    const [place] = PlaceWeekBlock.use();
    const carry = useCommandRunner();
    const [copied, setCopied] = useState<string[]>([]);
    const activity = comparison.data?.activities ?? [];
    const blocks = comparison.data?.blocks ?? [];
    const compareStatus = comparison.data?.available === false ? 'unavailable' : readStatus(comparison);
    const goldStatus = gold.data?.available === false ? 'unavailable' : readStatus(gold);
    const net = gold.data?.netCopper;
    const earners = gold.data?.earners ?? [];
    const names = new Map((directory.data ?? []).map(row => [row.id.toString(), row.name]));
    const nameOf = (id: Guid) => names.get(id.toString()) ?? text.unknownCharacter;
    const at = formatInZone(locale, period.timeZone, preferences.timeFormat);
    const copper = (value: number) => formatSignedCopper(value, true, locale);
    const activityLine = (row: WeeklyActivity) => [text.kinds[WeeklyActivityKind[row.kind] as keyof typeof text.kinds], row.label,
        row.characterId ? nameOf(row.characterId) : undefined, at(row.at)].filter(Boolean).join(' · ');

    const copyBlock = async (block: WeekBlock) => {
        if (carry.busy || !canCarry || isDemo || readStatus(plan) || plan.data?.some(other => matchesCopy(other, block))) return;
        place.workspaceId = workspaceId as never;
        place.characterId = (block.characterId ?? undefined) as never;
        place.kind = block.kind;
        place.title = block.title;
        place.day = nextDay(block.day);
        place.startMinute = block.startMinute;
        place.minutes = block.minutes;
        place.source = block.source;
        place.sourceId = (block.sourceId ?? undefined) as never;
        if (await carry.run(async () => ({ isSuccess: (await place.execute()).isSuccess }), text.carryFailed)) setCopied(previous => [...previous, block.id.toString()]);
    };

    return <>
        <Panel title={text.plan}>
            <Typography color='text.secondary'>{text.planHint}</Typography>
            {canCarry && !isDemo && <Typography color='text.secondary'>{text.carryHint}</Typography>}
            {compareStatus ? <Typography role='status'>{text[compareStatus]}</Typography> : blocks.length === 0 ?
                <Typography>{text.emptyPlan}</Typography> : <Box component='ul' sx={{ display: 'grid', gap: 1, m: 0, pl: 3 }}>
                    {blocks.map(({ block, outcome, evidence, canCarryOver }) => {
                        const already = copied.includes(block.id.toString()) || plan.data?.some(other => matchesCopy(other, block));
                        return <Box component='li' key={block.id.toString()} sx={{ overflowWrap: 'anywhere' }}>
                            <Typography>{block.title} · {block.day} · {clockTime(block.startMinute, locale)}{block.characterId ? ` · ${nameOf(block.characterId)}` : ''}</Typography>
                            <Chip size='small' color={outcome === WeekBlockOutcome.hit ? 'success' : 'default'}
                                label={text.outcomes[WeekBlockOutcome[outcome] as keyof typeof text.outcomes]} />
                            {evidence && <Typography variant='body2'>{activityLine(evidence)}</Typography>}
                            {canCarry && canCarryOver && !isDemo && (already ? <Typography variant='body2'>{text.carried}</Typography> :
                                <Button size='small' disabled={carry.busy || !!readStatus(plan)} onClick={() => void copyBlock(block)}>{text.carry}</Button>)}
                        </Box>;
                    })}
                </Box>}
            {carry.error && <Alert severity='error'>{carry.error}</Alert>}
        </Panel>
        <Panel title={text.activity}>
            <Typography color='text.secondary'>{text.activityHint}</Typography>
            {compareStatus ? <Typography role='status'>{text[compareStatus]}</Typography> : activity.length === 0 ?
                <Typography>{text.emptyActivity}</Typography> : <Box component='ul' sx={{ m: 0, pl: 3, overflowWrap: 'anywhere' }}>
                    {activity.map((row, index) => <Typography component='li' key={`${row.kind}:${row.at.toString()}:${index}`}>{activityLine(row)}</Typography>)}
                </Box>}
        </Panel>
        <Panel title={text.gold}>
            <Typography color='text.secondary'>{text.goldHint}</Typography>
            {goldStatus ? <Typography role='status'>{text[goldStatus]}</Typography> : <>
                <Typography>{net == null ? text.noGold : copper(net)}</Typography>
                <Typography component='h3' variant='subtitle1'>{text.earners}</Typography>
                {earners.length === 0 ? <Typography>{text.noEarners}</Typography> :
                    <Box component='ol' sx={{ m: 0, pl: 3 }}>{earners.map(row =>
                        <Typography component='li' key={row.characterId.toString()}>{nameOf(row.characterId)} · {copper(row.netCopper)}</Typography>)}</Box>}
            </>}
        </Panel>
        {isDemo ? <Alert severity='info'>{text.demo}</Alert> : <ReflectionPanel workspaceId={workspaceId} weekStart={period.start} />}
    </>;
};
