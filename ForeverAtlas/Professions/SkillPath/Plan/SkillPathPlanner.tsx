// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Checkbox, FormControlLabel, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { PlanSkillPath, PlanSkillPathParameters, SkillPathPlan } from './Plan';
import { SkillColorChip } from '../../Recipes/MarkKnown/RecipeTable';
import { EstimateChip, Metric, Money, NoteList, basisLabel, percent } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { scrollTableSx } from '../../../Design/responsive';
import { stackedFormSx } from '../../../Design/responsive';

export interface SkillPathOption {
    characterId: Guid;
    characterName: string;
    professionKey: string;
    skill: number;
    maxSkill?: number;
}

export interface SkillPathPlannerProps {
    workspaceId: Guid;
    options: SkillPathOption[];
    /** Changes when professions, recipes or holdings change, so a shown plan is recomputed. */
    revision: string;
}

const marketKey = 'default';
const optionKey = (option: SkillPathOption) => `${option.characterId}:${option.professionKey}`;
const crafts = (value: number) => value.toLocaleString('en-US', { maximumFractionDigits: 1 });
const chanceRange = (min: number, max: number) => min === max ? percent(min) : `${percent(min)}–${percent(max)}`;

const statusAlerts: Record<string, { severity: 'success' | 'warning' | 'error'; text: string }> = {
    planned: { severity: 'success', text: 'A route to the target was found.' },
    partial: { severity: 'warning', text: 'Only part of the way can be planned. See the gaps below.' },
    unavailable: { severity: 'error', text: 'No route can be planned from what is known.' },
};

