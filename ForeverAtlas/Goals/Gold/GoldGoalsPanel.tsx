// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type ReactNode } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { designText } from '../../Design/designText';
import { onboardingText } from '../../Onboarding/onboardingText';
import { RulesetFilterSelect } from '../../Characters/Filter/RulesetFilterSelect';
import { goalsText } from '../goalsText';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { QueryState } from '../../Design/QueryState';
import { FoldedSection } from '../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../Design/fold';
import { useFarmTimeCost } from '../../Farming/Routes/Ranking/useFarmTimeCost';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatOptionalCopper, parseGoldToCopper } from '../../Farming/money';
import { CloseGoldGoal } from './Closing/Closing';
import { useGoldFeasibility } from './Feasibility/GoldFeasibility';
import { GoldGoalsPanelViewModel } from './GoldGoalsPanelViewModel';
import { goldGoalProgressSummary } from './goldGoalProgressSummary';
import { goldGoalsTitleId } from './goldGoalsAnchor';
import { GoldGoalStatus } from './GoldGoalStatus';
import { GoldGoalRow } from './GoldGoalRow';
import { GoldGoalProgress, GoldGoalsInWorkspace } from './Progress/Progress';
import { SetGoldGoal } from './Setting/Setting';
import '../Goals.css';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { FormAction, FormRow } from '../../Design/FormRow';

const pad = (part: number) => String(part).padStart(2, '0');

/** Value of a date input for an instant, in the browser's time zone. */
const toDateInput = (value: Date | string | undefined): string => {
    if (!value) return '';
    const date = new Date(value);
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
};

/** The end of the chosen local day, so a deadline of "the 12th" includes the 12th. */
const fromDateInput = (text: string): Date | undefined => {
    if (!text) return undefined;
    const value = new Date(`${text}T23:59:59`);
    return Number.isNaN(value.getTime()) ? undefined : value;
};

const copperToGoldText = (copper: number): string => {
    const gold = Math.floor(copper / 10000);
    const rest = copper % 10000;
    return rest === 0 ? String(gold) : `${gold}.${String(rest).padStart(4, '0').replace(/0+$/, '')}`;
};

/** An optional calendar day, held as ISO date text (`YYYY-MM-DD`), empty for none. */
const DeadlineField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    return (
        <div className='labeled-field'>
            <label htmlFor={id}>{label}</label>
            <input id={id} type='date' value={value} onChange={event => onChange(event.target.value)} />
        </div>
    );
};

interface DaysFieldProps {
    label: string;
    help: string;
    value: string;
    onChange: (value: string) => void;
    min: number;
    max: number;
}

/** A whole number within a range, held as the draft's text: empty while unanswered. */
const WholeNumberField = ({ label, help, value, onChange, min, max }: DaysFieldProps) => {
    const id = useId();
    const parsed = Number(value);
    const outOfRange = value.trim() !== '' && !(Number.isInteger(parsed) && parsed >= min && parsed <= max);
    return (
        <div className='labeled-field'>
            <label htmlFor={id}>{label}</label>
            <NumberInput id={id} maximumFractionDigits={20} useGrouping={false} aria-describedby={`${id}-help`} invalid={outOfRange}
                value={value.trim() === '' || Number.isNaN(parsed) ? null : parsed} onChange={next => onChange(next === null ? '' : String(next))} />
            <small id={`${id}-help`} className='labeled-field__help'>{help}</small>
        </div>
    );
};

interface Draft {
    goalId?: Guid;
    name: string;
    target: string;
    characterId: string;
    deadline: string;
    paceWindowDays: string;
    dailyMinutes: string;
}

const emptyDraft: Draft = { name: '', target: '', characterId: '', deadline: '', paceWindowDays: '14', dailyMinutes: '' };

interface GoldGoalListProps {
    workspaceId: string;
    characters: CharacterNames;
    runner: GoldGoalsPanelViewModel;
    onEdit: (goal: GoldGoalProgress) => void;
    onClose: () => void;
    renderForm: (hasGoals: boolean) => ReactNode;
    formSign: SectionSign;
    closeError?: string;
}

