// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { designText } from '../../Design/designText';
import { RulesetFilterSelect } from '../../Characters/Filter/RulesetFilterSelect';
import { goalsText } from '../goalsText';
import { Button, NumberInput, Surface } from '@cratis/components/Common';
import { Message, ProgressBar, Tag, type TagSeverity } from '@cratis/components/Display';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { FarmTimeCostLabel } from '../../Farming/Routes/Ranking/FarmTimeCostLabel';
import { useFarmTimeCost } from '../../Farming/Routes/Ranking/useFarmTimeCost';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant, formatOptionalCopper, formatRate, formatSignedCopper, parseGoldToCopper } from '../../Farming/money';
import { CloseGoldGoal } from './Closing/Closing';
import { GoldFeasibilityNote, useGoldFeasibility } from './Feasibility/GoldFeasibility';
import { GoldGoalFeasibility } from './Feasibility/Feasibility';
import { GoldGoalsPanelViewModel } from './GoldGoalsPanelViewModel';
import { GoldGoalStatus } from './GoldGoalStatus';
import { GoldGoalProgress, GoldGoalsInWorkspace } from './Progress/Progress';
import { SetGoldGoal } from './Setting/Setting';
import '../Goals.css';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { FormAction, FormRow } from '../../Design/FormRow';

const statusKeys: Record<GoldGoalStatus, 'unknown' | 'reached' | 'overdue' | 'noPace' | 'onTrack' | 'behind' | 'projected'> = {
    [GoldGoalStatus.unknown]: 'unknown',
    [GoldGoalStatus.reached]: 'reached',
    [GoldGoalStatus.overdue]: 'overdue',
    [GoldGoalStatus.noPace]: 'noPace',
    [GoldGoalStatus.onTrack]: 'onTrack',
    [GoldGoalStatus.behind]: 'behind',
    [GoldGoalStatus.projected]: 'projected',
};

const statusSeverities: Record<GoldGoalStatus, TagSeverity> = {
    [GoldGoalStatus.unknown]: 'secondary',
    [GoldGoalStatus.reached]: 'success',
    [GoldGoalStatus.overdue]: 'danger',
    [GoldGoalStatus.noPace]: 'secondary',
    [GoldGoalStatus.onTrack]: 'success',
    [GoldGoalStatus.behind]: 'warn',
    [GoldGoalStatus.projected]: 'info',
};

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

