// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import type { OpportunityCalibration } from '../Backtesting/FixtureReplay';
import { GenericOpportunitiesInMarket, type OpportunityCandidate } from '../Candidates/Candidates';
import type { PersonalOpportunity } from '../Ranking/Ranking';
import type { DemandWindow } from '../Demand/Demand';
import { opportunitiesText } from '../opportunitiesText';
import { AdoptPlanForm } from '../Plans/Adopting/AdoptPlanForm';
import { PlanActions } from '../Plans/PlanActions';
import { PlansInWorkspace } from '../Plans/Plans';
import { useOpportunityFormat } from './useOpportunityFormat';
import '../opportunities.css';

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
    return <section className='opportunities-stack'>
        <h4 className='opportunities-heading opportunities-heading--4'>{demand.title}</h4>
        <p className='opportunities-text opportunities-muted'>{demand.disclaimer}</p>
        <ul className='opportunities-list opportunities-list--tight'>
            {current.map(link => <li key={`${link.kind}:${link.eventId}:${new Date(link.eventAt).toISOString()}`}>
                <p className='opportunities-text opportunities-strong'>
                    {format.fill(demand.event, { kind: label(demand.kinds, link.kind), name: link.label })}
                </p>
                <p className='opportunities-text'>
                    {format.fill(demand.confidence, { confidence: label(demand.confidences, link.confidence), basis: label(demand.bases, link.basis) })}
                </p>
                <p className='opportunities-text'>{range(link.startsAt, link.endsAt)}</p>
                {link.catalogSource && <p className='opportunities-text'>{format.fill(demand.catalog, { source: link.catalogSource })}</p>}
                {link.knownAt && <p className='opportunities-text'>{format.fill(demand.known, { at: format.instant(link.knownAt) })}</p>}
                {link.publishedAt && <p className='opportunities-text'>{format.fill(demand.published, { at: format.instant(link.publishedAt) })}</p>}
                {link.eventGameBuild && <p className='opportunities-text'>{format.fill(demand.build, { build: link.eventGameBuild })}</p>}
                {link.askMovement && <p className='opportunities-text'>{format.fill(demand.movement, {
                    basis: label(demand.bases, link.askMovement.basis), confidence: label(demand.confidences, link.askMovement.confidence),
                    change: percent(link.askMovement.changePercent), before: format.number(link.askMovement.beforeDays),
                    after: format.number(link.askMovement.afterDays), window: range(link.askMovement.startsAt, link.askMovement.endsAt),
                })}</p>}
            </li>)}
        </ul>
    </section>;
};

