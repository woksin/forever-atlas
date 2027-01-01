// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useProfessionNote } from '../../useProfessionNote';
import { professionsText } from '../../professionsText';
import { PlanSkillPath, PlanSkillPathParameters, SkillPathPlan } from './Plan';
import { RecipeBandsForCharacter } from '../../Recipes/Bands/Bands';
import { SkillColorChip } from '../../Recipes/MarkKnown/RecipeTable';
import { EstimateChip, Metric, Money, NoteList, basisLabel, percent } from '../../../Design/Planning';
import { FoldedSection } from '../../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../../Design/fold';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { formatRange } from '../../../Design/evidence';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { ProfessionsTable } from '../../ProfessionsTable';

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
const emptyDraft = { selected: '', target: '', includeLearnable: true, objective: 'net' };
const optionKey = (option: SkillPathOption) => `${option.characterId}:${option.professionKey}`;
const chanceRange = (min: number, max: number, locale?: string) => formatRange(percent(min, locale), percent(max, locale), locale);

const statusSeverities: Record<string, 'success' | 'warning' | 'error'> = { planned: 'success', partial: 'warning', unavailable: 'error' };

const PlanResult = ({ plan }: { plan: SkillPathPlan }) => {
    const { planner: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const note = useProfessionNote();
    const crafts = (value: number) => new Intl.NumberFormat(format.locale, { maximumFractionDigits: 1 }).format(value);
    const whole = (value: number) => new Intl.NumberFormat(format.locale).format(value);
    const statusKey = plan.status in statusSeverities ? plan.status as keyof typeof statusSeverities : 'unavailable';
    const status = { severity: statusSeverities[statusKey], text: text.statuses[statusKey as 'planned' | 'partial' | 'unavailable'] };
    const reach = plan.characterName
        ? format.fill(plan.reachedSkill < plan.targetSkill ? text.reachShort : text.reach, { character: plan.characterName, profession: plan.professionKey, current: plan.currentSkill, reached: plan.reachedSkill, target: plan.targetSkill })
        : '';
    return (
        <div className='professions-block'>
            {status.severity === 'error'
                ? <Message severity='error' text={`${status.text} ${reach}`} />
                : <div role='alert'><Message severity={status.severity === 'warning' ? 'warn' : status.severity} live={false} text={`${status.text} ${reach}`} /></div>}
            <NoteList title={text.gaps} notes={plan.gaps.map(note)} severity='warning' />
            {plan.segments.length > 0 && (
                <>
                    <div className='professions-metrics'>
                        <Metric label={text.netCost} value={<Money copper={plan.expectedNetCostCopper} />} hint={text.netCostHint} />
                        <Metric label={text.grossSpend} value={<Money copper={plan.expectedGrossSpendCopper} />} hint={text.grossSpendHint} />
                        <Metric label={text.recovery} value={<Money copper={plan.expectedRecoveryCopper} />} hint={text.recoveryHint} />
                        <Metric label={text.trainingCost} value={<Money copper={plan.trainingCostCopper} />} hint={text.trainingCostHint} />
                        <Metric label={text.expectedCrafts} value={crafts(plan.expectedCrafts)} hint={text.expectedCraftsHint} />
                    </div>
                    <p className='professions-text professions-text--body professions-text--secondary'>
                        {format.fill(text.optimizedFor, { objective: plan.objective === 'gross' ? text.optimizedGross : text.optimizedNet })} {plan.usesMarketPrices ? text.usesMarket : text.noMarket}
                    </p>
                    {plan.statedDefaults.map(sentence => (
                        <span key={sentence.key} className='professions-text professions-text--caption professions-text--secondary'>{note(sentence)}</span>
                    ))}
                    <ProfessionsTable label={text.segmentsLabel}>
                            <thead>
                                <tr>
                                    {Object.values(text.segmentHeadings).map(heading => <th key={heading} scope='col'>{heading}</th>)}
                                </tr>
                            </thead>
                            <tbody>
                                {plan.segments.map(segment => (
                                    <tr key={`${segment.fromSkill}:${segment.recipeId}`}>
                                        <th scope='row'>{segment.fromSkill} → {segment.toSkill}</th>
                                        <td>{segment.recipeName}</td>
                                        <td>{chanceRange(segment.minChance, segment.maxChance, format.locale)}</td>
                                        <td>{segment.usesObservedBand ? text.observedBand : text.estimatedBand}</td>
                                        <td>{crafts(segment.expectedCrafts)}</td>
                                        <td>{segment.bufferedCrafts}</td>
                                        <td><Money copper={segment.grossSpendCopper} /></td>
                                        <td><Money copper={segment.recoveryCopper} /></td>
                                        <td><Money copper={segment.netCostCopper} /></td>
                                        <td><Money copper={segment.netCostPerPointCopper} /></td>
                                        <td>{segment.isKnown ? text.known : format.parts(text.learnFirst, { cost: <Money copper={segment.trainingCostCopper} unknown={text.costUnknown} /> })}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </ProfessionsTable>
                    <span className='professions-text professions-text--caption professions-text--secondary'>{text.replan}</span>
                </>
            )}
            {plan.materials.length > 0 && (
                <ProfessionsTable label={text.materialsLabel}>
                        <thead>
                            <tr>
                                {Object.values(text.materialHeadings).map(heading => <th key={heading} scope='col'>{heading}</th>)}
                            </tr>
                        </thead>
                        <tbody>
                            {plan.materials.map(material => (
                                <tr key={material.itemId}>
                                    <th scope='row'>{material.name}</th>
                                    <td>{whole(material.expectedQuantity)}</td>
                                    <td>{whole(material.ownedQuantity)}</td>
                                    <td>{whole(material.shortfallQuantity)}</td>
                                    <td><Money copper={material.unitCopper} /></td>
                                    <td>{basisLabel(material.basis, format.locale)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </ProfessionsTable>
            )}
            {plan.candidates.length > 0 && (
                <div>
                    <h6 className='professions-subheading professions-subheading--secondary'>{text.evidenceTitle}</h6>
                    {plan.candidates.some(candidate => candidate.usesObservedBand) && (
                        <span className='professions-text professions-text--caption professions-text--secondary'>{text.observedBandNote}</span>
                    )}
                    <ProfessionsTable label={text.candidatesLabel}>
                            <thead>
                                <tr>
                                    {Object.values(text.candidateHeadings).map(heading => <th key={heading} scope='col'>{heading}</th>)}
                                </tr>
                            </thead>
                            <tbody>
                                {plan.candidates.map(candidate => (
                                    <tr key={candidate.recipeId}>
                                        <th scope='row'>{candidate.recipeName}</th>
                                        <td>{candidate.isKnown ? text.yes : text.no}</td>
                                        <td><SkillColorChip color={candidate.color} /></td>
                                        <td>{percent(candidate.skillUpChance, format.locale)}</td>
                                        <td>{candidate.usesObservedBand ? text.observedBand : text.estimatedBand}</td>
                                        <td><Money copper={candidate.grossPerCraftCopper} /></td>
                                        <td><Money copper={candidate.recoveryPerCraftCopper} /></td>
                                        <td><Money copper={candidate.netPerCraftCopper} /></td>
                                        <td><Money copper={candidate.perExpectedPointCopper} /></td>
                                        <td>{candidate.note ? note(candidate.note) : '—'}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </ProfessionsTable>
                </div>
            )}
            <NoteList title={text.assumptions} notes={plan.assumptions.map(note)} />
        </div>
    );
};

const PlanQuery = ({ request, revision, onProblem }: { request: PlanSkillPathParameters; revision: string; onProblem: (problem: boolean) => void }) => {
    const [plan, refresh] = PlanSkillPath.use(request);
    const [bands] = RecipeBandsForCharacter.use({ workspaceId: request.workspaceId, characterId: request.characterId });
    const bandRevision = bands.data[0]?.scans
        .map(scan => `${scan.professionKey}:${new Date(scan.observedAt).getTime()}`).join('|') ?? '';
    useRefreshOn(`${revision}|${bandRevision}`, () => { refresh(request); });
    const problem = plan.isReady && !plan.isPerforming && (!plan.isSuccess || !plan.isAuthorized || (plan.hasData && plan.data.status === 'unavailable'));
    useEffect(() => { onProblem(problem); }, [onProblem, problem]);
    return (
        <QueryState isReady={plan.isReady} isPerforming={plan.isPerforming} hasData={plan.hasData} isAuthorized={plan.isAuthorized} isSuccess={plan.isSuccess}>
            {plan.hasData && <PlanResult plan={plan.data} />}
        </QueryState>
    );
};

/** Asks for a skill path for one character and profession. Nothing is computed until the user asks. */
export const SkillPathPlanner = ({ workspaceId, options, revision }: SkillPathPlannerProps) => {
    const { planner: text, page } = useTranslation(professionsText);
    const format = useMessageFormat();
    const fieldId = useId();
    const [selected, setSelected] = useState('');
    const [target, setTarget] = useState('');
    const [includeLearnable, setIncludeLearnable] = useState(true);
    const [objective, setObjective] = useState('net');
    const [request, setRequest] = useState<PlanSkillPathParameters>();
    const [choice, setChoice] = useState<boolean>();
    const [submitted, setSubmitted] = useState(emptyDraft);
    const [problem, setProblem] = useState(false);

    const option = options.find(candidate => optionKey(candidate) === selected);
    // Validated from the live text, so Plan enables while the value is still being typed.
    const typedTarget = target.trim();
    const targetValue = /^\d+$/.test(typedTarget) ? Number(typedTarget) : 0;
    const targetIsValid = targetValue > 0 && targetValue <= 10000;
    const draft = { selected, target, includeLearnable, objective };
    const sign: SectionSign = problem || (typedTarget !== '' && !targetIsValid) ? 'problem' : isUnsavedDraft(draft, [emptyDraft, submitted]) ? 'unsaved' : undefined;

    const plan = () => {
        if (!option) return;
        setRequest({ workspaceId, characterId: option.characterId, professionKey: option.professionKey, targetSkill: targetValue, includeLearnable, objective, marketKey });
        setSubmitted(draft);
        setProblem(false);
        setChoice(true);
    };

    return (
        <FoldedSection title={page.skillPathTitle} level='h2' choice={choice} onChoose={setChoice} sign={sign}>
            {options.length === 0 ? <p className='professions-text professions-text--secondary'>{text.noSkills}</p> : <>
                <div className='professions-form-row'>
                    <div className='professions-field professions-field--wide'>
                        <label id={`${fieldId}-character-label`} htmlFor={`${fieldId}-character`}>{text.characterAndProfession}</label>
                        <Dropdown<string | null> id={`${fieldId}-character`} aria-labelledby={`${fieldId}-character-label`} placeholder=''
                            value={selected || null} onChange={value => setSelected(value ?? '')}
                            options={options.map(candidate => ({ value: optionKey(candidate), label: `${candidate.characterName} — ${candidate.professionKey} (${candidate.skill})` }))} />
                    </div>
                    <div className='professions-field professions-field--target'>
                        <LabeledTextInput label={text.targetSkill} inputMode='numeric' value={target} onChange={setTarget}
                            invalid={typedTarget !== '' && !targetIsValid} help={option?.maxSkill ? format.fill(text.currentMaximum, { max: option.maxSkill }) : text.currentMaximumUnknown} />
                    </div>
                    <div className='professions-field professions-field--medium'>
                        <label id={`${fieldId}-objective-label`} htmlFor={`${fieldId}-objective`}>{text.optimizeFor}</label>
                        <Dropdown<string | null> id={`${fieldId}-objective`} aria-labelledby={`${fieldId}-objective-label`} placeholder=''
                            value={objective} onChange={value => setObjective(value ?? objective)}
                            options={[{ value: 'net', label: text.lowestNet }, { value: 'gross', label: text.lowestGross }]} />
                    </div>
                    <Checkbox label={text.includeLearnable} checked={includeLearnable} onChange={checked => setIncludeLearnable(checked)} />
                    <Button onClick={plan} disabled={!option || !targetIsValid}>{text.plan}</Button>
                    <EstimateChip label={text.estimate} />
                </div>
                {request && <PlanQuery key={`${request.characterId}:${request.professionKey}:${request.targetSkill}:${request.includeLearnable}:${request.objective}`} request={request} revision={revision} onProblem={setProblem} />}
            </>}
        </FoldedSection>
    );
};
