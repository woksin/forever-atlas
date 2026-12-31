// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Dropdown } from '@cratis/components/Dropdown';
import { Button, NumberInput, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCollectionKindLabels } from '../../Collections/Goals/collectionKindLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { FoldedSection } from '../../Design/FoldedSection';
import { isUnsavedDraft } from '../../Design/fold';
import { label, useProgressionLabels } from '../../Progression/progressionShared';
import { DefineAccountGoal } from './Defining/Defining';
import { EditAccountGoal } from './Editing/Editing';
import { LinkAccountGoal } from './Linking/Linking';
import { RenameAccountGoal } from './Renaming/Renaming';
import { GoalFormViewModel } from './GoalFormViewModel';
import { GoalMeasure } from './GoalMeasure';
import { GoalOptionsView, GoalView, flattenGoals, subtreeIds } from './goalTreeModel';
import { goalTreeText } from './goalTreeText';
import { GoalItemPicker } from './GoalItemPicker';
import { LabeledDropdown, type LabeledDropdownOption } from '../../Design/LabeledDropdown';
import '../../Design/LabeledField.css';
import '../Goals.css';
import type { GoalItems } from './useGoalItems';

/** The same controls are used to define a goal and to edit its details. */
export type GoalFormMode =
    | { kind: 'define'; parent?: GoalView }
    | { kind: 'rename'; goal: GoalView }
    | { kind: 'details'; goal: GoalView }
    | { kind: 'links'; goal: GoalView };

interface Draft {
    name: string;
    measure: GoalMeasure;
    goldGoalId: string;
    factionId: string;
    standing: string;
    professionKey: string;
    itemId: string;
    collection: string;
    amount: string;
    owners: string[];
    deadline: string;
    parentId: string;
    dependsOn: string[];
}

const measures = [GoalMeasure.manual, GoalMeasure.gold, GoalMeasure.level, GoalMeasure.reputation, GoalMeasure.professionSkill, GoalMeasure.itemsHeld, GoalMeasure.collection, GoalMeasure.subGoals];
const measureKeys: Record<GoalMeasure, 'manual' | 'gold' | 'level' | 'reputation' | 'professionSkill' | 'itemsHeld' | 'collection' | 'subGoals'> = {
    [GoalMeasure.manual]: 'manual',
    [GoalMeasure.gold]: 'gold',
    [GoalMeasure.level]: 'level',
    [GoalMeasure.reputation]: 'reputation',
    [GoalMeasure.professionSkill]: 'professionSkill',
    [GoalMeasure.itemsHeld]: 'itemsHeld',
    [GoalMeasure.collection]: 'collection',
    [GoalMeasure.subGoals]: 'subGoals',
};

// Standings a goal can aim for: Friendly to Exalted, as the reputation goals of Progression offer.
const standingTargets = [5, 6, 7, 8];

const toDateInput = (value?: Date | string | null): string => {
    if (!value) return '';
    const date = new Date(value);
    const pad = (part: number) => String(part).padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
};

const inputText = (value: { toString(): string } | null | undefined, fallback = '') => value?.toString() ?? fallback;

const targetDraft = (target?: GoalView['target']) => {
    const source: Partial<GoalView['target']> = target ?? {};
    const { measure = GoalMeasure.manual, goldGoalId, factionId, standing, professionKey, itemId, collectionKind, collectibleId, amount } = source;
    return {
        measure,
        goldGoalId: inputText(goldGoalId),
        factionId: inputText(factionId),
        standing: inputText(standing, '8'),
        professionKey: inputText(professionKey),
        itemId: inputText(itemId),
        collection: collectionKind != null && collectibleId != null ? `${collectionKind}:${collectibleId}` : '',
        amount: inputText(amount),
    };
};

