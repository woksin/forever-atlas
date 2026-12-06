// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Checkbox, Chip, FormControlLabel, Link, List, ListItem, MenuItem, TextField, Typography } from '@mui/material';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { ItemLabel, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { SavedPlan } from '../Listing/Listing';
import { SetProductionPlanStep } from '../Tracking/Tracking';
import { CraftQueueForSavedPlan } from './Queue';
import { craftQueueText } from './craftQueueText';

export const CraftQueuePanel = ({ saved }: { saved: SavedPlan }) => {
    const text = useTranslation(craftQueueText);
    const format = useMessageFormat();
    const { plan, reagents } = saved.snapshot;
    const offset = plan.shopping.length + plan.transfers.length;
    const rows = plan.craftSteps.map((step, index) => ({ step, index: offset + index }))
        .sort((a, b) => Number(b.step.isIntermediate) - Number(a.step.isIntermediate) || a.step.order - b.step.order);
    const crafters = new Map<string, string>(rows.map(({ step }) => [step.crafterId?.toString() ?? 'unknown', step.crafterName || text.unknownCrafter]));
    const characterIds = [...crafters.keys()].filter(id => id !== 'unknown');
    const [crafter, setCrafter] = useState('');
    const names = useItemNames(saved.workspaceId);
    const [setStep] = SetProductionPlanStep.use();
    const runner = useCommandRunner(text.progressFailure);
    const request = { workspaceId: saved.workspaceId, planId: saved.id, revision: saved.revision };
    const [materials, refresh] = CraftQueueForSavedPlan.use(request);
    const { revision } = useAccountRevision(saved.workspaceId);
    useRefreshOn(`${revision}/${saved.completedSteps.join(',')}`, () => { refresh(request); });
    const byStep = new Map(materials.data.map(step => [step.stepIndex, step.materials]));
    const labelById = new Map(reagents.map(item => [item.itemId, item.name]));

    const tick = (stepIndex: number, isCompleted: boolean) => runner.run(() => {
        setStep.workspaceId = request.workspaceId;
        setStep.planId = request.planId;
        setStep.revision = request.revision;
        setStep.stepIndex = stepIndex;
        setStep.isCompleted = isCompleted;
        return setStep.execute();
    });

    return <>
        <Panel title={text.title}>
            {rows.length === 0 ? <Typography color='text.secondary'>{text.empty}</Typography> : <>
                <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
                {plan.shopping.length > 0 && <Link href='#saved-plan-shopping'>{text.shopping}</Link>}
                <Typography variant='body2' color='text.secondary'>{text.materialNote}</Typography>
                {crafters.size > 1 && <TextField select size='small' label={text.filter} value={crafter}
                    onChange={event => setCrafter(event.target.value)} sx={{ minWidth: 200 }}>
                    <MenuItem value=''>{text.allCrafters}</MenuItem>
                    {[...crafters].map(([id, name]) => <MenuItem key={id} value={id}>{name}</MenuItem>)}
                </TextField>}
                {runner.errors.length > 0 && <Alert severity='error'>{text.progressFailure}</Alert>}
                <List disablePadding>
                    {rows.map(({ step, index }, position) => {
                        if (crafter && (step.crafterId?.toString() ?? 'unknown') !== crafter) return null;
                        const checked = saved.completedSteps.includes(index);
                        const inputs = byStep.get(index);
                        const label = format.fill(text.step, {
                            order: position + 1, kind: step.isIntermediate ? text.intermediate : text.final,
                            crafts: step.crafts, recipe: step.recipeName, crafter: step.crafterName || text.unknownCrafter,
                        });
                        return <ListItem key={index} sx={{ display: 'block' }}>
                            <FormControlLabel label={label} control={<Checkbox checked={checked} disabled={saved.isArchived || runner.busy}
                                onChange={event => { void tick(index, event.target.checked); }} />} />
                            {step.catalogSource !== 'observed' && <Chip label={text.fixture} size='small' />}
                            {!checked && <QueryState {...materials} isEmpty={!inputs?.length} emptyMessage={inputs ? text.noReagents : text.materialUnknown}>
                                <List dense disablePadding sx={{ pl: 4 }}>
                                    {inputs?.map(input => <ListItem key={input.itemId} disableGutters sx={{ display: 'block' }}>
                                        <Typography variant='body2'>{format.parts(text.material, {
                                            item: <ItemLabel itemId={input.itemId} names={names} fallback={labelById.get(input.itemId)} />,
                                            inBags: format.number(input.inBags), required: format.number(input.required), gap: format.number(input.notSeenInBags),
                                        })}</Typography>
                                        {input.notSeenInBags > 0 && input.elsewhere.map((holding, hint) =>
                                            <Typography key={hint} variant='body2' color='text.secondary'>
                                                {format.fill(text.elsewhere, {
                                                    quantity: holding.quantity, character: holding.characterName,
                                                    location: text.locations[holding.location as keyof typeof text.locations] ?? holding.location,
                                                    stale: holding.knowledge === 'stale' ? text.stale : '',
                                                })}
                                            </Typography>)}
                                    </ListItem>)}
                                </List>
                            </QueryState>}
                        </ListItem>;
                    })}
                </List>
            </>}
        </Panel>
        {!saved.isArchived && characterIds.length > 0 && <AddonExportForm workspaceId={saved.workspaceId}
            initialCharacterId={characterIds.length === 1 ? characterIds[0] : undefined} characterIds={characterIds}
            title={text.exportTitle} description={text.exportDescription} downloadLabel={text.download} failureMessage={text.exportFailure}
            download={(characterId, characterKey, signal) => downloadAddonExport(
                '/api/workshop/production/craft-queue/export', text.exportTitle, 'craft-queue', text.refused,
                { workspaceId: saved.workspaceId.toString(), planId: saved.id.toString(), revision: saved.revision.toString(), characterId, characterKey }, signal
            )} />}
    </>;
};
