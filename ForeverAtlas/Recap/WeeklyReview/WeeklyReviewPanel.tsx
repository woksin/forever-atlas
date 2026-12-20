// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { clockTime } from '../../Agenda/Week/weekPlan';
import { WeekBlocksInWorkspace } from '../../Agenda/WeekPlan/Listing/Listing';
import type { WeekBlock } from '../../Agenda/WeekPlan/Listing/Listing';
import { PlaceWeekBlock } from '../../Agenda/WeekPlan/Placing/Placing';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { Panel } from '../../Design/Planning';
import { ShareCardButton } from '../../Exporting/Cards/ShareCardDialog';
import { formatSignedCopper } from '../../Farming/money';
import { readStatus } from '../recapBlocks';
import { formatInZone, RecapPeriod } from '../recapPeriod';
import { WeeklyComparisonInWorkspace } from './Comparison/Comparison';
import { WeekBlockOutcome } from './Comparison/WeekBlockOutcome';
import { WeeklyActivityKind } from './Comparison/WeeklyActivityKind';
import type { WeeklyActivity } from './Comparison/Comparison';
import { RecordedWeeklyGold } from './Money/Money';
import { ReflectionPanel } from './Reflection/ReflectionPanel';
import { WeeklyReviewPanelViewModel } from './WeeklyReviewPanelViewModel';
import { weeklyReviewText } from './weeklyReviewText';
import './WeeklyReviewPanel.css';

const nextDay = (day: string) => {
    const date = new Date(`${day}T00:00:00Z`);
    date.setUTCDate(date.getUTCDate() + 7);
    return date.toISOString().slice(0, 10);
};

const matchesCopy = (other: WeekBlock, block: WeekBlock) =>
    other.day === nextDay(block.day) && other.startMinute === block.startMinute && other.minutes === block.minutes &&
    other.kind === block.kind && other.title === block.title && other.source === block.source &&
    other.sourceId?.toString() === block.sourceId?.toString() && other.characterId?.toString() === block.characterId?.toString();

export const WeeklyReviewPanel = withViewModel<WeeklyReviewPanelViewModel, { workspaceId: Guid; period: RecapPeriod; isDemo: boolean; canCarry: boolean }>(WeeklyReviewPanelViewModel, ({ viewModel: carry, props: { workspaceId, period, isDemo, canCarry } }) => {
    const text = useTranslation(weeklyReviewText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { preferences } = useAccessibility();
    const [comparison] = WeeklyComparisonInWorkspace.use({ workspaceId, weekStart: period.start, timeZoneId: period.timeZone });
    const [gold] = RecordedWeeklyGold.use({ workspaceId, weekStart: period.start, weekEnd: period.end, timeZoneId: period.timeZone });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [plan] = WeekBlocksInWorkspace.use({ workspaceId });
    const [place] = PlaceWeekBlock.use();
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
        if (await carry.run(place, text.carryFailed)) setCopied(previous => [...previous, block.id.toString()]);
    };

    return <>
        <div><ShareCardButton key={`${workspaceId}:${period.start}:${period.end}:${period.timeZone}`} workspaceId={workspaceId}
            roster={readStatus(directory) ? undefined : directory.data}
            source={{ kind: 'week', start: period.start, end: period.end, isDemo,
                comparison: compareStatus ? undefined : comparison.data, netCopper: goldStatus ? undefined : net }} /></div>
        <Panel title={text.plan}>
            <p className='weekly-review-text weekly-review-muted'>{text.planHint}</p>
            {canCarry && !isDemo && <p className='weekly-review-text weekly-review-muted'>{text.carryHint}</p>}
            {compareStatus ? <p role='status' className='weekly-review-text'>{text[compareStatus]}</p> : blocks.length === 0 ?
                <p className='weekly-review-text'>{text.emptyPlan}</p> : <ul className='weekly-review-plan'>
                    {blocks.map(({ block, outcome, evidence, canCarryOver }) => {
                        const already = copied.includes(block.id.toString()) || plan.data?.some(other => matchesCopy(other, block));
                        return <li key={block.id.toString()} className='weekly-review-block'>
                            <p className='weekly-review-text'>{block.title} · {block.day} · {clockTime(block.startMinute, locale)}{block.characterId ? ` · ${nameOf(block.characterId)}` : ''}</p>
                            <Tag severity={outcome === WeekBlockOutcome.hit ? 'success' : 'secondary'}
                                value={text.outcomes[WeekBlockOutcome[outcome] as keyof typeof text.outcomes]} />
                            {evidence && <p className='weekly-review-text'>{activityLine(evidence)}</p>}
                            {canCarry && canCarryOver && !isDemo && (already ? <p className='weekly-review-text'>{text.carried}</p> :
                                <Button type='button' size='small' variant='ghost' disabled={carry.busy || !!readStatus(plan)} onClick={() => void copyBlock(block)}>{text.carry}</Button>)}
                        </li>;
                    })}
                </ul>}
            {carry.error && <Message severity='error' text={carry.error} />}
        </Panel>
        <Panel title={text.activity}>
            <p className='weekly-review-text weekly-review-muted'>{text.activityHint}</p>
            {compareStatus ? <p role='status' className='weekly-review-text'>{text[compareStatus]}</p> : activity.length === 0 ?
                <p className='weekly-review-text'>{text.emptyActivity}</p> : <ul className='weekly-review-list'>
                    {activity.map((row, index) => <li key={`${row.kind}:${row.at.toString()}:${index}`}>{activityLine(row)}</li>)}
                </ul>}
        </Panel>
        <Panel title={text.gold}>
            <p className='weekly-review-text weekly-review-muted'>{text.goldHint}</p>
            {goldStatus ? <p role='status' className='weekly-review-text'>{text[goldStatus]}</p> : <>
                <p className='weekly-review-text'>{net == null ? text.noGold : copper(net)}</p>
                <h3 className='weekly-review-subheading'>{text.earners}</h3>
                {earners.length === 0 ? <p className='weekly-review-text'>{text.noEarners}</p> :
                    <ol className='weekly-review-list weekly-review-earners'>{earners.map(row =>
                        <li key={row.characterId.toString()}>{nameOf(row.characterId)} · {copper(row.netCopper)}</li>)}</ol>}
            </>}
        </Panel>
        {isDemo ? <div role='alert'><Message severity='info' text={text.demo} live={false} /></div> : <ReflectionPanel workspaceId={workspaceId} weekStart={period.start} />}
    </>;
});