const draftFor = (mode: GoalFormMode): Draft => {
    const goal = mode.kind === 'define' ? undefined : mode.goal;
    const draft: Draft = {
        name: inputText(goal?.name),
        ...targetDraft(mode.kind === 'details' ? mode.goal.target : undefined),
        owners: [],
        deadline: '',
        parentId: inputText(goal?.parentId),
        dependsOn: (goal?.dependsOn ?? []).map(String),
    };
    if (mode.kind === 'define' && mode.parent) return { ...draft, parentId: String(mode.parent.goalId), owners: mode.parent.owners.map(String) };
    if (mode.kind === 'details') return { ...draft, owners: mode.goal.owners.map(String), deadline: toDateInput(mode.goal.deadline) };
    return draft;
};

interface WholeNumberFieldProps {
    label: string;
    value: string;
    onChange: (value: string) => void;
    width: number;
}

/** A whole number of at least one, held as the draft's text: empty while unanswered. */
const WholeNumberField = ({ label, value, onChange, width }: WholeNumberFieldProps) => {
    const id = useId();
    const parsed = Number(value);
    return (
        <div className='goals-field goals-field--compact' style={{ inlineSize: width }}>
            <label htmlFor={id} className='goals-field__label'>{label}</label>
            <NumberInput id={id} maximumFractionDigits={20} useGrouping={false} invalid={value.trim() !== '' && wholeNumber(value) === undefined}
                value={value.trim() === '' || Number.isNaN(parsed) ? null : parsed} onChange={next => onChange(next === null ? '' : String(next))} />
        </div>
    );
};

/** An optional calendar day, held as ISO date text (`YYYY-MM-DD`), empty for none. */
const DeadlineField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    return (
        <div className='goals-field goals-field--compact'>
            <label htmlFor={id} className='goals-field__label'>{label}</label>
            <input id={id} type='date' value={value} onChange={event => onChange(event.target.value)} />
        </div>
    );
};

interface MultiChoiceProps {
    label: string;
    help: string;
    value: string[];
    options: readonly LabeledDropdownOption<string>[];
    onChange: (value: string[]) => void;
}

/** Several values from a known set: a visible label, a multiple Components Dropdown and help text, wired by id. */
const MultiChoice = ({ label, help, value, options, onChange }: MultiChoiceProps) => {
    const id = useId();
    return (
        <div className='labeled-field goals-multichoice' data-kind='dropdown'>
            <label id={`${id}-label`} htmlFor={id}>{label}</label>
            <Dropdown<string[]> id={id} aria-labelledby={`${id}-label`} aria-describedby={`${id}-help`} multiple placeholder=''
                value={value} onChange={next => onChange(next ?? [])} options={[...options]} optionValue='value' optionLabel='label' />
            <small id={`${id}-help`} className='labeled-field__help'>{help}</small>
        </div>
    );
};

const retainedOption = (value: string | undefined, available: readonly string[] | undefined, label: string): LabeledDropdownOption<string>[] =>
    value && !available?.includes(value) ? [{ value, label }] : [];

/** The end of the chosen local day, so a deadline of "the 12th" includes the 12th. */
const fromDateInput = (text: string): Date | undefined => {
    if (!text) return undefined;
    const value = new Date(`${text}T23:59:59`);
    return Number.isNaN(value.getTime()) ? undefined : value;
};

const wholeNumber = (text: string): number | undefined => {
    const value = Number(text);
    return text.trim() !== '' && Number.isInteger(value) && value >= 1 ? value : undefined;
};

/** The measure's fields as the command's target, or undefined while they are incomplete. */
const targetOf = (draft: Draft) => {
    const amount = wholeNumber(draft.amount);
    switch (draft.measure) {
        case GoalMeasure.manual:
        case GoalMeasure.subGoals: return { measure: draft.measure };
        case GoalMeasure.gold: return draft.goldGoalId ? { measure: draft.measure, goldGoalId: Guid.parse(draft.goldGoalId) } : undefined;
        case GoalMeasure.level: return amount ? { measure: draft.measure, amount } : undefined;
        case GoalMeasure.reputation: return draft.factionId ? { measure: draft.measure, factionId: Number(draft.factionId), standing: Number(draft.standing) } : undefined;
        case GoalMeasure.professionSkill: return draft.professionKey && amount ? { measure: draft.measure, professionKey: draft.professionKey, amount } : undefined;
        case GoalMeasure.itemsHeld: {
            const itemId = wholeNumber(draft.itemId);
            return itemId && amount ? { measure: draft.measure, itemId, amount } : undefined;
        }
        case GoalMeasure.collection: {
            const [kind, id] = draft.collection.split(':');
            return draft.collection ? { measure: draft.measure, collectionKind: Number(kind), collectibleId: Number(id) } : undefined;
        }
        default: return undefined;
    }
};

