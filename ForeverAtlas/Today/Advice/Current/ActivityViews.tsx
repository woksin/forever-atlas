// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Chip, Divider, Drawer, Link, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Activity, Gold, Plan, eligibilityColors, riskClass } from './adviceTypes';
import { ActivityActions } from '../../Actions/ActivityActions';
import { Money, NoteList, Panel, formatSignedCopper } from '../../../Design/Planning';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../todayText';
import { InstanceCapSummary, useInstanceCapText } from '../../../Agenda/Instances';
import { useActivityText } from './useActivityText';
import { useMailCollectionText } from './useMailCollectionText';
import { CardTable } from '../../../Design/CardTable';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';

/**
 * The entity-card buttons for a row that carries ids (B-402). A row with no id shows plain text: nothing is guessed from the title.
 * The item card falls back to `Item #id` for an item the catalog never observed.
 */
export const RowEntityCards = ({ itemId, characterId, characterName, title }: { itemId?: number | null; characterId?: { toString(): string } | null; characterName?: string | null; title: string }) => (
    <>
        {itemId != null && <EntityCardTrigger entity={{ kind: 'item', id: itemId.toString() }} name={title} />}
        {characterId != null && characterName && <EntityCardTrigger entity={{ kind: 'character', id: characterId.toString() }} name={characterName} />}
    </>
);

