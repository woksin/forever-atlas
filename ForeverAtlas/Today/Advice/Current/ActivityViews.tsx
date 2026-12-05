// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Box, Button, Chip, Divider, Drawer, Link, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Activity, Gold, Plan, confidenceLabels, eligibilityLabels, kindLabels, placedLabels, riskLabel } from './adviceTypes';
import { ActivityActions } from '../../Actions/ActivityActions';
import { Money, NoteList, Panel, formatSignedCopper } from '../../../Design/Planning';
import { formatRelative } from '../../../Design/format';

/** A gold range is always shown as low to high with its middle, never as one confident number. */
export const GoldRangeText = ({ gold, unknownReason }: { gold: Gold | undefined; unknownReason?: string }) => gold
    ? (
        <Box component='span' title={gold.basis}>
            {gold.lowCopper === gold.highCopper
                ? <>{formatSignedCopper(gold.midCopper)} <Typography component='span' variant='caption' color='text.secondary'>point estimate</Typography></>
                : <>{formatSignedCopper(gold.lowCopper)} to {formatSignedCopper(gold.highCopper)} <Typography component='span' variant='caption' color='text.secondary'>middle {formatSignedCopper(gold.midCopper)}</Typography></>}
        </Box>
    )
    : <Box component='span' title={unknownReason}>Unknown</Box>;

export const EligibilityChip = ({ eligibility }: { eligibility: string }) => {
    const entry = eligibilityLabels[eligibility] ?? eligibilityLabels.blocked;
    return <Chip size='small' variant='outlined' color={entry.color} label={entry.label} />;
};

export const ActivityChips = ({ activity }: { activity: Activity }) => (
    <Box sx={{ display: 'flex', gap: 0.75, flexWrap: 'wrap' }}>
        <EligibilityChip eligibility={activity.eligibility} />
        <Chip size='small' variant='outlined' label={confidenceLabels[activity.confidence] ?? activity.confidence} />
        {activity.contentAffectedBy.length > 0 && <Chip size='small' variant='outlined' color='warning' label='Affected by content change' title='A verified upcoming or recently effective content fact touches this action. See its evidence.' />}
        {activity.hasStaleInputs && <Chip size='small' variant='outlined' color='warning' label='Stale input' />}
        {activity.evidence.some(evidence => evidence.isFixture) && <Chip size='small' variant='outlined' color='warning' label='Fixture data' />}
        {activity.onFrontier && <Chip size='small' variant='outlined' color='info' label='Best trade-off' title='No other eligible activity is at least as good on gold per hour, progress, risk and time, and better on one.' />}
        {activity.isBookmarked && <Chip size='small' color='primary' label='Bookmarked' />}
        {activity.inPlan && <Chip size='small' variant='outlined' color='primary' label='In session plan' />}
        {activity.supersededByKey && <Chip size='small' variant='outlined' label='Same outcome as a higher-ranked action' />}
    </Box>
);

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
export const HeroAction = ({ activity, comparison, onEvidence }: HeroProps) => (
    <Paper variant='outlined' sx={{ p: 2.5, borderColor: 'primary.main' }} component='section' aria-label='Next action'>
        <Typography variant='overline' color='primary'>Next action</Typography>
        <Typography variant='h5' component='h2' sx={{ mb: 1 }}>{activity.title}</Typography>
        <ActivityChips activity={activity} />
        <Box sx={{ display: 'flex', gap: 3, flexWrap: 'wrap', my: 2 }}>
            <Fact label='Expected outcome'><GoldRangeText gold={activity.gold} unknownReason={activity.goldUnknownReason} /></Fact>
            <Fact label='Time'>{activity.minutes} min</Fact>
            <Fact label='Risk'><span title={activity.riskReason}>{riskLabel(activity.risk)}</span></Fact>
            {activity.costCopper > 0 && <Fact label='Cash needed first'><Money copper={activity.costCopper} /></Fact>}
        </Box>
        <Typography variant='body2'><strong>Why:</strong> {activity.why}</Typography>
        {activity.gold ? <Typography variant='body2' color='text.secondary'>{activity.gold.basis}</Typography> : <Typography variant='body2' color='text.secondary'>{activity.goldUnknownReason}</Typography>}
        <Typography variant='body2' color='text.secondary'>Risk: {activity.riskReason}</Typography>
        {comparison.map(line => <Typography key={line} variant='body2' color='text.secondary'>{line}</Typography>)}
        <Box sx={{ display: 'flex', gap: 1, mt: 1.5, flexWrap: 'wrap' }}>
            {activity.link && <Button variant='contained' size='small' component={RouterLink} to={activity.link}>Open in {activity.module}</Button>}
            <Button variant='outlined' size='small' onClick={onEvidence}>Evidence and actions</Button>
        </Box>
    </Paper>
);