const needsOwner = (measure: GoalMeasure) => measure === GoalMeasure.level || measure === GoalMeasure.reputation || measure === GoalMeasure.professionSkill;

interface GoalFormProps {
    workspaceId: string;
    mode: GoalFormMode;
    goals: readonly GoalView[];
    options?: GoalOptionsView;
    characters: CharacterNames;
    catalog: GoalItems;
    onDone: () => void;
    /** Open without being asked: no goal exists yet, or an address asked to edit one. */
    opensItself: boolean;
    choice: boolean | undefined;
    onChoose: (open: boolean) => void;
}

/**
 * Authoring form for the goal tree. It only offers links to things the workspace already holds (gold goals,
 * observed factions and professions, collection targets); it never offers game data of its own.
 */
export const GoalForm = withViewModel<GoalFormViewModel, GoalFormProps>(GoalFormViewModel, ({ viewModel: runner, props: { workspaceId, mode, goals, options, characters, catalog, onDone, opensItself, choice, onChoose } }) => {
    const { form: text, measure: measureText, node } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const progression = useProgressionLabels();
    const collectionKinds = useCollectionKindLabels();
    const [define] = DefineAccountGoal.use();
    const [edit] = EditAccountGoal.use();
    const [rename] = RenameAccountGoal.use();
    const [link] = LinkAccountGoal.use();
    const nameId = useId();
    const [draft, setDraft] = useState<Draft>(() => draftFor(mode));
    const change = (patch: Partial<Draft>) => setDraft(current => ({ ...current, ...patch }));

    const editing = mode.kind === 'define' ? undefined : mode.goal;
    // A goal can neither sit under nor wait on itself, and cannot sit under its own sub-goals.
    const own = editing ? subtreeIds(goals, editing.goalId.toString()) : new Set<string>();
    const flat = flattenGoals(goals);
    const parentChoices = flat.filter(entry => !own.has(entry.goal.goalId.toString()));
    const dependencyChoices = flat.filter(entry => entry.goal.goalId.toString() !== editing?.goalId.toString());

    const retained = mode.kind === 'details' ? draftFor(mode) : undefined;
    const target = targetOf(draft);
    const validDetails = !!target && (!needsOwner(draft.measure) || draft.owners.length > 0);
    const hasName = !!draft.name.trim();
    const valid = { define: hasName && validDetails, rename: hasName, details: validDetails, links: true }[mode.kind];

    const save = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            if (mode.kind === 'rename') {
                rename.workspaceId = Guid.parse(workspaceId);
                rename.goalId = mode.goal.goalId;
                rename.name = draft.name.trim();
                return rename;
            }
            if (mode.kind === 'details') {
                edit.workspaceId = Guid.parse(workspaceId);
                edit.goalId = mode.goal.goalId;
                edit.target = target as typeof edit.target;
                edit.owners = draft.owners.map(id => Guid.parse(id));
                edit.keepDeadline = draft.deadline === toDateInput(mode.goal.deadline);
                edit.deadline = edit.keepDeadline ? undefined : fromDateInput(draft.deadline);
                return edit;
            }
            const parentId = draft.parentId ? Guid.parse(draft.parentId) : undefined;
            const dependsOn = draft.dependsOn.map(id => Guid.parse(id));
            if (mode.kind === 'links') {
                link.workspaceId = Guid.parse(workspaceId);
                link.goalId = mode.goal.goalId;
                link.parentId = parentId;
                link.dependsOn = dependsOn;
                return link;
            }
            define.workspaceId = Guid.parse(workspaceId);
            define.goalId = Guid.create();
            define.name = draft.name.trim();
            define.target = target as typeof define.target;
            define.owners = draft.owners.map(id => Guid.parse(id));
            define.deadline = fromDateInput(draft.deadline);
            define.parentId = parentId;
            define.dependsOn = dependsOn;
            return define;
        }, text.saveFailed);
        if (done) onDone();
    };

    const title = mode.kind === 'rename' ? format.fill(text.renameTitle, { name: mode.goal.name })
        : mode.kind === 'links' ? format.fill(text.linksTitle, { name: mode.goal.name })
        : mode.kind === 'details' ? format.fill(text.editTitle, { name: mode.goal.name })
        : mode.parent ? format.fill(text.subGoalTitle, { name: mode.parent.name })
        : text.defineTitle;
    const indent = (depth: number, name: string) => `${'– '.repeat(depth)}${name}`;
    const failed = !!runner.error || (draft.measure === GoalMeasure.itemsHeld && !!catalog.error);
    const sign = failed ? 'problem' : isUnsavedDraft(draft, [draftFor(mode)]) ? 'unsaved' : undefined;

    return (
        <Surface as='section' aria-labelledby='goal-form-title' className='goals-panel'>
            <FoldedSection title={title} titleId='goal-form-title' level='h2' choice={choice} onChoose={onChoose} hasData={opensItself} sign={sign}
                className='goals-fold' titleClassName='goals-h2'>
                {/* Once the user is in the form, arriving data must not close it. */}
                <div className='goals-column goals-column--gap-1' onFocusCapture={() => onChoose(true)}>
                    <div className='goals-form'>
                        {(mode.kind === 'define' || mode.kind === 'rename') && (
                            <div className='goals-field'>
                                <label htmlFor={nameId} className='goals-field__label'>{text.name}</label>
                                <TextInput id={nameId} value={draft.name} onChange={name => change({ name })} maxLength={80} />
                            </div>
                        )}
                        {(mode.kind === 'define' || mode.kind === 'details') && (
                            <>
                                <LabeledDropdown width='220px' label={text.measure} value={String(draft.measure)} onChange={next => change({ measure: Number(next) as GoalMeasure, amount: '' })}
                                    options={measures.map(measure => ({ value: String(measure), label: measureText[measureKeys[measure]] }))} />
                                {draft.measure === GoalMeasure.gold && (
                                    <LabeledDropdown width='220px' label={text.goldGoal} value={draft.goldGoalId} onChange={goldGoalId => change({ goldGoalId })} help={options?.goldGoals.length ? undefined : text.noGoldGoals}
                                        options={[
                                            ...(options?.goldGoals ?? []).map(goal => ({ value: goal.id.toString(), label: goal.name })),
                                            ...retainedOption(retained?.goldGoalId, options?.goldGoals.map(goal => goal.id.toString()), editing?.subjectName ?? node.goldMissing),
                                        ]} />
                                )}
                                {draft.measure === GoalMeasure.level && (
                                    <WholeNumberField label={text.level} value={draft.amount} onChange={amount => change({ amount })} width={160} />
                                )}
                                {draft.measure === GoalMeasure.reputation && (
                                    <>
                                        <LabeledDropdown width='220px' label={text.faction} value={draft.factionId} onChange={factionId => change({ factionId })} help={options?.factions.length ? undefined : text.noFactions}
                                            options={[
                                                ...(options?.factions ?? []).map(faction => ({ value: String(faction.factionId), label: faction.name ?? format.fill(node.factionFallback, { id: faction.factionId }) })),
                                                ...retainedOption(retained?.factionId, options?.factions.map(faction => String(faction.factionId)), editing?.subjectName ?? format.fill(node.factionFallback, { id: retained?.factionId ?? '' })),
                                            ]} />
                                        <LabeledDropdown width='220px' label={text.standing} value={draft.standing} onChange={standing => change({ standing })}
                                            options={[
                                                ...standingTargets.map(standing => ({ value: String(standing), label: label(progression.standings, standing, node.unknownValue) })),
                                                ...retainedOption(retained?.standing, standingTargets.map(String), label(progression.standings, Number(retained?.standing), node.unknownValue)),
                                            ]} />
                                    </>
                                )}
                                {draft.measure === GoalMeasure.professionSkill && (
                                    <>
                                        <LabeledDropdown width='220px' label={text.profession} value={draft.professionKey} onChange={professionKey => change({ professionKey })} help={options?.professionKeys.length ? undefined : text.noProfessions}
                                            options={[
                                                ...(options?.professionKeys ?? []).map(key => ({ value: key, label: key })),
                                                ...retainedOption(retained?.professionKey, options?.professionKeys, retained?.professionKey ?? ''),
                                            ]} />
                                        <WholeNumberField label={text.skill} value={draft.amount} onChange={amount => change({ amount })} width={160} />
                                    </>
                                )}
                                {draft.measure === GoalMeasure.itemsHeld && (
                                    <>
                                        <GoalItemPicker catalog={catalog} itemId={draft.itemId} onPick={itemId => change({ itemId })} />
                                        <WholeNumberField label={text.itemId} value={draft.itemId} onChange={itemId => change({ itemId })} width={160} />
                                        <WholeNumberField label={text.quantity} value={draft.amount} onChange={amount => change({ amount })} width={180} />
                                    </>
                                )}
                                {draft.measure === GoalMeasure.collection && (
                                    <LabeledDropdown width='220px' label={text.collectionTarget} value={draft.collection} onChange={collection => change({ collection })} help={options?.collectionTargets.length ? undefined : text.noCollectionTargets}
                                        options={[
                                            ...(options?.collectionTargets ?? []).map(option => ({ value: `${option.kind}:${option.collectibleId}`, label: `${collectionKinds[option.kind]} #${option.collectibleId}` })),
                                            ...retainedOption(retained?.collection, options?.collectionTargets.map(option => `${option.kind}:${option.collectibleId}`), node.collectionMissing),
                                        ]} />
                                )}
                                <MultiChoice label={text.owners} value={draft.owners} onChange={owners => change({ owners })}
                                    help={needsOwner(draft.measure) ? text.ownersHelpRequired : text.ownersHelpOptional}
                                    options={[
                                        ...characters.options.map(option => ({ value: option.id, label: option.name })),
                                        ...(retained?.owners.filter(id => !characters.options.some(option => option.id === id)).map(id => ({ value: id, label: characters.nameOf(id) })) ?? []),
                                    ]} />
                                <DeadlineField label={text.deadlineOptional} value={draft.deadline} onChange={deadline => change({ deadline })} />
                            </>
                        )}
                        {(mode.kind === 'define' || mode.kind === 'links') && (
                            <>
                                <LabeledDropdown width='220px' label={text.parent} value={draft.parentId} onChange={parentId => change({ parentId })}
                                    options={[{ value: '', label: text.noParent }, ...parentChoices.map(({ goal, depth }) => ({ value: goal.goalId.toString(), label: indent(depth, goal.name) }))]} />
                                <MultiChoice label={text.dependsOn} value={draft.dependsOn} onChange={dependsOn => change({ dependsOn })} help={text.dependsOnHelp}
                                    options={dependencyChoices.map(({ goal, depth }) => ({ value: goal.goalId.toString(), label: indent(depth, goal.name) }))} />
                            </>
                        )}
                        <Button type='button' variant='solid' disabled={runner.busy || !valid} onClick={save}>
                            {mode.kind === 'rename' ? text.saveName : mode.kind === 'links' ? text.saveLinks : mode.kind === 'details' ? text.saveDetails : text.define}
                        </Button>
                        {(mode.kind !== 'define' || mode.parent) && <Button type='button' variant='ghost' disabled={runner.busy} onClick={onDone}>{text.cancel}</Button>}
                    </div>
                    {runner.error && <Message severity='error' text={runner.error} />}
                </div>
            </FoldedSection>
        </Surface>
    );
});
