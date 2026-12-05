// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../../../Design/useRevealLinkedRow';
import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { Alert, Box, Checkbox, FormControlLabel, List, ListItem, Typography } from '@mui/material';
import { Panel, basisLabel, Money } from '../../../Design/Planning';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { HoldingsForSavedPlan } from '../Observing/Observing';
import { SetProductionPlanStep } from '../Tracking/Tracking';
import { SavedPlan } from './Listing';

export const PlanChecklist = ({ saved }: { saved: SavedPlan }) => {
    const [params] = useSearchParams();
    const linkedStep = params.get('revision') === saved.revision.toString() ? params.get('step') : null;
    const reveal = useRevealLinkedRow();
    const { checklist: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const count = (value: number) => value.toLocaleString(format.locale);
    const { plan, reagents } = saved.snapshot;
    const request = { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision };
    const [holdings, refresh] = HoldingsForSavedPlan.use(request);
    const { revision } = useAccountRevision(saved.workspaceId);
    useRefreshOn(revision, () => { refresh(request); });
    const [setStep] = SetProductionPlanStep.use();
    const runner = useCommandRunner(text.stepFailure);

    const tick = (stepIndex: number, completed: boolean) => runner.run(() => {
        setStep.workspaceId = saved.workspaceId;
        setStep.planId = saved.id;
        setStep.revision = saved.revision;
        setStep.stepIndex = stepIndex;
        setStep.isCompleted = completed;
        return setStep.execute();
    });

    const hint = (itemId: number) => {
        if (holdings.isPerforming) return text.refreshing;
        if (!holdings.isSuccess || !holdings.hasData) return text.unavailable;
        const row = holdings.data.find(entry => entry.itemId === itemId);
        if (!row) return text.noMatch;
        return format.fill(text.observedHolding, { quantity: count(row.observedQuantity), stale: row.staleQuantity ? format.fill(text.stale, { quantity: count(row.staleQuantity) }) : '' });
    };

    const row = (index: number, label: string, evidence?: ReactNode) => {
        const linked = String(index) === linkedStep;
        return <ListItem key={index} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}
            sx={{ display: 'block', bgcolor: linked ? 'action.selected' : undefined }}>
                <FormControlLabel label={label} control={<Checkbox checked={saved.completedSteps.includes(index)} disabled={saved.isArchived || runner.busy} onChange={event => { void tick(index, event.target.checked); }} />} />
                {evidence && <Typography component='div' variant='body2' color='text.secondary' sx={{ pl: 4 }}>{evidence}</Typography>}
            </ListItem>;
    };

    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
            {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
            <List disablePadding>
                {plan.shopping.map((line, index) => row(index, format.fill(text.buy, { quantity: count(line.quantity), name: line.name }), <>
                    {basisLabel(line.source, format.locale)} · {text.savedEstimate}<Money copper={line.totalCopper} />{line.note ? ` · ${line.note}` : ''}
                    <Box>{hint(line.itemId)}</Box>
                </>))}
                {plan.transfers.map((line, index) => row(plan.shopping.length + index,
                    format.fill(text.transfer, { quantity: count(line.quantity), name: line.name, from: line.fromName, to: line.toName }), line.note))}
                {plan.craftSteps.map((step, index) => row(plan.shopping.length + plan.transfers.length + index,
                    format.fill(text.craft, { crafts: count(step.crafts), recipe: step.recipeName, crafter: step.crafterName || text.unknownCrafter }), step.note))}
            </List>
            {reagents.length > 0 && <>
                <Typography variant='subtitle2'>{text.reagents}</Typography>
                <Typography variant='body2' color='text.secondary'>{text.reagentsNote}</Typography>
                <List disablePadding>
                    {reagents.map(line => <ListItem key={line.itemId} sx={{ display: 'block' }}>
                        {count(line.quantity)} × {line.name}
                        <Typography variant='body2' color='text.secondary'>{hint(line.itemId)}</Typography>
                    </ListItem>)}
                </List>
            </>}
        </Panel>
    );
};
