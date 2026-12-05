// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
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

export interface ProductionPlannerProps {
    workspaceId: Guid;
    recipeId: number;
    recipeName: string;
    marketKey: string;
    producers: readonly RecipeProducer[];
    /** Changes when holdings, professions or reserves change, so a shown plan is recomputed. */
    revision: string;
}

const statusAlerts: Record<string, { severity: 'success' | 'info' | 'error'; text: string }> = {
    'ready': { severity: 'success', text: 'Everything needed is already with the crafter.' },
    'needs-action': { severity: 'info', text: 'Possible after the transfers and purchases below.' },
    'blocked': { severity: 'error', text: 'This cannot be produced as asked.' },
};

const PlanResult = ({ plan, workspaceId }: { plan: ProductionPlan; workspaceId: Guid }) => {
    const status = statusAlerts[plan.status] ?? statusAlerts.blocked;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Alert severity={status.severity} variant='outlined'>
                {status.text} {plan.producerName ? `${plan.quantity} × ${plan.recipeName}, crafted by ${plan.producerName}. ${plan.producerReason}` : ''}
            </Alert>
            <NoteList title='Blockers' notes={plan.blockers} severity='error' />
            {plan.producerName && (
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                    <Metric label='New spend' value={<Money copper={plan.newSpendCopper} />} hint={plan.newSpendCopper === undefined || plan.newSpendCopper === null ? 'Unknown: at least one line has no price' : 'Estimate: cash still to pay'} />
                    <Metric label='Known part of the spend' value={<Money copper={plan.knownSpendCopper} />} hint='Sum of the priced shopping lines only' />
                    <Metric label='Economic cost' value={<Money copper={plan.economicCostCopper} />} hint='Estimate: also values owned stock that is used' />
                </Box>
            )}
            {plan.craftSteps.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Craft steps'>
                        <TableHead>
                            <TableRow>{['Step', 'Recipe', 'Crafts', 'Crafter', 'Kind', 'Note'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.craftSteps.map(step => (
                                <TableRow key={step.order}>
                                    <TableCell>{step.order}</TableCell>
                                    <TableCell>{step.recipeName}{step.catalogSource ? ` · ${step.catalogSource}` : ''}</TableCell>
                                    <TableCell>{step.crafts.toLocaleString('en-US')}</TableCell>
                                    <TableCell>{step.crafterName || 'Unknown'}</TableCell>
                                    <TableCell>{step.isIntermediate ? 'Intermediate' : 'Final'}</TableCell>
                                    <TableCell>{step.note || '—'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.transfers.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Suggested transfers'>
                        <TableHead>
                            <TableRow>{['Transfer', 'Quantity', 'From', 'To', 'Quantity state', 'Faction check', 'Note'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.transfers.map(transfer => (
                                <TableRow key={`${transfer.fromCharacterId}:${transfer.itemId}`}>
                                    <TableCell>{transfer.name}</TableCell>
                                    <TableCell>{transfer.quantity.toLocaleString('en-US')}</TableCell>
                                    <TableCell>{transfer.fromName}</TableCell>
                                    <TableCell>{transfer.toName}</TableCell>
                                    <TableCell><KnowledgeChip knowledge={transfer.knowledge} /></TableCell>
                                    <TableCell>{transfer.isSameFaction ? 'Same faction' : 'Needs checking'}</TableCell>
                                    <TableCell>{transfer.note || '—'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.shopping.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Shopping list'>
                        <TableHead>
                            <TableRow>{['Buy', 'Quantity', 'Source', 'Unit price', 'Total', 'Listed quantity', 'Unpriced remainder', 'Price observed', 'Note'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.shopping.map(line => (
                                <TableRow key={line.itemId}>
                                    <TableCell>{line.name}</TableCell>
                                    <TableCell>{line.quantity.toLocaleString('en-US')}</TableCell>
                                    <TableCell>{basisLabel(line.source)}</TableCell>
                                    <TableCell><Money copper={line.unitCopper} /></TableCell>
                                    <TableCell><Money copper={line.totalCopper} /></TableCell>
                                    <TableCell>{line.availableQuantity ?? '—'}</TableCell>
                                    <TableCell>{line.unknownRemainder > 0 ? line.unknownRemainder.toLocaleString('en-US') : '—'}</TableCell>
                                    <TableCell>{line.source === 'auction' ? observedLabel(line.observedAt) : '—'}</TableCell>
                                    <TableCell>{line.note || '—'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.shopping.length > 0 && <ShoppingListExport lines={plan.shopping} workspaceId={workspaceId} />}
            <Typography variant='caption' color='text.secondary'>A plan to follow by hand. Nothing is bought, mailed or crafted by Forever Atlas.</Typography>
            <NoteList title='Assumptions' notes={plan.assumptions} />
        </Box>
    );
};

const PlanQuery = ({ request, revision }: { request: PreviewProductionPlanParameters; revision: string }) => {
    const [result, refresh] = PreviewProductionPlan.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    const preview = result.data[0];
    const output = preview?.snapshot;
    return (
        <QueryState {...result} isEmpty={result.hasData && !preview} emptyMessage='No plan could be computed for this workspace.'>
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
export const ProductionPlanner = ({ workspaceId, recipeId, recipeName, marketKey, producers, revision }: ProductionPlannerProps) => {
    const [quantity, setQuantity] = useState('1');
    const [crafterId, setCrafterId] = useState('');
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
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <TextField size='small' label={`How many ${recipeName}`} type='number' value={quantity} onChange={event => setQuantity(event.target.value)} error={!isValid} helperText={isValid ? 'Crafts of this recipe' : 'A whole number from 1 to 10,000'} sx={{ width: 240 }} />
                <TextField select size='small' label='Crafter' value={selectedCrafter ? crafterId : ''} onChange={event => setCrafterId(event.target.value)} sx={{ minWidth: 180 }}>
                    <MenuItem value=''>Choose automatically</MenuItem>
                    {eligible.map(producer => <MenuItem key={String(producer.characterId)} value={String(producer.characterId)}>{producer.characterName}</MenuItem>)}
                </TextField>
                <Button variant='contained' onClick={plan} disabled={!isValid}>Plan production</Button>
                <EstimateChip label='Result is an estimate' />
            </Box>
            {request && <PlanQuery key={requestVersion} request={request} revision={revision} />}
        </Box>
    );
};
