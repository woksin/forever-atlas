// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { ProductionPlan } from './Plan';
import { RecipeProducer } from '../../Comparison/Compare/Compare';
import { PreviewProductionPlan, PreviewProductionPlanParameters } from '../Previewing/Previewing';
import { SavePlanForm } from '../Saving/SavePlanForm';
import { OutputVendorFloor } from '../ValuingOutput/OutputVendorFloor';
import { EstimateChip, KnowledgeChip, Metric, Money, NoteList, basisLabel, observedLabel } from '../../../Design/Planning';
import { ShoppingListExport } from './ShoppingListExport';
import { ShoppingDownload } from './ShoppingDownload';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { scrollTableSx } from '../../../Design/responsive';
import { stackedFormSx } from '../../../Design/responsive';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';

export interface ProductionPlannerProps {
    workspaceId: Guid;
    recipeId: number;
    recipeName: string;
    marketKey: string;
    producers: readonly RecipeProducer[];
    initialCrafter?: string;
    /** Changes when holdings, professions or reserves change, so a shown plan is recomputed. */
    revision: string;
}

const statusSeverities: Record<string, 'success' | 'info' | 'error'> = {
    'ready': 'success',
    'needs-action': 'info',
    'blocked': 'error',
};

const PlanResult = ({ plan, workspaceId }: { plan: ProductionPlan; workspaceId: Guid }) => {
    const { planner: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const statusKey = plan.status in statusSeverities ? plan.status : 'blocked';
    const status = { severity: statusSeverities[statusKey], text: text.status[statusKey] };
    const count = (value: number) => value.toLocaleString(format.locale ?? 'en-US');
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Alert severity={status.severity} variant='outlined'>
                {status.text} {plan.producerName ? format.fill(text.summary, { quantity: plan.quantity, recipe: plan.recipeName, crafter: plan.producerName, reason: plan.producerReason }) : ''}
            </Alert>
            <NoteList title={text.blockers} notes={plan.blockers} severity='error' />
            {plan.producerName && (
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                    <Metric label={text.newSpend} value={<Money copper={plan.newSpendCopper} />} hint={plan.newSpendCopper === undefined || plan.newSpendCopper === null ? text.newSpendUnknown : text.newSpendEstimate} />
                    <Metric label={text.knownSpend} value={<Money copper={plan.knownSpendCopper} />} hint={text.knownSpendHint} />
                    <Metric label={text.economicCost} value={<Money copper={plan.economicCostCopper} />} hint={text.economicCostHint} />
                </Box>
            )}
            {plan.craftSteps.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.stepsAria} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>{text.stepHeadings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.craftSteps.map(step => (
                                <TableRow key={step.order}>
                                    <TableCell>{step.order}</TableCell>
                                    <TableCell>{step.recipeName}{step.catalogSource ? ` · ${step.catalogSource}` : ''}</TableCell>
                                    <TableCell>{count(step.crafts)}</TableCell>
                                    <TableCell>{step.crafterName || text.unknown}{step.crafterName && step.crafterId && <EntityCardTrigger entity={{ kind: 'character', id: step.crafterId.toString() }} name={step.crafterName} />}</TableCell>
                                    <TableCell>{step.isIntermediate ? text.intermediate : text.final}</TableCell>
                                    <TableCell>{step.note || '—'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.transfers.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.transfersAria} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>{text.transferHeadings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.transfers.map(transfer => (
                                <TableRow key={`${transfer.fromCharacterId}:${transfer.itemId}`}>
                                    <TableCell>{transfer.name}<EntityCardTrigger entity={{ kind: 'item', id: String(transfer.itemId) }} name={transfer.name} /></TableCell>
                                    <TableCell>{count(transfer.quantity)}</TableCell>
                                    <TableCell>{transfer.fromName}<EntityCardTrigger entity={{ kind: 'character', id: transfer.fromCharacterId.toString() }} name={transfer.fromName} /></TableCell>
                                    <TableCell>{transfer.toName}</TableCell>
                                    <TableCell><KnowledgeChip knowledge={transfer.knowledge} /></TableCell>
                                    <TableCell>{transfer.isSameFaction ? text.sameFaction : text.needsChecking}</TableCell>
                                    <TableCell>{transfer.note || '—'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.shopping.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.shoppingAria} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>{text.shoppingHeadings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.shopping.map(line => (
                                <TableRow key={line.itemId}>
                                    <TableCell>{line.name}<EntityCardTrigger entity={{ kind: 'item', id: String(line.itemId) }} name={line.name} /></TableCell>
                                    <TableCell>{count(line.quantity)}</TableCell>
                                    <TableCell>{basisLabel(line.source, format.locale)}</TableCell>
                                    <TableCell><Money copper={line.unitCopper} /></TableCell>
                                    <TableCell><Money copper={line.totalCopper} /></TableCell>
                                    <TableCell>{line.availableQuantity ?? '—'}</TableCell>
                                    <TableCell>{line.unknownRemainder > 0 ? count(line.unknownRemainder) : '—'}</TableCell>
                                    <TableCell>{line.source === 'auction' ? observedLabel(line.observedAt, format.locale) : '—'}</TableCell>
                                    <TableCell>{line.note || '—'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.shopping.length > 0 && <ShoppingListExport lines={plan.shopping} workspaceId={workspaceId} />}
            <Typography variant='caption' color='text.secondary'>{text.byHand}</Typography>
            <NoteList title={text.assumptions} notes={plan.assumptions} />
        </Box>
    );
};

const PlanQuery = ({ request, revision }: { request: PreviewProductionPlanParameters; revision: string }) => {
    const { planner: text } = useTranslation(workshopText);
    const [result, refresh] = PreviewProductionPlan.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    const preview = result.data[0];
    const output = preview?.snapshot;
    return (
        <QueryState {...result} isEmpty={result.hasData && !preview} emptyMessage={text.noPlan}>
            {preview && <>
                <PlanResult plan={preview.snapshot.plan} workspaceId={request.workspaceId} />
                {output?.outputItemId != null && output.outputQuantity != null && (
                    <OutputVendorFloor workspaceId={request.workspaceId} itemId={output.outputItemId} quantity={output.outputQuantity} />
                )}
                <ShoppingDownload request={request} />
            </>}
            {preview?.snapshot.plan.producerId && (
                <SavePlanForm request={request} fingerprint={preview.fingerprint} disabled={result.isPerforming} />
            )}
        </QueryState>
    );
};

/** Asks for a production plan for a quantity of the selected recipe. */
export const ProductionPlanner = ({ workspaceId, recipeId, recipeName, marketKey, producers, revision, initialCrafter }: ProductionPlannerProps) => {
    const { planner: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const [quantity, setQuantity] = useState('1');
    const [crafterId, setCrafterId] = useState(initialCrafter ?? '');
    const [request, setRequest] = useState<PreviewProductionPlanParameters>();
    const [requestVersion, setRequestVersion] = useState(0);
    const eligible = producers.filter(producer => producer.knowsRecipe && producer.meetsSkill);
    const selectedCrafter = eligible.find(producer => String(producer.characterId) === crafterId);
    const value = Number(quantity);
    const isValid = quantity.trim() !== '' && Number.isInteger(value) && value >= 1 && value <= 10000;

    const plan = () => {
        setRequest({ workspaceId, recipeId, quantity: value, marketKey, crafterId: selectedCrafter?.characterId });
        setRequestVersion(version => version + 1);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start', ...stackedFormSx }}>
                <TextField size='small' label={format.fill(text.howMany, { recipe: recipeName })} type='number' value={quantity} onChange={event => setQuantity(event.target.value)} error={!isValid} helperText={isValid ? text.craftsHelper : text.quantityInvalid} sx={{ width: 240 }} />
                <TextField select size='small' label={text.crafter} value={selectedCrafter ? crafterId : ''} onChange={event => setCrafterId(event.target.value)} sx={{ minWidth: 180 }}>
                    <MenuItem value=''>{text.chooseAuto}</MenuItem>
                    {eligible.map(producer => <MenuItem key={String(producer.characterId)} value={String(producer.characterId)}>{producer.characterName}</MenuItem>)}
                </TextField>
                <Button variant='contained' onClick={plan} disabled={!isValid}>{text.plan}</Button>
                <EstimateChip label={text.estimate} />
            </Box>
            {request && <PlanQuery key={requestVersion} request={request} revision={revision} />}
        </Box>
    );
};
