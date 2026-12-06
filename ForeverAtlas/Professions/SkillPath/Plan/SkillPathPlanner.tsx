// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Checkbox, FormControlLabel, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { PlanSkillPath, PlanSkillPathParameters, SkillPathPlan } from './Plan';
import { RecipeBandsForCharacter } from '../../Recipes/Bands/Bands';
import { SkillColorChip } from '../../Recipes/MarkKnown/RecipeTable';
import { EstimateChip, Metric, Money, NoteList, basisLabel, percent } from '../../../Design/Planning';
import { formatRange } from '../../../Design/evidence';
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
const chanceRange = (min: number, max: number, locale?: string) => formatRange(percent(min, locale), percent(max, locale), locale);

const statusSeverities: Record<string, 'success' | 'warning' | 'error'> = { planned: 'success', partial: 'warning', unavailable: 'error' };

const PlanResult = ({ plan }: { plan: SkillPathPlan }) => {
    const { planner: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const crafts = (value: number) => new Intl.NumberFormat(format.locale, { maximumFractionDigits: 1 }).format(value);
    const whole = (value: number) => new Intl.NumberFormat(format.locale).format(value);
    const statusKey = plan.status in statusSeverities ? plan.status as keyof typeof statusSeverities : 'unavailable';
    const status = { severity: statusSeverities[statusKey], text: text.statuses[statusKey as 'planned' | 'partial' | 'unavailable'] };
    const reach = plan.characterName
        ? format.fill(plan.reachedSkill < plan.targetSkill ? text.reachShort : text.reach, { character: plan.characterName, profession: plan.professionKey, current: plan.currentSkill, reached: plan.reachedSkill, target: plan.targetSkill })
        : '';
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Alert severity={status.severity} variant='outlined'>
                {status.text} {reach}
            </Alert>
            <NoteList title={text.gaps} notes={plan.gaps} severity='warning' />
            {plan.segments.length > 0 && (
                <>
                    <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                        <Metric label={text.netCost} value={<Money copper={plan.expectedNetCostCopper} />} hint={text.netCostHint} />
                        <Metric label={text.grossSpend} value={<Money copper={plan.expectedGrossSpendCopper} />} hint={text.grossSpendHint} />
                        <Metric label={text.recovery} value={<Money copper={plan.expectedRecoveryCopper} />} hint={text.recoveryHint} />
                        <Metric label={text.trainingCost} value={<Money copper={plan.trainingCostCopper} />} hint={text.trainingCostHint} />
                        <Metric label={text.expectedCrafts} value={crafts(plan.expectedCrafts)} hint={text.expectedCraftsHint} />
                    </Box>
                    <Typography variant='body2' color='text.secondary'>
                        {format.fill(text.optimizedFor, { objective: plan.objective === 'gross' ? text.optimizedGross : text.optimizedNet })} {plan.usesMarketPrices ? text.usesMarket : text.noMarket}
                    </Typography>
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label={text.segmentsLabel} sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    {Object.values(text.segmentHeadings).map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {plan.segments.map(segment => (
                                    <TableRow key={`${segment.fromSkill}:${segment.recipeId}`}>
                                        <TableCell>{segment.fromSkill} → {segment.toSkill}</TableCell>
                                        <TableCell>{segment.recipeName}</TableCell>
                                        <TableCell>{chanceRange(segment.minChance, segment.maxChance, format.locale)}</TableCell>
                                        <TableCell>{segment.usesObservedBand ? text.observedBand : text.estimatedBand}</TableCell>
                                        <TableCell>{crafts(segment.expectedCrafts)}</TableCell>
                                        <TableCell>{segment.bufferedCrafts}</TableCell>
                                        <TableCell><Money copper={segment.grossSpendCopper} /></TableCell>
                                        <TableCell><Money copper={segment.recoveryCopper} /></TableCell>
                                        <TableCell><Money copper={segment.netCostCopper} /></TableCell>
                                        <TableCell><Money copper={segment.netCostPerPointCopper} /></TableCell>
                                        <TableCell>{segment.isKnown ? text.known : format.parts(text.learnFirst, { cost: <Money copper={segment.trainingCostCopper} unknown={text.costUnknown} /> })}</TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                    <Typography variant='caption' color='text.secondary'>{text.replan}</Typography>
                </>
            )}
            {plan.materials.length > 0 && (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.materialsLabel} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                {Object.values(text.materialHeadings).map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {plan.materials.map(material => (
                                <TableRow key={material.itemId}>
                                    <TableCell>{material.name}</TableCell>
                                    <TableCell>{whole(material.expectedQuantity)}</TableCell>
                                    <TableCell>{whole(material.ownedQuantity)}</TableCell>
                                    <TableCell>{whole(material.shortfallQuantity)}</TableCell>
                                    <TableCell><Money copper={material.unitCopper} /></TableCell>
                                    <TableCell>{basisLabel(material.basis, format.locale)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
            {plan.candidates.length > 0 && (
                <Box>
                    <Typography variant='subtitle2' color='text.secondary' sx={{ mb: 0.5 }}>{text.evidenceTitle}</Typography>
                    {plan.candidates.some(candidate => candidate.usesObservedBand) && (
                        <Typography variant='caption' color='text.secondary'>{text.observedBandNote}</Typography>
                    )}
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label={text.candidatesLabel} sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    {Object.values(text.candidateHeadings).map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {plan.candidates.map(candidate => (
                                    <TableRow key={candidate.recipeId}>
                                        <TableCell>{candidate.recipeName}</TableCell>
                                        <TableCell>{candidate.isKnown ? text.yes : text.no}</TableCell>
                                        <TableCell><SkillColorChip color={candidate.color} /></TableCell>
                                        <TableCell>{percent(candidate.skillUpChance, format.locale)}</TableCell>
                                        <TableCell>{candidate.usesObservedBand ? text.observedBand : text.estimatedBand}</TableCell>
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
            <NoteList title={text.assumptions} notes={plan.assumptions} />
        </Box>
    );
};

const PlanQuery = ({ request, revision }: { request: PlanSkillPathParameters; revision: string }) => {
    const [plan, refresh] = PlanSkillPath.use(request);
    const [bands] = RecipeBandsForCharacter.use({ workspaceId: request.workspaceId, characterId: request.characterId });
    const bandRevision = bands.data[0]?.scans
        .map(scan => `${scan.professionKey}:${new Date(scan.observedAt).getTime()}`).join('|') ?? '';
    useRefreshOn(`${revision}|${bandRevision}`, () => { refresh(request); });
    return (
        <QueryState isPerforming={plan.isPerforming} hasData={plan.hasData} isAuthorized={plan.isAuthorized} isSuccess={plan.isSuccess}>
            {plan.hasData && <PlanResult plan={plan.data} />}
        </QueryState>
    );
};

/** Asks for a skill path for one character and profession. Nothing is computed until the user asks. */
export const SkillPathPlanner = ({ workspaceId, options, revision }: SkillPathPlannerProps) => {
    const { planner: text } = useTranslation(professionsText);
    const format = useMessageFormat();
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
        return <Typography color='text.secondary'>{text.noSkills}</Typography>;
    }

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, ...stackedFormSx }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <TextField size='small' select label={text.characterAndProfession} value={selected} onChange={event => setSelected(event.target.value)} sx={{ width: 280 }}>
                    {options.map(candidate => <MenuItem key={optionKey(candidate)} value={optionKey(candidate)}>{candidate.characterName} — {candidate.professionKey} ({candidate.skill})</MenuItem>)}
                </TextField>
                <TextField size='small' label={text.targetSkill} type='number' value={target} onChange={event => setTarget(event.target.value)} error={target !== '' && !targetIsValid} helperText={option?.maxSkill ? format.fill(text.currentMaximum, { max: option.maxSkill }) : text.currentMaximumUnknown} sx={{ width: 170 }} />
                <TextField size='small' select label={text.optimizeFor} value={objective} onChange={event => setObjective(event.target.value)} sx={{ width: 200 }}>
                    <MenuItem value='net'>{text.lowestNet}</MenuItem>
                    <MenuItem value='gross'>{text.lowestGross}</MenuItem>
                </TextField>
                <FormControlLabel control={<Checkbox checked={includeLearnable} onChange={event => setIncludeLearnable(event.target.checked)} />} label={text.includeLearnable} />
                <Button variant='contained' onClick={plan} disabled={!option || !targetIsValid}>{text.plan}</Button>
                <EstimateChip label={text.estimate} />
            </Box>
            {request && <PlanQuery key={`${request.characterId}:${request.professionKey}:${request.targetSkill}:${request.includeLearnable}:${request.objective}`} request={request} revision={revision} />}
        </Box>
    );
};