const GoldGoalList = ({ workspaceId, characters, runner, onEdit, onClose, renderForm, formSign, closeError }: GoldGoalListProps) => {
    const { gold: text } = useTranslation(goalsText);
    const { evidence } = useTranslation(designText);
    const { mapping } = useTranslation(onboardingText);
    const format = useMessageFormat();
    const [ruleset, setRuleset] = useState<string>();
    const [choice, setChoice] = useState<boolean>();
    const [result] = GoldGoalsInWorkspace.use({ workspaceId: Guid.parse(workspaceId), ruleset });
    const [allGoals] = GoldGoalsInWorkspace.when(!!ruleset).use(ruleset ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [calculationChoices, setCalculationChoices] = useState<Record<string, boolean>>({});
    const [closeGoal] = CloseGoldGoal.use();
    const overview = result.data?.[0];
    const goals = overview?.goals ?? [];
    const workspaceGoals = ruleset ? allGoals.data?.[0]?.goals : overview?.goals;
    const summaryGoals = workspaceGoals ?? goals;
    const summary = goldGoalProgressSummary(summaryGoals);
    const summaryText = summary.percent !== undefined
        ? format.fill(text.summaryPercent, { percent: format.number(summary.percent) })
        : format.fill(summary.count === 1 ? text.summaryOne : text.summaryMany, { count: format.number(summary.count) });
    const readFailed = result.isReady && (!result.isAuthorized || (!result.isPerforming && !result.isSuccess));
    const farmTimeFor = useFarmTimeCost(Guid.parse(workspaceId), goals.some(goal => (goal.remainingCopper ?? 0) > 0));
    // Asked again when a goal, its observed gold or its counted cash flows change, and on the overview's re-evaluation.
    const feasibility = useGoldFeasibility(workspaceId, JSON.stringify([overview?.evaluatedAt, goals.map(goal => [goal.goalId.toString(), goal.targetCopper, goal.characterId?.toString(), goal.deadline, goal.observedCopper, goal.paceCashFlows, goal.paceCopperPerDay, goal.farmEstimate?.sessionCount])]));

    const close = (goal: GoldGoalProgress) => {
        onClose();
        return runner.run(() => {
            closeGoal.workspaceId = Guid.parse(workspaceId);
            closeGoal.goalId = goal.goalId;
            return closeGoal;
        }, text.closeFailed);
    };

    const results = (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData && !!overview} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {overview && (
                <>
                    <div className='goals-row'>
                        {overview.containsDemoData && <Tag severity='secondary' value={text.demoData} />}
                        <p className='goals-body'>
                            {format.fill(text.observedAcross, { count: overview.charactersInWorkspace, characters: overview.charactersInWorkspace === 1 ? text.characterOne : text.characterMany, gold: formatOptionalCopper(overview.observedAccountCopper, evidence.unknown, format.locale) })}
                            {overview.unobservedCharacters > 0 && format.fill(text.withoutObservation, { count: overview.unobservedCharacters })}
                        </p>
                    </div>
                    {goals.length === 0
                        ? <p className='goals-body goals-secondary'>{ruleset ? text.noRulesetGoals : text.noGoals}</p>
                        : (
                            <ul className='goals-list goals-list--stacked'>
                                {goals.map(goal => {
                                    const id = goal.goalId.toString();
                                    return <GoldGoalRow key={id} goal={goal} farmTime={farmTimeFor(goal.remainingCopper)}
                                        feasibility={feasibility.get(id)} characters={characters} busy={runner.busy} onEdit={() => onEdit(goal)} onClose={() => close(goal)}
                                        choice={calculationChoices[id]} onChoose={open => setCalculationChoices(current => ({ ...current, [id]: open }))} />;
                                })}
                            </ul>
                        )}
                </>
            )}
        </QueryState>
    );
    return (
        <FoldedSection titleId={goldGoalsTitleId} level='h2' choice={choice} onChoose={setChoice}
            sign={closeError || readFailed ? 'problem' : formSign} title={<>
                {text.title}{summary.count > 0 && <span className='gold-goals__summary'>{summaryText}</span>}
                {ruleset && <>{' '}<Tag severity='info' value={mapping.rulesetLabels[ruleset as keyof typeof mapping.rulesetLabels] ?? ruleset} /></>}
                {summaryGoals.some(goal => goal.status === GoldGoalStatus.behind) && <>{' '}<Tag severity='warn' value={text.summaryBehind} /></>}
                {summaryGoals.some(goal => goal.status === GoldGoalStatus.overdue) && <>{' '}<Tag severity='danger' value={text.summaryOverdue} /></>}
            </>}>
            <p className='goals-body goals-secondary'>{text.intro}</p>
            <div className='goals-row'>
                <RulesetFilterSelect ruleset={ruleset} set={setRuleset} />
                {ruleset && <span className='goals-caption goals-secondary'>{text.rulesetFilterNote}</span>}
            </div>
            {results}
            {renderForm(workspaceGoals?.length !== 0)}
            {closeError && <Message severity='error' text={closeError} />}
        </FoldedSection>
    );
};

interface GoldGoalsPanelProps {
    workspaceId: string;
    characters: CharacterNames;
    formOnly?: boolean;
    initialCharacterId?: string;
    /** Values to start the draft with; the user still reviews and submits. `deadline` is a date-input value or empty. */
    prefill?: { name: string; target: string; deadline: string };
    onSaved?: () => void;
}

/**
 * Gold goals of a workspace: a target the player sets, measured against gold observed by imports and paced by the
 * realized ledger. All sums, rates and dates come from the server.
 */
