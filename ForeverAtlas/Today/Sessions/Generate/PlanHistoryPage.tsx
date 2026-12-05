// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Typography } from '@mui/material';
import { Link, useParams } from 'react-router-dom';
import { PlanHistory, RecordedEvidence } from './Generate';
import { Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useNow } from '../../../Agenda/useNow';
import { FarmSessionEvidence } from '../LinkingFarmSession/FarmSessionEvidence';

export const PlanHistoryPage = () => {
    const { planId } = useParams();
    const { selected } = useSelectedWorkspace();
    const [history] = PlanHistory.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const plan = history.data.find(row => String(row.id) === planId);
    const next = history.data.find(row => String(row.supersedesPlanId) === planId);
    const now = useNow();
    return <QueryState isAuthorized={history.isAuthorized} isSuccess={history.isSuccess} hasData={history.hasData} isPerforming={history.isPerforming} isEmpty={!plan} emptyMessage='No saved plan with this ID in the selected workspace.'>
        {plan && <Panel title='Saved session plan'>
            <Typography>{plan.objective} · {plan.availableMinutes} min · {plan.marketKey} · {plan.modelVersion}</Typography>
            <Typography>Generated {new Date(plan.evaluatedAt).toLocaleString()} · Valid until {new Date(plan.validUntil).toLocaleString()}</Typography>
            {next ? <Alert severity='info'>Superseded by <Link to={`/today/plan/${next.id}`}>a newer plan</Link>.</Alert> :
                new Date(plan.validUntil) <= now && <Alert severity='warning'>Expired. Regenerate from Today before acting on these steps.</Alert>}
            <Typography>Estimated range of priced steps: <Money copper={plan.lowCopper} /> to <Money copper={plan.highCopper} />.</Typography>
            <Box component='ol'>{plan.steps.map(step => <li key={String(step.recommendationId)}>
                +{step.startMinute} min · {step.minutes} min · <Link to={`/today/evidence/${step.recommendationId}`}>{step.activityKey}</Link>
            </li>)}</Box>
            {plan.supersedesPlanId && <Button component={Link} to={`/today/plan/${plan.supersedesPlanId}`}>Previous plan</Button>}
            <Button component={Link} to='/today'>Today</Button>
        </Panel>}
    </QueryState>;
};

export const RecordedEvidencePage = () => {
    const { recommendationId } = useParams();
    const { selected } = useSelectedWorkspace();
    const valid = !!recommendationId && /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(recommendationId);
    const [query] = RecordedEvidence.when(!!selected && valid).use(selected && valid ? { workspaceId: selected.id, recommendationId: Guid.parse(recommendationId!) } : undefined);
    const row = query.data[0];
    const isFarm = row?.kind === 'farm';
    const evidenceWorkspace = selected?.isDemo === false && String(row?.workspaceId) === String(selected.id) ? selected : undefined;
    if (!valid) return <Alert severity='warning'>Invalid recommendation ID.</Alert>;
    return <QueryState isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} hasData={query.hasData} isPerforming={query.isPerforming} isEmpty={!row} emptyMessage='No recorded recommendation with this ID in the selected workspace.'>
        {row && <Box sx={{ display: 'grid', gap: 2 }}>
            <Panel title='Recorded decision'>
                <Typography>{row.activityKey} · {row.reasonCode} · {row.modelVersion}</Typography>
                <Typography>{isFarm ? 'Original estimate' : 'Expected outcome'}: <Money copper={row.expectedCopper} /> · {row.minutes} min · {row.confidence}</Typography>
                <Typography>Evaluated {new Date(row.evaluatedAt).toLocaleString()}; valid until {new Date(row.validUntil).toLocaleString()}.</Typography>
                <Alert severity='info'>Original source payloads are not retained with this decision. Current prices are not historical evidence.</Alert>
                <Button component={Link} to={`/today/plan/${row.planId}`}>Saved plan</Button>
            </Panel>
            {isFarm && evidenceWorkspace &&
                <FarmSessionEvidence key={`${evidenceWorkspace.id}:${row.id}`} workspaceId={evidenceWorkspace.id} recommendationId={row.id} />}
        </Box>}
    </QueryState>;
};