const MeasuredFarmPace = ({ farmEstimate, paceWindowDays }: Pick<GoldGoalProgress, 'farmEstimate' | 'paceWindowDays'>) => {
    const { gold: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const rate = farmEstimate
        ? format.fill(farmEstimate.sessionCount === 1 ? text.farmMeasuredOne : text.farmMeasuredMany, { rate: formatRate(farmEstimate.medianRealizedCopperPerHour, undefined, format.locale), count: farmEstimate.sessionCount })
        : text.farmUnknown;
    const hours = farmEstimate?.activeHoursToTarget;
    return (
        <p className='goals-body2'>
            {format.fill(text.farmPace, { rate, days: paceWindowDays })}
            {hours != null && format.fill(text.farmHours, { hours: format.number(hours) })}
        </p>
    );
};

const GoalRow = ({ goal, farmTime, feasibility, characters, busy, onEdit, onClose }: {
    goal: GoldGoalProgress; farmTime?: string; feasibility?: GoldGoalFeasibility; characters: CharacterNames; busy: boolean; onEdit: () => void; onClose: () => void;
}) => {
    const { gold: text, status } = useTranslation(goalsText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const locale = format.locale;
    const observed = goal.observedCopper;
    const percent = observed === undefined || observed === null ? undefined : Math.min(100, Math.floor((observed / goal.targetCopper) * 100));
    const scope = goal.characterId ? characters.nameOf(goal.characterId) : text.allCharacters;
    return (
        <li className='goals-card'>
            <div className='goals-row'>
                <h3 className='goals-h3'>{goal.name}</h3>
                <Tag severity={statusSeverities[goal.status]} value={status[statusKeys[goal.status]] ?? ''} />
                <span className='goals-body goals-secondary'>{scope}</span>
            </div>
            <p className='goals-body'>
                {format.fill(text.observedOfTarget, { observed: formatOptionalCopper(observed, evidence.unknown, locale), target: formatSignedCopper(goal.targetCopper, false, locale) })}
                {percent !== undefined && format.fill(text.percentSuffix, { percent })}
                {goal.remainingCopper !== undefined && goal.remainingCopper !== null && goal.remainingCopper > 0 && format.fill(text.toGo, { amount: formatSignedCopper(goal.remainingCopper, false, locale) })}
            </p>
            <FarmTimeCostLabel className='goals-body2' label={farmTime} />
            {percent !== undefined && <ProgressBar className='goals-progress' mode='determinate' showValue={false} value={percent} aria-label={format.fill(text.progressLabel, { name: goal.name, percent })} />}
            {goal.characterMissing && <span className='goals-caption goals-secondary'>{text.characterMissing}</span>}
            {goal.unobservedCharacters > 0 && !goal.characterMissing && (
                <span className='goals-caption goals-secondary'>
                    {format.fill(goal.unobservedCharacters === 1 ? text.unobservedOne : text.unobservedMany, { count: goal.unobservedCharacters })}
                </span>
            )}
            {goal.oldestGoldObservedAt && <span className='goals-caption goals-secondary'>{format.fill(text.oldestObservation, { when: formatRelative(goal.oldestGoldObservedAt, undefined, locale) })}</span>}
            <p className='goals-body2'>
                {goal.paceCopperPerDay === undefined || goal.paceCopperPerDay === null
                    ? format.fill(text.paceUnknown, { days: goal.paceWindowDays })
                    : format.fill(goal.paceCashFlows === 1 ? text.paceKnownOne : text.paceKnownMany, { pace: formatSignedCopper(goal.paceCopperPerDay, true, locale), flows: goal.paceCashFlows, days: goal.paceWindowDays })}
                {goal.projectedAt && format.fill(text.projectedAt, { when: formatInstant(goal.projectedAt, undefined, locale) })}
            </p>
            <MeasuredFarmPace farmEstimate={goal.farmEstimate} paceWindowDays={goal.paceWindowDays} />
            {goal.deadline && (
                <p className='goals-body2'>
                    {format.fill(text.deadline, { when: formatInstant(goal.deadline, undefined, locale) })}
                    {goal.requiredCopperPerDay !== undefined && goal.requiredCopperPerDay !== null && format.fill(text.needsPerDay, { amount: formatSignedCopper(goal.requiredCopperPerDay, false, locale) })}
                    {goal.requiredCopperPerHour !== undefined && goal.requiredCopperPerHour !== null && format.fill(text.needsPerHour, { rate: formatRate(goal.requiredCopperPerHour, undefined, locale), minutes: goal.dailyMinutes ?? '' })}
                </p>
            )}
            {feasibility && <GoldFeasibilityNote feasibility={feasibility} />}
            <div className='goals-actions'>
                <Button type='button' variant='ghost' size='small' disabled={busy} onClick={onEdit} aria-label={format.fill(text.editLabel, { name: goal.name })}>{text.edit}</Button>
                <Button type='button' variant='ghost' size='small' disabled={busy} onClick={onClose} aria-label={format.fill(text.stopLabel, { name: goal.name })}>{text.stopTracking}</Button>
            </div>
        </li>
    );
};

interface GoldGoalListProps {
    workspaceId: string;
    characters: CharacterNames;
    runner: GoldGoalsPanelViewModel;
    onEdit: (goal: GoldGoalProgress) => void;
}

const GoldGoalList = ({ workspaceId, characters, runner, onEdit }: GoldGoalListProps) => {
    const { gold: text } = useTranslation(goalsText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const [ruleset, setRuleset] = useState<string>();
    const [result] = GoldGoalsInWorkspace.use({ workspaceId: Guid.parse(workspaceId), ruleset });
    const [closeGoal] = CloseGoldGoal.use();
    const overview = result.data?.[0];
    const goals = overview?.goals ?? [];
    const farmTimeFor = useFarmTimeCost(Guid.parse(workspaceId), goals.some(goal => (goal.remainingCopper ?? 0) > 0));
    // Asked again when a goal, its observed gold or its counted cash flows change, and on the overview's re-evaluation.
    const feasibility = useGoldFeasibility(workspaceId, JSON.stringify([overview?.evaluatedAt, goals.map(goal => [goal.goalId.toString(), goal.targetCopper, goal.characterId?.toString(), goal.deadline, goal.observedCopper, goal.paceCashFlows, goal.paceCopperPerDay, goal.farmEstimate?.sessionCount])]));

    const close = (goal: GoldGoalProgress) => runner.run(() => {
        closeGoal.workspaceId = Guid.parse(workspaceId);
        closeGoal.goalId = goal.goalId;
        return closeGoal;
    }, text.closeFailed);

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
                                {goals.map(goal => <GoalRow key={goal.goalId.toString()} goal={goal} farmTime={farmTimeFor(goal.remainingCopper)}
                                    feasibility={feasibility.get(goal.goalId.toString())} characters={characters} busy={runner.busy} onEdit={() => onEdit(goal)} onClose={() => close(goal)} />)}
                            </ul>
                        )}
                </>
            )}
        </QueryState>
    );
    return (
        <>
            <div className='goals-row'>
                <RulesetFilterSelect ruleset={ruleset} set={setRuleset} />
                {ruleset && <span className='goals-caption goals-secondary'>{text.rulesetFilterNote}</span>}
            </div>
            {results}
        </>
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

    const edit = (goal: GoldGoalProgress) => setDraft({
        goalId: goal.goalId,
        name: goal.name,
        target: copperToGoldText(goal.targetCopper),
        characterId: goal.characterId?.toString() ?? '',
        deadline: toDateInput(goal.deadline),
        paceWindowDays: String(goal.paceWindowDays),
        dailyMinutes: goal.dailyMinutes ? String(goal.dailyMinutes) : '',
    });

    const form = (
        <>
            {!formOnly && <h3 className='goals-h3'>{draft.goalId ? text.editTitle : text.setTitle}</h3>}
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
            {runner.error && <Message severity='error' text={runner.error} />}
        </>
    );

    if (formOnly) return form;

    return (
        <Surface as='section' aria-labelledby='gold-goals-title' className='goals-panel'>
            <h2 id='gold-goals-title' className='goals-h2'>{text.title}</h2>
            <p className='goals-body goals-secondary'>{text.intro}</p>
            <GoldGoalList workspaceId={workspaceId} characters={characters} runner={runner} onEdit={edit} />
            {form}
        </Surface>
    );
});