/** The ranked list. Blocked and verify-first rows stay visible with their state instead of disappearing. */
export const ActivityTable = ({ activities, onSelect }: { activities: Activity[]; onSelect: (key: string) => void }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Ranked actions'>
            <TableHead>
                <TableRow>
                    <TableCell>#</TableCell>
                    <TableCell>Action</TableCell>
                    <TableCell>Kind</TableCell>
                    <TableCell>Expected outcome</TableCell>
                    <TableCell align='right'>Time</TableCell>
                    <TableCell>Risk</TableCell>
                    <TableCell align='right'>Score</TableCell>
                    <TableCell />
                </TableRow>
            </TableHead>
            <TableBody>
                {activities.map(activity => (
                    <TableRow key={activity.key} hover>
                        <TableCell>{activity.rank}</TableCell>
                        <TableCell>
                            <Typography variant='body2' sx={{ mb: 0.5 }}>{activity.title}</Typography>
                            <ActivityChips activity={activity} />
                        </TableCell>
                        <TableCell>{kindLabels[activity.kind] ?? activity.kind}</TableCell>
                        <TableCell><GoldRangeText gold={activity.gold} unknownReason={activity.goldUnknownReason} /></TableCell>
                        <TableCell align='right'>{activity.minutes} min</TableCell>
                        <TableCell>{riskLabel(activity.risk)}</TableCell>
                        <TableCell align='right'>{activity.eligibility === 'blocked' ? '—' : activity.score.toFixed(2)}</TableCell>
                        <TableCell align='right'><Button size='small' onClick={() => onSelect(activity.key)}>Evidence</Button></TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

/** The steps chosen for the time budget, with a fallback per step and what has to be verified first. */
export const SessionPlanPanel = ({ plan }: { plan: Plan }) => (
    <Panel
        title={`Session plan: ${plan.plannedMinutes} of ${plan.availableMinutes} minutes`}
        aside={<Chip size='small' variant='outlined' label={plan.method === 'exact' ? 'Exact selection' : 'Greedy selection (many candidates)'} />}
    >
        {plan.steps.length === 0
            ? <Typography variant='body2' color='text.secondary'>Nothing that can be done now fits the time budget. The list below shows what is blocked or needs verifying.</Typography>
            : (
                <Table size='small' aria-label='Session plan'>
                    <TableHead>
                        <TableRow>
                            <TableCell>Start</TableCell>
                            <TableCell>Step</TableCell>
                            <TableCell>Expected outcome</TableCell>
                            <TableCell>Placed</TableCell>
                            <TableCell>If it falls through</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {plan.steps.map(step => (
                            <TableRow key={step.key}>
                                <TableCell>+{step.startMinute} min</TableCell>
                                <TableCell>{step.title} <Typography component='span' variant='caption' color='text.secondary'>({step.minutes} min)</Typography></TableCell>
                                <TableCell><GoldRangeText gold={step.gold} unknownReason='No return estimate for this step.' /></TableCell>
                                <TableCell>{placedLabels[step.placedBecause] ?? step.placedBecause}</TableCell>
                                <TableCell>{step.fallbackTitle ?? 'No alternative fits this slot'}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            )}
        {plan.steps.length > 0 && (
            <Typography variant='body2' color='text.secondary' sx={{ mt: 1 }}>
                {plan.midCopper == null
                    ? 'No step has a return estimate, so the plan has no gold total.'
                    : `Sum of the step ranges: ${formatSignedCopper(plan.lowCopper ?? 0)} to ${formatSignedCopper(plan.highCopper ?? 0)}, middle ${formatSignedCopper(plan.midCopper)}. This is a sum of estimates, not a probability interval.`}
                {plan.stepsWithoutEstimate > 0 && ` ${plan.stepsWithoutEstimate} step(s) have no estimate and are not in the sum.`}
            </Typography>
        )}
        <NoteList title='Verify first' notes={plan.verifyFirst} severity='warning' />
        <NoteList title='Plan notes' notes={plan.notes} severity='info' />
    </Panel>
);

export interface EvidenceDrawerProps {
    workspaceId: Guid;
    activity: Activity | undefined;
    evaluatedAt: Date | undefined;
    modelVersion: string;
    onClose: () => void;
    onChanged: () => void;
}

/** Everything a suggestion rests on: prerequisites, score terms, sources with timestamps, assumptions and the actions. */
export const EvidenceDrawer = ({ workspaceId, activity, evaluatedAt, modelVersion, onClose, onChanged }: EvidenceDrawerProps) => (
    <Drawer anchor='right' open={!!activity} onClose={onClose} slotProps={{ paper: { 'aria-labelledby': 'evidence-drawer-title', sx: { width: { xs: '100%', sm: 520 }, p: 2.5 } } as object }}>
        {activity && (
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 1, alignItems: 'flex-start' }}>
                    <Typography id='evidence-drawer-title' variant='h6' component='h2'>{activity.title}</Typography>
                    <Button size='small' onClick={onClose}>Close</Button>
                </Box>
                <ActivityChips activity={activity} />
                <Typography variant='body2'>{activity.why}</Typography>
                <Typography variant='caption' color='text.secondary'>
                    Reason code {activity.reasonCode} · model {modelVersion} · computed {formatRelative(evaluatedAt)} · from {activity.module}
                </Typography>

                <Divider />
                <Typography variant='subtitle2'>Outcome, time and risk</Typography>
                <Typography variant='body2'>Expected outcome: <GoldRangeText gold={activity.gold} unknownReason={activity.goldUnknownReason} /></Typography>
                <Typography variant='body2' color='text.secondary'>{activity.gold?.basis ?? activity.goldUnknownReason}</Typography>
                <Typography variant='body2'>Time: {activity.minutes} min · Risk: {riskLabel(activity.risk)} ({activity.riskReason})</Typography>
                {activity.costCopper > 0 && <Typography variant='body2'>Cash needed first: {formatSignedCopper(activity.costCopper)}</Typography>}
                {activity.deadline && <Typography variant='body2'>Deadline: {new Date(activity.deadline).toLocaleString()}</Typography>}

                {activity.prerequisites.length > 0 && (
                    <>
                        <Divider />
                        <Typography variant='subtitle2'>Prerequisites</Typography>
                        {activity.prerequisites.map(prerequisite => (
                            <Box key={prerequisite.label}>
                                <Typography variant='body2'>
                                    {prerequisite.state === 'satisfied' ? 'Met' : prerequisite.state === 'unknown' ? 'Unknown' : 'Not met'}: {prerequisite.label}
                                </Typography>
                                {prerequisite.resolution && <Typography variant='caption' color='text.secondary'>{prerequisite.resolution}</Typography>}
                            </Box>
                        ))}
                    </>
                )}

                <Divider />
                <Typography variant='subtitle2'>Score {activity.score.toFixed(2)}</Typography>
                <Table size='small' aria-label='Score terms'>
                    <TableHead>
                        <TableRow>
                            <TableCell>Term</TableCell>
                            <TableCell align='right'>Raw per hour</TableCell>
                            <TableCell align='right'>Rank 0 to 1</TableCell>
                            <TableCell align='right'>Weight</TableCell>
                            <TableCell align='right'>Adds</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {activity.components.map(component => (
                            <TableRow key={component.name}>
                                <TableCell>{component.name}{component.note ? ` (${component.note})` : ''}</TableCell>
                                <TableCell align='right'>
                                    {component.rawPerHour == null ? '—' : component.name === 'gold-per-hour' ? formatSignedCopper(Math.round(component.rawPerHour)) : component.rawPerHour.toFixed(1)}
                                </TableCell>
                                <TableCell align='right'>{component.normalized.toFixed(2)}</TableCell>
                                <TableCell align='right'>{component.weight.toFixed(2)}</TableCell>
                                <TableCell align='right'>{component.contribution.toFixed(2)}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
                <Typography variant='caption' color='text.secondary'>
                    Gold per hour is risk-adjusted: the low end plus a share of the way to the middle that depends on how well the inputs are known; stale inputs count at the low end only.
                </Typography>

                <Divider />
                <Typography variant='subtitle2'>Sources</Typography>
                {activity.evidence.map(evidence => (
                    <Box key={`${evidence.source}-${evidence.detail}`}>
                        <Typography variant='body2'>
                            {evidence.source} · {evidence.factType}{evidence.isFixture ? ' · fixture' : ''}{evidence.isStale ? ' · stale' : ''}
                        </Typography>
                        <Typography variant='caption' color='text.secondary'>
                            {evidence.detail} {evidence.observedAt ? `Observed ${new Date(evidence.observedAt).toLocaleString()} (${formatRelative(evidence.observedAt)}).` : 'No observation time.'}
                        </Typography>
                        {evidence.link && (
                            <Typography variant='caption' component='div'>
                                <Link href={evidence.link} target='_blank' rel='noopener noreferrer'>Source link</Link>
                            </Typography>
                        )}
                    </Box>
                ))}
                {activity.contentAffectedBy.map(affect => (
                    <Typography key={affect.factId} variant='caption' color='text.secondary' component='div'>
                        Content change{affect.isFixture ? ' (fixture)' : ''}: effective {new Date(affect.effectiveAt).toLocaleString()} local.
                    </Typography>
                ))}
                <NoteList title='Assumptions' notes={activity.assumptions} severity='info' />

                <Divider />
                <Typography variant='subtitle2'>Actions</Typography>
                <ActivityActions workspaceId={workspaceId} activityKey={activity.key} occurrenceKey={activity.occurrenceKey} isBookmarked={activity.isBookmarked} onChanged={onChanged} />
                {activity.link && <Button size='small' variant='outlined' component={RouterLink} to={activity.link} sx={{ alignSelf: 'flex-start' }}>Open in {activity.module}</Button>}
            </Box>
        )}
    </Drawer>
);