/** A gold range is always shown as low to high with its middle, never as one confident number. */
export const GoldRangeText = ({ gold, unknownReason }: { gold: Gold | undefined; unknownReason?: string }) => {
    const { gold: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    return gold
        ? (
            <Box component='span' title={gold.basis}>
                {gold.lowCopper === gold.highCopper
                    ? <>{signed(gold.midCopper)} <Typography component='span' variant='caption' color='text.secondary'>{text.pointEstimate}</Typography></>
                    : <>{formatRange(signed(gold.lowCopper), signed(gold.highCopper), format.locale)} <Typography component='span' variant='caption' color='text.secondary'>{format.fill(text.middle, { mid: signed(gold.midCopper) })}</Typography></>}
            </Box>
        )
        : <Box component='span' title={unknownReason}>{text.unknown}</Box>;
};

export const EligibilityChip = ({ eligibility }: { eligibility: string }) => {
    const { eligibility: labels } = useTranslation(todayText);
    const token = Object.prototype.hasOwnProperty.call(eligibilityColors, eligibility) ? eligibility : 'blocked';
    return <Chip size='small' variant='outlined' color={eligibilityColors[token]} label={labelOf(labels, token)} />;
};

export const ActivityChips = ({ activity }: { activity: Activity }) => {
    const { activity: text, confidence } = useTranslation(todayText);
    return (
        <Box sx={{ display: 'flex', gap: 0.75, flexWrap: 'wrap' }}>
            <EligibilityChip eligibility={activity.eligibility} />
            <Chip size='small' variant='outlined' label={labelOf(confidence, activity.confidence)} />
            {activity.contentAffectedBy.length > 0 && <Chip size='small' variant='outlined' color='warning' label={text.affectedByContent} title={text.affectedByContentHint} />}
            {activity.hasStaleInputs && <Chip size='small' variant='outlined' color='warning' label={text.staleInput} />}
            {activity.evidence.some(evidence => evidence.isFixture) && <Chip size='small' variant='outlined' color='warning' label={text.fixtureData} />}
            {activity.onFrontier && <Chip size='small' variant='outlined' color='info' label={text.bestTradeOff} title={text.bestTradeOffHint} />}
            {activity.isBookmarked && <Chip size='small' color='primary' label={text.bookmarked} />}
            {activity.inPlan && <Chip size='small' variant='outlined' color='primary' label={text.inPlan} />}
            {activity.supersededByKey && <Chip size='small' variant='outlined' label={text.superseded} />}
        </Box>
    );
};

const Fact = ({ label, children }: { label: string; children: ReactNode }) => (
    <Box sx={{ minWidth: 140 }}>
        <Typography variant='overline' color='text.secondary' component='div'>{label}</Typography>
        <Typography variant='body1' component='div'>{children}</Typography>
    </Box>
);

export interface HeroProps {
    activity: Activity;
    comparison: string[];
    onEvidence: () => void;
}

/** The next action: what to do, the outcome range, the time, the risk and why it ranks first. */
export const HeroAction = ({ activity, comparison, onEvidence }: HeroProps) => {
    const { hero: text, risk } = useTranslation(todayText);
    const format = useMessageFormat();
    const display = useActivityText().forActivity(activity);
    return (
        <Paper variant='outlined' sx={{ p: 2.5, borderColor: 'primary.main' }} component='section' aria-label={text.ariaLabel}>
            <Typography variant='overline' color='primary'>{text.title}</Typography>
            <Typography variant='h5' component='h2' sx={{ mb: 1, overflowWrap: 'anywhere' }}>{display.title}<RowEntityCards itemId={activity.itemId} characterId={activity.characterId} characterName={activity.characterName} title={display.title} /></Typography>
            <ActivityChips activity={activity} />
            <Box sx={{ display: 'flex', gap: 3, flexWrap: 'wrap', my: 2 }}>
                <Fact label={text.expectedOutcome}><GoldRangeText gold={activity.gold} unknownReason={display.goldUnknownReason} /></Fact>
                <Fact label={text.time}>{format.fill(text.minutes, { count: activity.minutes })}</Fact>
                <Fact label={text.risk}><span title={display.riskReason}>{risk[riskClass(activity.risk)]}</span></Fact>
                {activity.costCopper > 0 && <Fact label={text.cashFirst}><Money copper={activity.costCopper} /></Fact>}
            </Box>
            <Typography variant='body2'><strong>{text.why}</strong> {display.why}</Typography>
            {activity.gold ? <Typography variant='body2' color='text.secondary'>{activity.gold.basis}</Typography> : <Typography variant='body2' color='text.secondary'>{display.goldUnknownReason}</Typography>}
            <Typography variant='body2' color='text.secondary'>{format.fill(text.riskReason, { reason: display.riskReason })}</Typography>
            {comparison.map(line => <Typography key={line} variant='body2' color='text.secondary'>{line}</Typography>)}
            <Box sx={{ display: 'flex', gap: 1, mt: 1.5, flexWrap: 'wrap' }}>
                {activity.link && <Button variant='contained' size='small' component={RouterLink} to={activity.link}>{format.fill(text.openIn, { module: activity.module })}</Button>}
                <Button variant='outlined' size='small' onClick={onEvidence}>{text.evidence}</Button>
            </Box>
        </Paper>
    );
};

/** The ranked list. Blocked and verify-first rows stay visible with their state instead of disappearing. */
export const ActivityTable = ({ activities, onSelect }: { activities: Activity[]; onSelect: (key: string) => void }) => {
    const { table: text, kind: kindLabels, risk, hero } = useTranslation(todayText);
    const format = useMessageFormat();
    const { forActivity: displayFor } = useActivityText();
    const cap = useInstanceCapText();
    return (
        <TableContainer component={Paper} variant='outlined'>
            <CardTable size='small' aria-label={text.ariaLabel}>
                <TableHead>
                    <TableRow>
                        <TableCell>{text.rank}</TableCell>
                        <TableCell>{text.action}</TableCell>
                        <TableCell>{text.kind}</TableCell>
                        <TableCell>{text.expectedOutcome}</TableCell>
                        <TableCell align='right'>{text.time}</TableCell>
                        <TableCell>{text.risk}</TableCell>
                        <TableCell align='right'>{text.score}</TableCell>
                        <TableCell />
                    </TableRow>
                </TableHead>
                <TableBody>
                    {activities.map(activity => {
                        const display = displayFor(activity);
                        return (
                            <TableRow key={activity.key} hover>
                                <TableCell>{activity.rank}</TableCell>
                                <TableCell>
                                    <Typography variant='body2' sx={{ mb: 0.5, overflowWrap: 'anywhere' }}>{display.title}<RowEntityCards itemId={activity.itemId} characterId={activity.characterId} characterName={activity.characterName} title={display.title} /></Typography>
                                    {activity.kind === 'instance-cap' && <Typography variant='caption' component='p' color='text.secondary'>{cap.range(activity.instanceCap)}</Typography>}
                                    {activity.mailCollection && <Typography variant='caption' component='p' color='text.secondary'>{display.why}</Typography>}
                                    <ActivityChips activity={activity} />
                                </TableCell>
                                <TableCell>{labelOf(kindLabels, activity.kind)}</TableCell>
                                <TableCell><GoldRangeText gold={activity.gold} unknownReason={display.goldUnknownReason} /></TableCell>
                                <TableCell align='right'>{format.fill(hero.minutes, { count: activity.minutes })}</TableCell>
                                <TableCell>{risk[riskClass(activity.risk)]}</TableCell>
                                <TableCell align='right'>{activity.eligibility === 'blocked' ? '—' : format.number(activity.score, 2)}</TableCell>
                                <TableCell align='right'><Button size='small' onClick={() => onSelect(activity.key)}>{text.evidence}</Button></TableCell>
                            </TableRow>
                        );
                    })}
                </TableBody>
            </CardTable>
        </TableContainer>
    );
};

const useVerifyFirstNotes = (notes: Plan['verifyFirst'], activities: Activity[]) => {
    const cap = useInstanceCapText();
    const capNotes = new Set(activities.filter(activity => activity.kind === 'instance-cap').flatMap(activity =>
        activity.prerequisites.map(row => row.resolution ?? row.label)));
    return notes.map(note => capNotes.has(note) ? cap.text.verify : note);
};

/** The steps chosen for the time budget, with a fallback per step and what has to be verified first. */
export const SessionPlanPanel = ({ plan, activities }: { plan: Plan; activities: Activity[] }) => {
    const { plan: text, placed } = useTranslation(todayText);
    const format = useMessageFormat();
    const mail = useMailCollectionText();
    const verifyFirst = useVerifyFirstNotes(plan.verifyFirst, activities);
    const mailTitles = new Map(activities.flatMap(activity => activity.mailCollection && activity.characterName
        ? [[activity.key, mail.title(activity.characterName)] as const] : []));
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    return (
        <Panel
            title={format.fill(text.title, { planned: plan.plannedMinutes, available: plan.availableMinutes })}
            aside={<Chip size='small' variant='outlined' label={plan.method === 'exact' ? text.exact : text.greedy} />}
        >
            {plan.steps.length === 0
                ? <Typography variant='body2' color='text.secondary'>{text.nothingFits}</Typography>
                : (
                    <CardTable size='small' aria-label={text.ariaLabel}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.start}</TableCell>
                                <TableCell>{text.step}</TableCell>
                                <TableCell>{text.expectedOutcome}</TableCell>
                                <TableCell>{text.placed}</TableCell>
                                <TableCell>{text.fallback}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.steps.map(step => (
                                <TableRow key={step.key}>
                                    <TableCell>{format.fill(text.startAt, { minute: step.startMinute })}</TableCell>
                                    <TableCell>{mailTitles.get(step.key) ?? step.title}<RowEntityCards itemId={step.itemId} characterId={step.characterId} characterName={step.characterName} title={mailTitles.get(step.key) ?? step.title} /> <Typography component='span' variant='caption' color='text.secondary'>{format.fill(text.stepMinutes, { minutes: step.minutes })}</Typography></TableCell>
                                    <TableCell><GoldRangeText gold={step.gold} unknownReason={text.noReturnEstimate} /></TableCell>
                                    <TableCell>{labelOf(placed, step.placedBecause)}</TableCell>
                                    <TableCell>{(step.fallbackKey ? mailTitles.get(step.fallbackKey) : undefined) ?? step.fallbackTitle ?? text.noAlternative}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </CardTable>
                )}
            {plan.steps.length > 0 && (
                <Typography variant='body2' color='text.secondary' sx={{ mt: 1 }}>
                    {plan.midCopper == null
                        ? text.noGoldTotal
                        : format.fill(text.sum, { range: formatRange(signed(plan.lowCopper ?? 0), signed(plan.highCopper ?? 0), format.locale), mid: signed(plan.midCopper) })}
                    {plan.stepsWithoutEstimate > 0 && ` ${format.fill(text.withoutEstimate, { count: plan.stepsWithoutEstimate })}`}
                </Typography>
            )}
            <NoteList title={text.verifyFirst} notes={verifyFirst} severity='warning' />
            <NoteList title={text.notes} notes={plan.notes} severity='info' />
        </Panel>
    );
};

export interface EvidenceDrawerProps {
    workspaceId: Guid;
    activity: Activity | undefined;
    evaluatedAt: Date | undefined;
    modelVersion: string;
    onClose: () => void;
    onChanged: () => void;
}

/** Everything a suggestion rests on: prerequisites, score terms, sources with timestamps, assumptions and the actions. */
export const EvidenceDrawer = ({ workspaceId, activity, evaluatedAt, modelVersion, onClose, onChanged }: EvidenceDrawerProps) => {
    const { drawer: text, hero, risk } = useTranslation(todayText);
    const format = useMessageFormat();
    const { forActivity: displayFor } = useActivityText();
    const display = activity && displayFor(activity);
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    return (
        <Drawer anchor='right' open={!!activity} onClose={onClose} slotProps={{ paper: { 'aria-labelledby': 'evidence-drawer-title', sx: { width: { xs: '100%', sm: 520 }, p: 2.5 } } as object }}>
            {activity && display && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 1, alignItems: 'flex-start' }}>
                        <Typography id='evidence-drawer-title' variant='h6' component='h2' sx={{ overflowWrap: 'anywhere', minWidth: 0 }}>{display.title}</Typography>
                        <Button size='small' onClick={onClose}>{text.close}</Button>
                    </Box>
                    <ActivityChips activity={activity} />
                    <Typography variant='body2'>{display.why}</Typography>
                    <ActivityCapEvidence activity={activity} />
                    <Typography variant='caption' color='text.secondary'>
                        {format.fill(text.reason, { code: activity.reasonCode, model: modelVersion, time: formatRelative(evaluatedAt, undefined, format.locale), module: activity.module })}
                    </Typography>

                    <Divider />
                    <Typography variant='subtitle2'>{text.outcomeHeading}</Typography>
                    <Typography variant='body2'>{text.expectedOutcome} <GoldRangeText gold={activity.gold} unknownReason={display.goldUnknownReason} /></Typography>
                    <Typography variant='body2' color='text.secondary'>{activity.gold?.basis ?? display.goldUnknownReason}</Typography>
                    <Typography variant='body2'>{format.fill(text.timeAndRisk, { minutes: activity.minutes, risk: risk[riskClass(activity.risk)], reason: display.riskReason })}</Typography>
                    {activity.costCopper > 0 && <Typography variant='body2'>{format.fill(text.cashFirst, { amount: signed(activity.costCopper) })}</Typography>}
                    {activity.deadline && <Typography variant='body2'>{format.fill(text.deadline, { time: format.dateTime(activity.deadline) })}</Typography>}

                    <ActivityPrerequisites activity={activity} />

                    <Divider />
                    <Typography variant='subtitle2'>{format.fill(text.score, { score: format.number(activity.score, 2) })}</Typography>
                    <CardTable size='small' aria-label={text.scoreTerms}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.term}</TableCell>
                                <TableCell align='right'>{text.rawPerHour}</TableCell>
                                <TableCell align='right'>{text.rank}</TableCell>
                                <TableCell align='right'>{text.weight}</TableCell>
                                <TableCell align='right'>{text.adds}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {activity.components.map(component => (
                                <TableRow key={component.name}>
                                    <TableCell>{component.name}{component.note ? ` (${component.note})` : ''}</TableCell>
                                    <TableCell align='right'>
                                        {component.rawPerHour == null ? '—' : component.name === 'gold-per-hour' ? signed(Math.round(component.rawPerHour)) : format.number(component.rawPerHour, 1)}
                                    </TableCell>
                                    <TableCell align='right'>{format.number(component.normalized, 2)}</TableCell>
                                    <TableCell align='right'>{format.number(component.weight, 2)}</TableCell>
                                    <TableCell align='right'>{format.number(component.contribution, 2)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </CardTable>
                    <Typography variant='caption' color='text.secondary'>
                        {text.goldPerHourNote}
                    </Typography>

                    <Divider />
                    <Typography variant='subtitle2'>{text.sources}</Typography>
                    <ActivityLogEvidence activity={activity} evaluatedAt={evaluatedAt} />
                    {activity.contentAffectedBy.map(affect => (
                        <Typography key={affect.factId} variant='caption' color='text.secondary' component='div'>
                            {format.fill(affect.isFixture ? text.contentChangeFixture : text.contentChange, { time: format.dateTime(affect.effectiveAt) })}
                        </Typography>
                    ))}
                    <NoteList title={text.assumptions} notes={display.assumptions} severity='info' />

                    <Divider />
                    <Typography variant='subtitle2'>{text.actions}</Typography>
                    <ActivityActions workspaceId={workspaceId} activityKey={activity.key} occurrenceKey={activity.occurrenceKey} isBookmarked={activity.isBookmarked} onChanged={onChanged} />
                    {activity.link && <Button size='small' variant='outlined' component={RouterLink} to={activity.link} sx={{ alignSelf: 'flex-start' }}>{format.fill(hero.openIn, { module: activity.module })}</Button>}
                </Box>
            )}
        </Drawer>
    );
};

const ActivityCapEvidence = ({ activity }: { activity: Activity }) => activity.kind === 'instance-cap'
    ? <InstanceCapSummary estimate={activity.instanceCap} /> : null;

const ActivityPrerequisites = ({ activity }: { activity: Activity }) => {
    const { drawer: text } = useTranslation(todayText);
    const cap = useInstanceCapText();
    const format = useMessageFormat();
    if (activity.kind === 'instance-cap') return <Typography variant='body2'>{cap.text.verify}</Typography>;
    return activity.prerequisites.length > 0 && (
        <>
            <Divider />
            <Typography variant='subtitle2'>{text.prerequisites}</Typography>
            {activity.prerequisites.map(prerequisite => (
                <Box key={prerequisite.label}>
                    <Typography variant='body2'>
                        {format.fill(text.prerequisite, { state: prerequisite.state === 'satisfied' ? text.met : prerequisite.state === 'unknown' ? text.unknown : text.notMet, label: prerequisite.label })}
                    </Typography>
                    {prerequisite.resolution && <Typography variant='caption' color='text.secondary'>{prerequisite.resolution}</Typography>}
                </Box>
            ))}
        </>
    );
};

const ActivityLogEvidence = ({ activity, evaluatedAt }: { activity: Activity; evaluatedAt?: Date }) => {
    const { drawer: text } = useTranslation(todayText);
    const mail = useMailCollectionText();
    const format = useMessageFormat();
    if (activity.kind === 'instance-cap') return <InstanceCapLogEvidence activity={activity} />;
    if (activity.mailCollection) return mail.evidence(activity.mailCollection, evaluatedAt).map(line => <Typography key={line} variant='body2'>{line}</Typography>);
    return activity.evidence.map(evidence => (
        <Box key={`${evidence.source}-${evidence.detail}`}>
            <Typography variant='body2'>
                {format.fill(text.source, { source: evidence.source, type: evidence.factType })}{evidence.isFixture ? text.fixtureFlag : ''}{evidence.isStale ? text.staleFlag : ''}
            </Typography>
            <Typography variant='caption' color='text.secondary'>
                {evidence.observedAt
                    ? format.fill(text.observed, { detail: evidence.detail, time: format.dateTime(evidence.observedAt), relative: formatRelative(evidence.observedAt, undefined, format.locale) })
                    : format.fill(text.noObservationTime, { detail: evidence.detail })}
            </Typography>
            {evidence.link && (
                <Typography variant='caption' component='div'>
                    <Link href={evidence.link} target='_blank' rel='noopener noreferrer'>{text.sourceLink}</Link>
                </Typography>
            )}
        </Box>
    ));
};

const InstanceCapLogEvidence = ({ activity }: { activity: Activity }) => {
    const { drawer: text } = useTranslation(todayText);
    const cap = useInstanceCapText();
    const format = useMessageFormat();
    const source = activity.instanceCap?.logSource ? cap.source(activity.instanceCap.logSource) : cap.text.noLog;
    return <>{activity.evidence.map(evidence => {
        const type = evidence.factType === 'manual' ? cap.text.manual : evidence.factType === 'fixture' ? cap.text.fixture : cap.text.estimated;
        return <Typography key={evidence.source} variant='caption' color='text.secondary'>
            {format.fill(text.source, { source, type })}{evidence.isFixture ? text.fixtureFlag : ''}{evidence.isStale ? text.staleFlag : ''}
            {evidence.observedAt && ` · ${format.instant(evidence.observedAt)}`}
        </Typography>;
    })}</>;
};