const CalibrationEvidence = ({ calibration }: { calibration: OpportunityCalibration }) => {
    const text = useTranslation(opportunitiesText);
    const { format, label } = useOpportunityFormat();
    const score = calibration.scorecard;
    const metric = (value?: number | null) => value == null ? text.unknown : format.number(value, 2);

    return <section>
        <h4 className='opportunities-heading opportunities-heading--4'>{text.calibrationTitle}</h4>
        <p className='opportunities-text'>{label(text.calibrationStatuses, calibration.status)}</p>
        {score && <div className='opportunities-stack opportunities-stack--tight'>
            <p className='opportunities-text'>{format.fill(text.calibrationCutoffs, {
                paired: format.number(score.paired), total: format.number(score.cutoffs), minimum: format.number(calibration.minimumPairedCutoffs),
            })}</p>
            <p className='opportunities-text'>{format.fill(text.calibrationSkipped, {
                warming: format.number(score.warmingUp), unfilled: format.number(score.unfilled), missing: format.number(score.missingRealized),
            })}</p>
            <p className='opportunities-text'>{format.fill(text.calibrationRefillError, {
                baseline: metric(score.refillV1Mae), replay: metric(score.refillReplayMae),
            })}</p>
            <p className='opportunities-text'>{format.fill(text.calibrationSellError, {
                baseline: metric(score.sellThroughV1Mae), replay: metric(score.sellThroughReplayMae),
            })}</p>
            <p className='opportunities-text'>{score.improves ? text.calibrationImproves : text.calibrationNoImprovement}</p>
        </div>}
    </section>;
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

    if (expired) return <div role='alert'><Message severity='warn' text={text.reasons.ExpiredEvidence} live={false} /></div>;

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

    return <div className='opportunities-stack opportunities-stack--loose'>
        <h3 className='opportunities-heading opportunities-heading--3'>{itemLabel(row)}</h3>
        {row.isFixture && <div role='alert'><Message severity='warn' text={text.fixture} live={false} /></div>}
        <div role='alert'><Message severity='info' text={label(text.reasons, row.reason)} live={false} /></div>
        {row.warmingUp && <p className='opportunities-text opportunities-muted'>{text.warming}</p>}
        {acquisition && <p className='opportunities-text'>{text.assumptions}</p>}
        <dl className='opportunities-pairs'>
            {details.map(([term, value]) => <div key={term}>
                <dt>{term}</dt>
                <dd>{value}</dd>
            </div>)}
        </dl>
        <details className='opportunities-details'>
            <summary>{text.snapshotIds}</summary>
            <ul>
                {evidence.snapshotIds.map(id => <li key={id}>{id}</li>)}
            </ul>
        </details>
        {children}
        {allowAdoption && !row.isFixture && <AdoptPlanForm row={row} />}
        <DemandEvidence windows={evidence.demandWindows} />
        {row.itemNumber != null && <Link to={`/market/items/${row.itemNumber}`}>{text.openItem}</Link>}
        {row.calibration && <CalibrationEvidence calibration={row.calibration} />}
    </div>;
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

    return <div className='opportunities-stack opportunities-stack--loose'>
        <h3 className='opportunities-heading opportunities-heading--3'>{personal.title}</h3>
        {row.reason && <div role='alert'><Message severity='info' text={label({ ...text.reasons, ...personal.reasons }, row.reason)} live={false} /></div>}
        <dl className='opportunities-pairs'>
            {detail.map(([term, value]) => <div key={term}>
                <dt>{term}</dt>
                <dd>{value}</dd>
            </div>)}
        </dl>
        {!!row.gates.length && <section>
            <h4 className='opportunities-heading opportunities-heading--4'>{personal.gateFindings}</h4>
            <ul>{row.gates.map(gate => <li key={`${gate.gate}/${gate.itemId ?? ''}`}>
                {label(personal.gates, gate.gate)}: {label(personal.statuses, gate.status)}
                {gate.itemId != null && ` · ${format.fill(text.itemNumber, { id: gate.itemId })}`}
            </li>)}</ul>
        </section>}
        {scenarios ? <section>
            <h4 className='opportunities-heading opportunities-heading--4'>{personal.scenarios}</h4>
            <p className='opportunities-text'>{personal.sensitivity} {label(personal.inputs, scenarios.inputSource)}</p>
            <ul className='opportunities-list opportunities-list--tight'>{scenarios.outcomes.map(outcome => <li key={outcome.kind}>
                <p className='opportunities-text opportunities-strong'>{label(personal.outcomes, outcome.kind)}</p>
                <p className='opportunities-text'>{personal.targetSold}: {format.number(outcome.targetUnits)}</p>
                <p className='opportunities-text'>{personal.cashDelta}: {copper(outcome.cashDeltaCopper)} · {personal.residual}: {copper(outcome.residualCopper)}</p>
                <p className='opportunities-text'>{personal.gain}: {copper(outcome.economicGainCopper)}</p>
            </li>)}</ul>
        </section> : <p className='opportunities-text'>{personal.noScenarios}</p>}
    </div>;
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
    const navigate = useNavigate();
    const close = onClose ?? (() => navigate(closePath));
    const request = { workspaceId, marketKey, candidateId, expectedVersion, pageIndex: 0 };
    const [result, refresh] = GenericOpportunitiesInMarket.when(!personalResult).use(personalResult ? undefined : request);
    const [plans] = PlansInWorkspace.use({ workspaceId });
    const plan = plans.data?.find(entry => entry.candidateKey === candidateId && entry.scenario.marketKey === marketKey);
    const row = result.data?.rows?.[0];
    const reason = result.data?.reason;

    return <Dialog title={text.evidence} placement='end' width='min(480px, 100vw)' visible buttons={null} dismissable
        initialFocus={DialogInitialFocus.Content} closeAriaLabel={text.close} onClose={() => close()}>
        <div className='opportunities-dialog-body'>
            <div className='opportunities-row opportunities-row--between'>
                <Button onClick={close}>{text.close}</Button>
            </div>
            {personalResult ? <CandidateEvidence key={`${personalResult.id}:${personalResult.candidate.version}`} row={personalResult.candidate}>
                <PersonalEvidence row={personalResult} stale={portfolioStale} />
            </CandidateEvidence> : <QueryState {...result} hasData={result.hasData}>
                {reason && <div role='alert'><Message severity='warn' text={label(text.reasons, reason)} live={false} /></div>}
                {reason === 'RefreshBusy' && <Button disabled={result.isPerforming} onClick={() => refresh(request)}>{text.refresh}</Button>}
                {row && <CandidateEvidence key={`${row.id}:${row.version}`} row={row} allowAdoption={plans.hasData && !plan} />}
            </QueryState>}
            {plan && <PlanActions key={String(plan.id)} workspaceId={workspaceId} plan={plan}
                stale={plan.evidenceExpired || new Date(plan.validUntil).getTime() <= Date.now()} />}
        </div>
    </Dialog>;
};
