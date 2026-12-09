// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { Message } from '@cratis/components/Display';
import { Link, useParams } from 'react-router-dom';
import { PlanHistory, RecordedEvidence } from './Generate';
import { formatSignedCopper, Money, Panel } from '../../../Design/Planning';
import { formatRange } from '../../../Design/evidence';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useNow } from '../../../Agenda/useNow';
import { FarmSessionEvidence } from '../LinkingFarmSession/FarmSessionEvidence';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { todayText } from '../../todayText';
import './PlanHistoryPage.css';

export const PlanHistoryPage = () => {
    const { history: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const { planId } = useParams();
    const { selected } = useSelectedWorkspace();
    const [history] = PlanHistory.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const plan = history.data.find(row => String(row.id) === planId);
    const next = history.data.find(row => String(row.supersedesPlanId) === planId);
    const now = useNow();
    return <QueryState isAuthorized={history.isAuthorized} isSuccess={history.isSuccess} hasData={history.hasData} isReady={history.isReady} isPerforming={history.isPerforming} isEmpty={!plan} emptyMessage={text.notFound}>
        {plan && <Panel title={text.title}>
            <p className='plan-history__text'>{format.fill(text.summary, { objective: plan.objective, minutes: plan.availableMinutes, market: plan.marketKey, model: plan.modelVersion })}</p>
            <p className='plan-history__text'>{format.fill(text.generated, { generated: format.dateTime(plan.evaluatedAt), valid: format.dateTime(plan.validUntil) })}</p>
            {next ? <div role='status'><Message severity='info' live={false}>{format.parts(text.superseded, { plan: <Link to={`/today/plan/${next.id}`}>{text.newerPlan}</Link> })}</Message></div> :
                new Date(plan.validUntil) <= now && <div role='alert'><Message severity='warn' text={text.expired} live={false} /></div>}
            <p className='plan-history__text'>{format.fill(text.estimatedRange, { range: formatRange(plan.lowCopper == null ? '—' : formatSignedCopper(plan.lowCopper, format.locale), plan.highCopper == null ? '—' : formatSignedCopper(plan.highCopper, format.locale), format.locale) })}</p>
            <ol className='plan-history__steps'>{plan.steps.map(step => <li key={String(step.recommendationId)}>
                {format.parts(text.step, { start: format.number(step.startMinute), minutes: format.number(step.minutes), activity: <Link to={`/today/evidence/${step.recommendationId}`}>{step.activityKey}</Link> })}
            </li>)}</ol>
            <div className='plan-history__actions'>
                {plan.supersedesPlanId && <AtlasLinkButton variant='ghost' to={`/today/plan/${plan.supersedesPlanId}`}>{text.previousPlan}</AtlasLinkButton>}
                <AtlasLinkButton variant='ghost' to='/today'>{text.today}</AtlasLinkButton>
            </div>
        </Panel>}
    </QueryState>;
};

export const RecordedEvidencePage = () => {
    const { recorded: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const { recommendationId } = useParams();
    const { selected } = useSelectedWorkspace();
    const valid = !!recommendationId && /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(recommendationId);
    const [query] = RecordedEvidence.when(!!selected && valid).use(selected && valid ? { workspaceId: selected.id, recommendationId: Guid.parse(recommendationId!) } : undefined);
    const row = query.data[0];
    const isFarm = row?.kind === 'farm';
    const evidenceWorkspace = selected?.isDemo === false && String(row?.workspaceId) === String(selected.id) ? selected : undefined;
    if (!valid) return <div role='alert'><Message severity='warn' text={text.invalidId} live={false} /></div>;
    return <QueryState isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} hasData={query.hasData} isReady={query.isReady} isPerforming={query.isPerforming} isEmpty={!row} emptyMessage={text.notFound}>
        {row && <div className='plan-history__page'>
            <Panel title={text.title}>
                <p className='plan-history__text'>{format.fill(text.reasonLine, { activity: row.activityKey, reason: row.reasonCode, model: row.modelVersion })}</p>
                <p className='plan-history__text'>{format.parts(text.outcomeLine, { label: isFarm ? text.originalEstimate : text.expectedOutcome, money: <Money copper={row.expectedCopper} />, minutes: format.number(row.minutes), confidence: row.confidence })}</p>
                <p className='plan-history__text'>{format.fill(text.evaluated, { evaluated: format.dateTime(row.evaluatedAt), valid: format.dateTime(row.validUntil) })}</p>
                <div role='status'><Message severity='info' text={text.notRetained} live={false} /></div>
                <AtlasLinkButton variant='ghost' to={`/today/plan/${row.planId}`}>{text.savedPlan}</AtlasLinkButton>
            </Panel>
            {isFarm && evidenceWorkspace &&
                <FarmSessionEvidence key={`${evidenceWorkspace.id}:${row.id}`} workspaceId={evidenceWorkspace.id} recommendationId={row.id} />}
        </div>}
    </QueryState>;
};
