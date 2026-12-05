// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Alert, Box, Checkbox, FormControlLabel, List, ListItem, Typography } from '@mui/material';
import { Panel, basisLabel, Money } from '../../../Design/Planning';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { HoldingsForSavedPlan } from '../Observing/Observing';
import { SetProductionPlanStep } from '../Tracking/Tracking';
import { SavedPlan } from './Listing';

export const PlanChecklist = ({ saved }: { saved: SavedPlan }) => {
    const { plan, reagents } = saved.snapshot;
    const request = { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision };
    const [holdings, refresh] = HoldingsForSavedPlan.use(request);
    const { revision } = useAccountRevision(saved.workspaceId);
    useRefreshOn(revision, () => { refresh(request); });
    const [setStep] = SetProductionPlanStep.use();
    const runner = useCommandRunner('The step could not be updated.');

    const tick = (stepIndex: number, completed: boolean) => runner.run(() => {
        setStep.workspaceId = saved.workspaceId;
        setStep.planId = saved.id;
        setStep.revision = saved.revision;
        setStep.stepIndex = stepIndex;
        setStep.isCompleted = completed;
        return setStep.execute();
    });

    const hint = (itemId: number) => {
        if (holdings.isPerforming) return 'Refreshing inventory observation…';
        if (!holdings.isSuccess || !holdings.hasData) return 'Inventory observation unavailable.';
        const row = holdings.data.find(entry => entry.itemId === itemId);
        if (!row) return 'No matching holding observed; not proof of absence.';
        return `Observed ${row.observedQuantity.toLocaleString()} in bags/bank${row.staleQuantity ? ` (${row.staleQuantity.toLocaleString()} stale)` : ''}.`;
    };

    const row = (index: number, label: string, evidence?: ReactNode) => (
        <ListItem key={index} sx={{ display: 'block' }}>
            <FormControlLabel label={label} control={<Checkbox checked={saved.completedSteps.includes(index)} disabled={saved.isArchived || runner.busy} onChange={event => { void tick(index, event.target.checked); }} />} />
            {evidence && <Typography component='div' variant='body2' color='text.secondary' sx={{ pl: 4 }}>{evidence}</Typography>}
        </ListItem>
    );

    return (
        <Panel title='Saved steps'>
            <Typography variant='body2' color='text.secondary'>Inventory observations are workspace bags and bank holdings before reserves. They do not prove that a step was completed or that stock is available for this plan.</Typography>
            {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
            <List disablePadding>
                {plan.shopping.map((line, index) => row(index, `Buy ${line.quantity.toLocaleString()} × ${line.name}`, <>
                    {basisLabel(line.source)} · Saved estimate: <Money copper={line.totalCopper} />{line.note ? ` · ${line.note}` : ''}
                    <Box>{hint(line.itemId)}</Box>
                </>))}
                {plan.transfers.map((line, index) => row(plan.shopping.length + index,
                    `Transfer ${line.quantity.toLocaleString()} × ${line.name} from ${line.fromName} to ${line.toName}`, line.note))}
                {plan.craftSteps.map((step, index) => row(plan.shopping.length + plan.transfers.length + index,
                    `Craft ${step.crafts.toLocaleString()} × ${step.recipeName} on ${step.crafterName || 'an unknown crafter'}`, step.note))}
            </List>
            {reagents.length > 0 && <>
                <Typography variant='subtitle2'>Reagents in the saved steps</Typography>
                <Typography variant='body2' color='text.secondary'>Total inputs including crafted intermediates, not a second shopping list.</Typography>
                <List disablePadding>
                    {reagents.map(line => <ListItem key={line.itemId} sx={{ display: 'block' }}>
                        {line.quantity.toLocaleString()} × {line.name}
                        <Typography variant='body2' color='text.secondary'>{hint(line.itemId)}</Typography>
                    </ListItem>)}
                </List>
            </>}
        </Panel>
    );
};