export const GoldGoalsPanel = withViewModel<GoldGoalsPanelViewModel, GoldGoalsPanelProps>(GoldGoalsPanelViewModel, ({ viewModel: runner, props: { workspaceId, characters, formOnly = false, initialCharacterId = '', prefill, onSaved } }) => {
    const { gold: text } = useTranslation(goalsText);
    const [setGoal] = SetGoldGoal.use();
    const [formChoice, setFormChoice] = useState<boolean>();
    const [closing, setClosing] = useState(false);
    const [draft, setDraft] = useState<Draft>(() => ({ ...emptyDraft, ...prefill, characterId: initialCharacterId }));

    const targetCopper = parseGoldToCopper(draft.target);
    const windowDays = Number(draft.paceWindowDays);
    const dailyMinutes = draft.dailyMinutes ? Number(draft.dailyMinutes) : undefined;
    const valid = !!draft.name.trim()
        && targetCopper !== undefined && targetCopper > 0
        && Number.isInteger(windowDays) && windowDays >= 1 && windowDays <= 90
        && (dailyMinutes === undefined || (Number.isInteger(dailyMinutes) && dailyMinutes >= 1 && dailyMinutes <= 1440));
    const change = (patch: Partial<Draft>) => setDraft(current => ({ ...current, ...patch }));

    const save = async () => {
        if (!valid || targetCopper === undefined) return;
        setClosing(false);
        const done = await runner.run(() => {
            setGoal.workspaceId = Guid.parse(workspaceId);
            setGoal.goalId = draft.goalId ?? Guid.create();
            setGoal.name = draft.name.trim();
            setGoal.targetCopper = targetCopper;
            setGoal.characterId = draft.characterId ? Guid.parse(draft.characterId) : undefined;
            setGoal.deadline = fromDateInput(draft.deadline);
            setGoal.paceWindowDays = windowDays;
            setGoal.dailyMinutes = dailyMinutes;
            return setGoal;
        }, text.saveFailed);
        if (done) {
            setDraft(emptyDraft);
            onSaved?.();
        }
    };

    const edit = (goal: GoldGoalProgress) => {
        setFormChoice(true);
        setDraft({
            goalId: goal.goalId,
            name: goal.name,
            target: copperToGoldText(goal.targetCopper),
            characterId: goal.characterId?.toString() ?? '',
            deadline: toDateInput(goal.deadline),
            paceWindowDays: String(goal.paceWindowDays),
            dailyMinutes: goal.dailyMinutes ? String(goal.dailyMinutes) : '',
        });
    };

    const form = (
        <>
            <FormRow>
                <LabeledTextInput autoFocus={formOnly} label={text.goalName} value={draft.name} onChange={name => change({ name })} className='goals-field--name' maxLength={80} />
                <LabeledTextInput label={text.target} value={draft.target} onChange={target => change({ target })} invalid={!!draft.target && (targetCopper === undefined || targetCopper <= 0)} help={text.targetHelp} width='170px' />
                <LabeledDropdown width='180px' label={text.countsGoldOf} value={draft.characterId} onChange={characterId => change({ characterId })} className='gold-goals__character'
                    options={[{ value: '', label: text.allCharacters }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
                <DeadlineField label={text.deadlineOptional} value={draft.deadline} onChange={deadline => change({ deadline })} />
                <WholeNumberField label={text.paceWindow} help={text.paceWindowHelp} value={draft.paceWindowDays} onChange={paceWindowDays => change({ paceWindowDays })} min={1} max={90} />
                <WholeNumberField label={text.dailyMinutes} help={text.dailyMinutesHelp} value={draft.dailyMinutes} onChange={dailyMinutes => change({ dailyMinutes })} min={1} max={1440} />
                <FormAction><Button type='button' variant='solid' disabled={runner.busy || !valid} onClick={save}>{draft.goalId ? text.saveChanges : text.setGoal}</Button></FormAction>
                {draft.goalId && <FormAction><Button type='button' variant='ghost' disabled={runner.busy} onClick={() => setDraft(emptyDraft)}>{text.cancel}</Button></FormAction>}
            </FormRow>
            {!closing && runner.error && <Message severity='error' text={runner.error} />}
        </>
    );

    if (formOnly) return form;

    const formSign = !closing && runner.error ? 'problem' : isUnsavedDraft(draft, [emptyDraft]) ? 'unsaved' : undefined;
    return <GoldGoalList workspaceId={workspaceId} characters={characters} runner={runner} onEdit={edit} onClose={() => setClosing(true)}
        formSign={formSign} closeError={closing ? runner.error : undefined}
        renderForm={hasGoals => <FoldedSection title={draft.goalId ? text.editTitle : text.setTitle} level='h3' hasData={!hasGoals}
            choice={formChoice} onChoose={setFormChoice} sign={formSign}>
            {form}
        </FoldedSection>} />;
});
