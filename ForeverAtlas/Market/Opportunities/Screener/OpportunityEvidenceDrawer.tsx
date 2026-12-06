// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Drawer, Stack, Typography } from '@mui/material';
import { useEffect, useId, useState } from 'react';
import type { ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { GenericOpportunitiesInMarket, type OpportunityCalibration, type OpportunityCandidate } from '../Candidates/Candidates';
import type { PersonalOpportunity } from '../Ranking/Ranking';
import type { DemandWindow } from '../Demand/Demand';
import { opportunitiesText } from '../opportunitiesText';
import { AdoptPlanForm } from '../Plans/Adopting/AdoptPlanForm';
import { PlanActions } from '../Plans/PlanActions';
import { PlansInWorkspace } from '../Plans/Plans';
import { useOpportunityFormat } from './useOpportunityFormat';

const closePath = '/market?tab=opportunities';

const DemandEvidence = ({ windows = [] }: { windows?: DemandWindow[] }) => {
    const { demand } = useTranslation(opportunitiesText);
    const { format, label, percent } = useOpportunityFormat();
    const [now, setNow] = useState(() => Date.now());
    const current = windows.filter(window => new Date(window.endsAt).getTime() > now);
    const nextExpiry = Math.min(...current.map(window => new Date(window.endsAt).getTime()));
    useEffect(() => {
        if (!Number.isFinite(nextExpiry)) return;
        const timer = window.setTimeout(() => setNow(Date.now()), Math.min(2_147_483_647, Math.max(0, nextExpiry - Date.now())));
        return () => window.clearTimeout(timer);
    }, [nextExpiry, now]);

    if (current.length === 0) return null;
    const range = (start: Date, end: Date) => format.fill(demand.range, { start: format.instant(start), end: format.instant(end) });
    return <Stack component='section' spacing={1}>
        <Typography variant='h4'>{demand.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{demand.disclaimer}</Typography>
        <Stack component='ul' spacing={1} sx={{ m: 0, pl: 2 }}>
            {current.map(link => <Box component='li' key={`${link.kind}:${link.eventId}:${new Date(link.eventAt).toISOString()}`}>
                <Typography variant='body2' fontWeight='bold'>
                    {format.fill(demand.event, { kind: label(demand.kinds, link.kind), name: link.label })}
                </Typography>
                <Typography variant='body2'>
                    {format.fill(demand.confidence, { confidence: label(demand.confidences, link.confidence), basis: label(demand.bases, link.basis) })}
                </Typography>
                <Typography variant='body2'>{range(link.startsAt, link.endsAt)}</Typography>
                {link.catalogSource && <Typography variant='body2'>{format.fill(demand.catalog, { source: link.catalogSource })}</Typography>}
                {link.knownAt && <Typography variant='body2'>{format.fill(demand.known, { at: format.instant(link.knownAt) })}</Typography>}
                {link.publishedAt && <Typography variant='body2'>{format.fill(demand.published, { at: format.instant(link.publishedAt) })}</Typography>}
                {link.eventGameBuild && <Typography variant='body2'>{format.fill(demand.build, { build: link.eventGameBuild })}</Typography>}
                {link.askMovement && <Typography variant='body2'>{format.fill(demand.movement, {
                    basis: label(demand.bases, link.askMovement.basis), confidence: label(demand.confidences, link.askMovement.confidence),
                    change: percent(link.askMovement.changePercent), before: format.number(link.askMovement.beforeDays),
                    after: format.number(link.askMovement.afterDays), window: range(link.askMovement.startsAt, link.askMovement.endsAt),
                })}</Typography>}
            </Box>)}
        </Stack>
    </Stack>;
};

const CalibrationEvidence = ({ calibration }: { calibration: OpportunityCalibration }) => {
    const text = useTranslation(opportunitiesText);
    const { format, label } = useOpportunityFormat();
    const score = calibration.scorecard;
    const metric = (value?: number | null) => value == null ? text.unknown : format.number(value, 2);

    return <Box component='section'>
        <Typography variant='h4'>{text.calibrationTitle}</Typography>
        <Typography variant='body2'>{label(text.calibrationStatuses, calibration.status)}</Typography>
        {score && <Stack spacing={0.5} sx={{ mt: 1 }}>
            <Typography variant='body2'>{format.fill(text.calibrationCutoffs, {
                paired: format.number(score.paired), total: format.number(score.cutoffs), minimum: format.number(calibration.minimumPairedCutoffs),
            })}</Typography>
            <Typography variant='body2'>{format.fill(text.calibrationSkipped, {
                warming: format.number(score.warmingUp), unfilled: format.number(score.unfilled), missing: format.number(score.missingRealized),
            })}</Typography>
            <Typography variant='body2'>{format.fill(text.calibrationRefillError, {
                baseline: metric(score.refillV1Mae), replay: metric(score.refillReplayMae),
            })}</Typography>
            <Typography variant='body2'>{format.fill(text.calibrationSellError, {
                baseline: metric(score.sellThroughV1Mae), replay: metric(score.sellThroughReplayMae),
            })}</Typography>
            <Typography variant='body2'>{score.improves ? text.calibrationImproves : text.calibrationNoImprovement}</Typography>
        </Stack>}
    </Box>;
};

const CandidateEvidence = ({ row, children, allowAdoption = false }: { row: OpportunityCandidate; children?: ReactNode; allowAdoption?: boolean }) => {
    const text = useTranslation(opportunitiesText);
    const { ask, copper, itemLabel, label, format, percent } = useOpportunityFormat();
    const evidence = row.evidence;
    const acquisition = row.acquisition;
    const [expired, setExpired] = useState(false);
    useEffect(() => {
        if (row.isFixture) return;
        const remaining = new Date(evidence.validUntil).getTime() - Date.now();
        const timer = window.setTimeout(() => setExpired(true), Math.max(0, remaining));
        return () => window.clearTimeout(timer);
    }, [evidence.validUntil, row.isFixture]);

    if (expired) return <Alert severity='warning'>{text.reasons.ExpiredEvidence}</Alert>;

    const details: [string, string][] = [
        [text.strategy, label(text.strategies, row.strategy)],
        [text.status, label(text.statuses, row.status)],
        [text.coverage, label(text.coverages, evidence.coverage)],
        [text.ask, ask(row.observedAsk)],
        [text.median, copper(row.summaryMedianCopper)],
        [text.reference, copper(row.referenceCopper)],
        [text.discount, percent(row.discountPercent)],
        [text.buyout, copper(acquisition?.buyoutCopper)],
        [text.depth, acquisition ? format.number(acquisition.units) : text.unknown],
        [text.tiers, acquisition?.prefixTiers == null ? text.unknown : format.number(acquisition.prefixTiers)],
        [text.average, ask(acquisition?.averageAsk)],
        [text.marginal, ask(acquisition?.marginalAsk)],
        [text.nextAsk, ask(acquisition?.nextAsk)],
        [text.gap, percent(acquisition?.gapPercent)],
        [text.referencePremium, percent(acquisition?.referencePremiumPercent)],
        [text.refill, row.refillUnitsPerHour == null ? text.unknown : format.number(row.refillUnitsPerHour, 2)],
        [text.observations, format.number(row.observationCount)],
        [text.market, row.marketKey],
        [text.build, evidence.gameBuild === 'unknown' ? text.unknown : evidence.gameBuild],
        [text.sources, evidence.sources.join(', ')],
        [row.isFixture ? text.replay : text.observed, format.instant(evidence.observedAt)],
        [text.retrieved, format.instant(evidence.retrievedAt)],
        [text.oldest, format.instant(evidence.oldestObservedAt)],
        [text.evaluated, format.instant(row.evaluatedAt)],
        [text.expiry, format.instant(evidence.validUntil)],
        [text.model, row.modelVersion],
        [text.rights, evidence.aiDisclosurePermitted ? text.rightsAllowed : text.rightsBlocked],
    ];

    return <Stack spacing={2}>
        <Typography variant='h3'>{itemLabel(row)}</Typography>
        {row.isFixture && <Alert severity='warning'>{text.fixture}</Alert>}
        <Alert severity='info'>{label(text.reasons, row.reason)}</Alert>
        {row.warmingUp && <Typography variant='body2' color='text.secondary'>{text.warming}</Typography>}
        {acquisition && <Typography variant='body2'>{text.assumptions}</Typography>}
        <Box component='dl' sx={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) minmax(0, 1fr)', gap: '0.5rem 1rem', m: 0 }}>
            {details.map(([term, value]) => <Box component='div' key={term} sx={{ display: 'contents' }}>
                <Typography component='dt' variant='body2' color='text.secondary'>{term}</Typography>
                <Typography component='dd' variant='body2' sx={{ m: 0, overflowWrap: 'anywhere', fontVariantNumeric: 'tabular-nums' }}>{value}</Typography>
            </Box>)}
        </Box>
        <Box component='details'>
            <Typography component='summary' variant='body2'>{text.snapshotIds}</Typography>
            <Typography component='ul' variant='body2' sx={{ overflowWrap: 'anywhere' }}>
                {evidence.snapshotIds.map(id => <li key={id}>{id}</li>)}
            </Typography>
        </Box>
        {children}
        {allowAdoption && !row.isFixture && <AdoptPlanForm row={row} />}
        <DemandEvidence windows={evidence.demandWindows} />
        {row.itemNumber != null && <Button component={Link} to={`/market/items/${row.itemNumber}`}>{text.openItem}</Button>}
        {row.calibration && <CalibrationEvidence calibration={row.calibration} />}
    </Stack>;
};

const PersonalEvidence = ({ row, stale }: { row: PersonalOpportunity; stale: boolean }) => {
    const text = useTranslation(opportunitiesText);
    const personal = text.personal;
    const { copper, format, label, percent } = useOpportunityFormat();
    const scenarios = row.scenarios;
    const detail: [string, string][] = [
        [text.strategy, label(personal.strategies, row.strategy)],
        [personal.gates.Character, row.characterName ?? text.unknown],
        [text.status, label(personal.statuses, row.status)],
        [personal.portfolio, stale ? text.statuses.Stale : row.selection != null ? format.fill(personal.selected, { number: row.selection }) :
            label(personal.exclusions, row.exclusion)],
        [personal.manualPurchase, label(personal.statuses, row.manualPurchase)],
        [personal.acquisition, copper(row.acquisitionCopper)],
        [personal.required, copper(row.requiredCopper)],
        [personal.economic, copper(row.economicCostCopper)],
        [personal.competitorDepth, row.competitorUnits == null ? text.unknown : format.number(row.competitorUnits)],
        [personal.marketShare, percent(row.marketSharePercent)],
        [personal.cashRecovery, row.cashRecoveryHours == null ? text.unknown : format.number(row.cashRecoveryHours)],
        [personal.activeTime, row.activeHours == null ? text.unknown : format.number(row.activeHours)],
        [personal.retention, row.rights.retention ? personal.allowed : personal.denied],
        [personal.export, row.rights.export ? personal.allowed : personal.denied],
        [personal.ai, row.rights.aiDisclosure ? personal.allowed : personal.denied],
    ];
    if (scenarios) detail.push(
        [personal.input, label(personal.inputs, scenarios.inputSource)],
        [personal.horizon, format.number(scenarios.horizonHours)],
        [personal.target, copper(scenarios.targetCopper)],
        [personal.fallback, copper(scenarios.fallbackCopper)],
        [personal.auctionFee, percent(scenarios.feeBasisPoints / 100)],
        [personal.lost, copper(scenarios.lostDepositCopper)],
        [personal.openDeposit, copper(scenarios.openDepositCopper)],
        [personal.breakEven, copper(scenarios.breakEvenCopper)],
        [personal.minimumTarget, scenarios.minimumTargetUnits == null ? text.unknown : format.number(scenarios.minimumTargetUnits)],
        [personal.worstLoss, copper(scenarios.worstLossCopper)],
        [personal.roi, percent(scenarios.baseRoiPercent)],
    );

    return <Stack spacing={2}>
        <Typography variant='h3'>{personal.title}</Typography>
        {row.reason && <Alert severity='info'>{label({ ...text.reasons, ...personal.reasons }, row.reason)}</Alert>}
        <Box component='dl' sx={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) minmax(0, 1fr)', gap: 1, m: 0 }}>
            {detail.map(([term, value]) => <Box component='div' key={term} sx={{ display: 'contents' }}>
                <Typography component='dt' variant='body2' color='text.secondary'>{term}</Typography>
                <Typography component='dd' variant='body2' sx={{ m: 0, overflowWrap: 'anywhere' }}>{value}</Typography>
            </Box>)}
        </Box>
        {!!row.gates.length && <Box component='section'>
            <Typography variant='h4'>{personal.gateFindings}</Typography>
            <ul>{row.gates.map(gate => <li key={`${gate.gate}/${gate.itemId ?? ''}`}>
                {label(personal.gates, gate.gate)}: {label(personal.statuses, gate.status)}
                {gate.itemId != null && ` · ${format.fill(text.itemNumber, { id: gate.itemId })}`}
            </li>)}</ul>
        </Box>}
        {scenarios ? <Box component='section'>
            <Typography variant='h4'>{personal.scenarios}</Typography>
            <Typography variant='body2'>{personal.sensitivity} {label(personal.inputs, scenarios.inputSource)}</Typography>
            <Stack component='ul' spacing={1} sx={{ pl: 3 }}>{scenarios.outcomes.map(outcome => <Box component='li' key={outcome.kind}>
                <Typography fontWeight='bold'>{label(personal.outcomes, outcome.kind)}</Typography>
                <Typography variant='body2'>{personal.targetSold}: {format.number(outcome.targetUnits)}</Typography>
                <Typography variant='body2'>{personal.cashDelta}: {copper(outcome.cashDeltaCopper)} · {personal.residual}: {copper(outcome.residualCopper)}</Typography>
                <Typography variant='body2'>{personal.gain}: {copper(outcome.economicGainCopper)}</Typography>
            </Box>)}</Stack>
        </Box> : <Typography variant='body2'>{personal.noScenarios}</Typography>}
    </Stack>;
};

export const OpportunityEvidenceDrawer = ({ workspaceId, marketKey, candidateId, expectedVersion, personalResult, portfolioStale = false, onClose }: {
    workspaceId: Guid;
    marketKey: string;
    candidateId: string;
    expectedVersion?: string;
    personalResult?: PersonalOpportunity;
    portfolioStale?: boolean;
    onClose?: () => void;
}) => {
    const text = useTranslation(opportunitiesText);
    const { label } = useOpportunityFormat();
    const titleId = useId();
    const navigate = useNavigate();
    const close = onClose ?? (() => navigate(closePath));
    const request = { workspaceId, marketKey, candidateId, expectedVersion, page: 0 };
    const [result, refresh] = GenericOpportunitiesInMarket.when(!personalResult).use(personalResult ? undefined : request);
    const [plans] = PlansInWorkspace.use({ workspaceId });
    const plan = plans.data?.find(entry => entry.candidateKey === candidateId && entry.scenario.marketKey === marketKey);
    const row = result.data?.rows?.[0];
    const reason = result.data?.reason;

    return <Drawer anchor='right' open onClose={close} slotProps={{ paper: { role: 'dialog', 'aria-labelledby': titleId,
        'aria-modal': true, sx: { width: { xs: '100%', sm: 480 }, maxWidth: '100%', p: 2 } } }}>
        <Stack spacing={2}>
            <Stack direction='row' justifyContent='space-between' alignItems='center'>
                <Typography variant='h2' id={titleId}>{text.evidence}</Typography>
                <Button onClick={close} autoFocus>{text.close}</Button>
            </Stack>
            {personalResult ? <CandidateEvidence key={`${personalResult.id}:${personalResult.candidate.version}`} row={personalResult.candidate}>
                <PersonalEvidence row={personalResult} stale={portfolioStale} />
            </CandidateEvidence> : <QueryState {...result}>
                {reason && <Alert severity='warning'>{label(text.reasons, reason)}</Alert>}
                {reason === 'RefreshBusy' && <Button disabled={result.isPerforming} onClick={() => refresh(request)}>{text.refresh}</Button>}
                {row && <CandidateEvidence key={`${row.id}:${row.version}`} row={row} allowAdoption={plans.hasData && !plan} />}
            </QueryState>}
            {plan && <PlanActions key={String(plan.id)} workspaceId={workspaceId} plan={plan}
                stale={plan.evidenceExpired || new Date(plan.validUntil).getTime() <= Date.now()} />}
        </Stack>
    </Drawer>;
};
