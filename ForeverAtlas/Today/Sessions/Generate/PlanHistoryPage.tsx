// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Typography } from '@mui/material';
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

export const PlanHistoryPage = () => {
    const { history: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const { planId } = useParams();
    const { selected } = useSelectedWorkspace();
    const [history] = PlanHistory.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const plan = history.data.find(row => String(row.id) === planId);
    const next = history.data.find(row => String(row.supersedesPlanId) === planId);
    const now = useNow();
    return <QueryState isAuthorized={history.isAuthorized} isSuccess={history.isSuccess} hasData={history.hasData} isPerforming={history.isPerforming} isEmpty={!plan} emptyMessage={text.notFound}>
        {plan && <Panel title={text.title}>
            <Typography>{format.fill(text.summary, { objective: plan.objective, minutes: plan.availableMinutes, market: plan.marketKey, model: plan.modelVersion })}</Typography>
            <Typography>{format.fill(text.generated, { generated: format.dateTime(plan.evaluatedAt), valid: format.dateTime(plan.validUntil) })}</Typography>
            {next ? <Alert severity='info'>{format.parts(text.superseded, { plan: <Link to={`/today/plan/${next.id}`}>{text.newerPlan}</Link> })}</Alert> :
                new Date(plan.validUntil) <= now && <Alert severity='warning'>{text.expired}</Alert>}
            <Typography>{format.fill(text.estimatedRange, { range: formatRange(formatSignedCopper(plan.lowCopper, format.locale), formatSignedCopper(plan.highCopper, format.locale), format.locale) })}</Typography>
            <Box component='ol'>{plan.steps.map(step => <li key={String(step.recommendationId)}>
                {format.parts(text.step, { start: format.number(step.startMinute), minutes: format.number(step.minutes), activity: <Link to={`/today/evidence/${step.recommendationId}`}>{step.activityKey}</Link> })}
            </li>)}</Box>
            {plan.supersedesPlanId && <Button component={Link} to={`/today/plan/${plan.supersedesPlanId}`}>{text.previousPlan}</Button>}
            <Button component={Link} to='/today'>{text.today}</Button>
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
    if (!valid) return <Alert severity='warning'>{text.invalidId}</Alert>;
    return <QueryState isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} hasData={query.hasData} isPerforming={query.isPerforming} isEmpty={!row} emptyMessage={text.notFound}>
        {row && <Box sx={{ display: 'grid', gap: 2 }}>
            <Panel title={text.title}>
                <Typography>{format.fill(text.reasonLine, { activity: row.activityKey, reason: row.reasonCode, model: row.modelVersion })}</Typography>
                <Typography>{format.parts(text.outcomeLine, { label: isFarm ? text.originalEstimate : text.expectedOutcome, money: <Money copper={row.expectedCopper} />, minutes: format.number(row.minutes), confidence: row.confidence })}</Typography>
                <Typography>{format.fill(text.evaluated, { evaluated: format.dateTime(row.evaluatedAt), valid: format.dateTime(row.validUntil) })}</Typography>
                <Alert severity='info'>{text.notRetained}</Alert>
                <Button component={Link} to={`/today/plan/${row.planId}`}>{text.savedPlan}</Button>
            </Panel>
            {isFarm && evidenceWorkspace &&
                <FarmSessionEvidence key={`${evidenceWorkspace.id}:${row.id}`} workspaceId={evidenceWorkspace.id} recommendationId={row.id} />}
        </Box>}
    </QueryState>;
};
