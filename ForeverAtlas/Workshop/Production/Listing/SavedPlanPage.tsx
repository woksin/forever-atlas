// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, LinearProgress, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link, useParams } from 'react-router-dom';
import { FixtureNotice, Money, NoteList, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { RecomputePlanPanel } from '../Recomputing/RecomputePlanPanel';
import { OutputVendorFloor } from '../ValuingOutput/OutputVendorFloor';
import { ShoppingListExport } from '../Plan/ShoppingListExport';
import { SavedPlanInWorkspace, SavedPlan } from './Listing';
import { PlanChecklist } from './PlanChecklist';
import { SavedPlanActions } from './SavedPlanActions';
import { planProgress } from './planProgress';

const PlanDetail = ({ saved, workspaceId }: { saved: SavedPlan; workspaceId: Guid }) => {
    const { plan, inputs, outputItemId, outputName, outputQuantity, catalogVersion } = saved.snapshot;
    const { total, checked, percent } = planProgress(saved);
    const transferChecks = plan.transfers.filter(line => !line.isSameFaction)
        .map(line => `${line.name}, ${line.fromName} to ${line.toName}: ${line.note}`);
    return (
        <>
            <Typography variant='h1' component='h1'>{saved.name}</Typography>
            <FixtureNotice version={catalogVersion} />
            <Panel title='Saved snapshot'>
                <Typography>{plan.recipeName || `Recipe #${inputs.recipeId}`} · {inputs.quantity} requested crafts{outputQuantity == null ? '' : ` · Plans for ${outputQuantity.toLocaleString()} × ${outputName}`}</Typography>
                <Typography color='text.secondary'>Crafter: {plan.producerName || 'Unknown'} ({inputs.crafterId ? 'selected' : 'automatic'}) · Market: {inputs.marketKey} · Saved {new Date(saved.snapshotAt).toLocaleString()}</Typography>
                <Typography color='text.secondary'>New spend estimate: <Money copper={plan.newSpendCopper} /> · Economic estimate: <Money copper={plan.economicCostCopper} /></Typography>
                <Typography role='status'>{percent}% · {checked} of {total} steps manually checked</Typography>
                <LinearProgress variant='determinate' value={percent} aria-label='Manually checked steps' />
                <NoteList title='Blockers recorded in the snapshot' notes={plan.blockers} severity='error' />
                <NoteList title='Transfers to verify in game' notes={transferChecks} severity='warning' />
                {saved.isArchived ? <Alert severity='info'>Archived. The saved steps are read-only.</Alert> : <SavedPlanActions saved={saved} />}
            </Panel>
            {outputItemId != null && outputQuantity != null && <OutputVendorFloor workspaceId={workspaceId} itemId={outputItemId} quantity={outputQuantity} />}
            <PlanChecklist key={String(saved.revision)} saved={saved} />
            {plan.shopping.length > 0 && <Panel title='Saved shopping list'><ShoppingListExport lines={plan.shopping} workspaceId={saved.workspaceId} saved /></Panel>}
            {!saved.isArchived && <RecomputePlanPanel key={String(saved.revision)} saved={saved} />}
            <NoteList title='Assumptions in the snapshot' notes={plan.assumptions} />
        </>
    );
};

const SavedPlanView = ({ workspaceId, planId }: { workspaceId: Guid; planId: Guid }) => {
    const [result] = SavedPlanInWorkspace.use({ workspaceId, planId });
    const saved = result.data[0];
    return <QueryState {...result} isEmpty={result.hasData && !saved} emptyMessage='No saved plan with this ID in the selected workspace.'>
        {saved && <PlanDetail saved={saved} workspaceId={workspaceId} />}
    </QueryState>;
};

export const SavedPlanPage = () => {
    const { planId } = useParams();
    const { selected, isLoading } = useSelectedWorkspace();
    const validId = planId && /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(planId) ? Guid.parse(planId) : undefined;
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box><Button component={Link} to={selected ? `/workshop?workspace=${selected.id}` : '/workshop'}>Back to Workshop</Button></Box>
            {!validId ? <Alert severity='warning'>Invalid saved plan ID.</Alert> : selected
                ? <SavedPlanView key={`${selected.id}:${validId}`} workspaceId={selected.id} planId={validId} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace selected.'}</Typography>}
        </Box>
    );
};