const PlanResult = ({ plan }: { plan: SkillPathPlan }) => {
    const status = statusAlerts[plan.status] ?? statusAlerts.unavailable;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Alert severity={status.severity} variant='outlined'>
                {status.text} {plan.characterName ? `${plan.characterName}, ${plan.professionKey}: ${plan.currentSkill} to ${plan.reachedSkill}${plan.reachedSkill < plan.targetSkill ? ` of the ${plan.targetSkill} asked for` : ''}.` : ''}
            </Alert>
            <NoteList title='Gaps' notes={plan.gaps} severity='warning' />
            {plan.segments.length > 0 && (
                <>
                    <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                        <Metric label='Expected net cost' value={<Money copper={plan.expectedNetCostCopper} />} hint='Estimate: gross spend minus vendor recovery, plus training' />
                        <Metric label='Expected gross spend' value={<Money copper={plan.expectedGrossSpendCopper} />} hint='Estimate: reagents before any recovery' />
                        <Metric label='Expected recovery' value={<Money copper={plan.expectedRecoveryCopper} />} hint='Estimate: selling crafted items to a vendor' />
                        <Metric label='Training cost' value={<Money copper={plan.trainingCostCopper} />} hint='Fixture catalog values for recipes to learn' />
                        <Metric label='Expected crafts' value={crafts(plan.expectedCrafts)} hint='An expectation, not a count to follow' />
                    </Box>
                    <Typography variant='body2' color='text.secondary'>
                        Optimized for {plan.objective === 'gross' ? 'lowest gross spend' : 'lowest net cost'}. {plan.usesMarketPrices ? 'Uses auction asks where they are cheaper than a vendor.' : 'No market prices: vendor prices and the vendor value of owned stock only.'}
                    </Typography>
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label='Route segments' sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    {['Skill', 'Recipe', 'Skill-up chance', 'Expected crafts', 'With buffer', 'Gross spend', 'Recovery', 'Net cost', 'Net per point', 'To learn'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {plan.segments.map(segment => (
                                    <TableRow key={`${segment.fromSkill}:${segment.recipeId}`}>
                                        <TableCell>{segment.fromSkill} → {segment.toSkill}</TableCell>
                                        <TableCell>{segment.recipeName}</TableCell>
                                        <TableCell>{chanceRange(segment.minChance, segment.maxChance)}</TableCell>
                                        <TableCell>{crafts(segment.expectedCrafts)}</TableCell>
                                        <TableCell>{segment.bufferedCrafts}</TableCell>
                                        <TableCell><Money copper={segment.grossSpendCopper} /></TableCell>
                                        <TableCell><Money copper={segment.recoveryCopper} /></TableCell>
                                        <TableCell><Money copper={segment.netCostCopper} /></TableCell>
                                        <TableCell><Money copper={segment.netCostPerPointCopper} /></TableCell>
                                        <TableCell>{segment.isKnown ? 'Known' : <>Learn first: <Money copper={segment.trainingCostCopper} unknown='cost unknown' /></>}</TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                    <Typography variant='caption' color='text.secondary'>Replan after real skill-ups. Expected crafts follow the chance at each skill level; the buffer covers unlucky runs.</Typography>
                </>
            )}
            {plan.materials.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Expected materials' sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                {['Material', 'Expected quantity', 'Owned (transferable)', 'Shortfall', 'Unit cost', 'Price basis'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.materials.map(material => (
                                <TableRow key={material.itemId}>
                                    <TableCell>{material.name}</TableCell>
                                    <TableCell>{material.expectedQuantity.toLocaleString('en-US')}</TableCell>
                                    <TableCell>{material.ownedQuantity.toLocaleString('en-US')}</TableCell>
                                    <TableCell>{material.shortfallQuantity.toLocaleString('en-US')}</TableCell>
                                    <TableCell><Money copper={material.unitCopper} /></TableCell>
                                    <TableCell>{basisLabel(material.basis)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.candidates.length > 0 && (
                <Box>
                    <Typography variant='subtitle2' color='text.secondary' sx={{ mb: 0.5 }}>Evidence: every recipe considered at the current skill</Typography>
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label='Recipes considered at the current skill' sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    {['Recipe', 'Known', 'Skill-up', 'Chance', 'Gross per craft', 'Recovery per craft', 'Net per craft', 'Per expected point', 'Note'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {plan.candidates.map(candidate => (
                                    <TableRow key={candidate.recipeId}>
                                        <TableCell>{candidate.recipeName}</TableCell>
                                        <TableCell>{candidate.isKnown ? 'Yes' : 'No'}</TableCell>
                                        <TableCell><SkillColorChip color={candidate.color} /></TableCell>
                                        <TableCell>{percent(candidate.skillUpChance)}</TableCell>
                                        <TableCell><Money copper={candidate.grossPerCraftCopper} /></TableCell>
                                        <TableCell><Money copper={candidate.recoveryPerCraftCopper} /></TableCell>
                                        <TableCell><Money copper={candidate.netPerCraftCopper} /></TableCell>
                                        <TableCell><Money copper={candidate.perExpectedPointCopper} /></TableCell>
                                        <TableCell>{candidate.note || '—'}</TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                </Box>
            )}
            <NoteList title='Assumptions' notes={plan.assumptions} />
        </Box>
    );
};

const PlanQuery = ({ request, revision }: { request: PlanSkillPathParameters; revision: string }) => {
    const [plan, refresh] = PlanSkillPath.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    return (
        <QueryState isPerforming={plan.isPerforming} hasData={plan.hasData} isAuthorized={plan.isAuthorized} isSuccess={plan.isSuccess}>
            {plan.hasData && <PlanResult plan={plan.data} />}
        </QueryState>
    );
};

/** Asks for a skill path for one character and profession. Nothing is computed until the user asks. */
export const SkillPathPlanner = ({ workspaceId, options, revision }: SkillPathPlannerProps) => {
    const [selected, setSelected] = useState('');
    const [target, setTarget] = useState('');
    const [includeLearnable, setIncludeLearnable] = useState(true);
    const [objective, setObjective] = useState('net');
    const [request, setRequest] = useState<PlanSkillPathParameters>();

    const option = options.find(candidate => optionKey(candidate) === selected);
    const targetValue = Number(target);
    const targetIsValid = target.trim() !== '' && Number.isInteger(targetValue) && targetValue > 0 && targetValue <= 10000;

    const plan = () => {
        if (!option) return;
        setRequest({ workspaceId, characterId: option.characterId, professionKey: option.professionKey, targetSkill: targetValue, includeLearnable, objective, marketKey });
    };

    if (options.length === 0) {
        return <Typography color='text.secondary'>No profession skill is known yet. Import professions or record one manually to plan a skill path.</Typography>;
    }

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, ...stackedFormSx }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <TextField size='small' select label='Character and profession' value={selected} onChange={event => setSelected(event.target.value)} sx={{ width: 280 }}>
                    {options.map(candidate => <MenuItem key={optionKey(candidate)} value={optionKey(candidate)}>{candidate.characterName} — {candidate.professionKey} ({candidate.skill})</MenuItem>)}
                </TextField>
                <TextField size='small' label='Target skill' type='number' value={target} onChange={event => setTarget(event.target.value)} error={target !== '' && !targetIsValid} helperText={option?.maxSkill ? `Current maximum ${option.maxSkill}` : 'Current maximum unknown'} sx={{ width: 170 }} />
                <TextField size='small' select label='Optimize for' value={objective} onChange={event => setObjective(event.target.value)} sx={{ width: 200 }}>
                    <MenuItem value='net'>Lowest net cost</MenuItem>
                    <MenuItem value='gross'>Lowest gross spend</MenuItem>
                </TextField>
                <FormControlLabel control={<Checkbox checked={includeLearnable} onChange={event => setIncludeLearnable(event.target.checked)} />} label='Include recipes to learn' />
                <Button variant='contained' onClick={plan} disabled={!option || !targetIsValid}>Plan skill path</Button>
                <EstimateChip label='Result is an estimate' />
            </Box>
            {request && <PlanQuery key={`${request.characterId}:${request.professionKey}:${request.targetSkill}:${request.includeLearnable}:${request.objective}`} request={request} revision={revision} />}
        </Box>
    );
};
