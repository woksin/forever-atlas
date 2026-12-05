// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { panelPadding, stackedFormSx } from '../../Design/responsive';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { useCollectionKindLabels } from '../../Collections/Goals/collectionKindLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { label, useProgressionLabels } from '../../Progression/progressionShared';
import { DefineAccountGoal } from './Defining/Defining';
import { EditAccountGoal } from './Editing/Editing';
import { LinkAccountGoal } from './Linking/Linking';
import { RenameAccountGoal } from './Renaming/Renaming';
import { GoalMeasure } from './GoalMeasure';
import { GoalOptionsView, GoalView, flattenGoals, subtreeIds } from './goalTreeModel';
import { goalTreeText } from './goalTreeText';
import { GoalItemPicker } from './GoalItemPicker';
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

const retainedOption = (value: string | undefined, available: readonly string[] | undefined, label: string) =>
    value && !available?.includes(value) ? <MenuItem value={value}>{label}</MenuItem> : null;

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
}

/**
 * Authoring form for the goal tree. It only offers links to things the workspace already holds (gold goals,
 * observed factions and professions, collection targets); it never offers game data of its own.
 */
export const GoalForm = ({ workspaceId, mode, goals, options, characters, catalog, onDone }: GoalFormProps) => {
    const { form: text, measure: measureText, node } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const progression = useProgressionLabels();
    const collectionKinds = useCollectionKindLabels();
    const [define] = DefineAccountGoal.use();
    const [edit] = EditAccountGoal.use();
    const [rename] = RenameAccountGoal.use();
    const [link] = LinkAccountGoal.use();
    const runner = useCommandRunner();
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
                return rename.execute();
            }
            if (mode.kind === 'details') {
                edit.workspaceId = Guid.parse(workspaceId);
                edit.goalId = mode.goal.goalId;
                edit.target = target as typeof edit.target;
                edit.owners = draft.owners.map(id => Guid.parse(id));
                edit.keepDeadline = draft.deadline === toDateInput(mode.goal.deadline);
                edit.deadline = edit.keepDeadline ? undefined : fromDateInput(draft.deadline);
                return edit.execute();
            }
            const parentId = draft.parentId ? Guid.parse(draft.parentId) : undefined;
            const dependsOn = draft.dependsOn.map(id => Guid.parse(id));
            if (mode.kind === 'links') {
                link.workspaceId = Guid.parse(workspaceId);
                link.goalId = mode.goal.goalId;
                link.parentId = parentId;
                link.dependsOn = dependsOn;
                return link.execute();
            }
            define.workspaceId = Guid.parse(workspaceId);
            define.goalId = Guid.create();
            define.name = draft.name.trim();
            define.target = target as typeof define.target;
            define.owners = draft.owners.map(id => Guid.parse(id));
            define.deadline = fromDateInput(draft.deadline);
            define.parentId = parentId;
            define.dependsOn = dependsOn;
            return define.execute();
        }, text.saveFailed);
        if (done) onDone();
    };

    const title = mode.kind === 'rename' ? format.fill(text.renameTitle, { name: mode.goal.name })
        : mode.kind === 'links' ? format.fill(text.linksTitle, { name: mode.goal.name })
        : mode.kind === 'details' ? format.fill(text.editTitle, { name: mode.goal.name })
        : mode.parent ? format.fill(text.subGoalTitle, { name: mode.parent.name })
        : text.defineTitle;
    const multiple = { select: { multiple: true } };
    const indent = (depth: number, name: string) => `${'– '.repeat(depth)}${name}`;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='goal-form-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='h2' component='h2' id='goal-form-title'>{title}</Typography>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1.5, alignItems: 'flex-start', ...stackedFormSx }}>
                {(mode.kind === 'define' || mode.kind === 'rename') && (
                    <TextField size='small' label={text.name} value={draft.name} onChange={e => change({ name: e.target.value })} slotProps={{ htmlInput: { maxLength: 80 } }} sx={{ minWidth: 240 }} />
                )}
                {(mode.kind === 'define' || mode.kind === 'details') && (
                    <>
                        <TextField select size='small' label={text.measure} value={draft.measure} onChange={e => change({ measure: Number(e.target.value) as GoalMeasure, amount: '' })} sx={{ minWidth: 220 }}>
                            {measures.map(measure => <MenuItem key={measure} value={measure}>{measureText[measureKeys[measure]]}</MenuItem>)}
                        </TextField>
                        {draft.measure === GoalMeasure.gold && (
                            <TextField select size='small' label={text.goldGoal} value={draft.goldGoalId} onChange={e => change({ goldGoalId: e.target.value })} helperText={options?.goldGoals.length ? undefined : text.noGoldGoals} sx={{ minWidth: 200 }}>
                                {(options?.goldGoals ?? []).map(goal => <MenuItem key={goal.id.toString()} value={goal.id.toString()}>{goal.name}</MenuItem>)}
                                {retainedOption(retained?.goldGoalId, options?.goldGoals.map(goal => goal.id.toString()), editing?.subjectName ?? node.goldMissing)}
                            </TextField>
                        )}
                        {draft.measure === GoalMeasure.level && (
                            <TextField size='small' type='number' label={text.level} value={draft.amount} onChange={e => change({ amount: e.target.value })} slotProps={{ htmlInput: { min: 1 } }} sx={{ width: 160 }} />
                        )}
                        {draft.measure === GoalMeasure.reputation && (
                            <>
                                <TextField select size='small' label={text.faction} value={draft.factionId} onChange={e => change({ factionId: e.target.value })} helperText={options?.factions.length ? undefined : text.noFactions} sx={{ minWidth: 200 }}>
                                    {(options?.factions ?? []).map(faction => (
                                        <MenuItem key={faction.factionId} value={String(faction.factionId)}>{faction.name ?? format.fill(node.factionFallback, { id: faction.factionId })}</MenuItem>
                                    ))}
                                    {retainedOption(retained?.factionId, options?.factions.map(faction => String(faction.factionId)), editing?.subjectName ?? format.fill(node.factionFallback, { id: retained?.factionId ?? '' }))}
                                </TextField>
                                <TextField select size='small' label={text.standing} value={draft.standing} onChange={e => change({ standing: e.target.value })} sx={{ minWidth: 160 }}>
                                    {standingTargets.map(standing => <MenuItem key={standing} value={String(standing)}>{label(progression.standings, standing, node.unknownValue)}</MenuItem>)}
                                    {retainedOption(retained?.standing, standingTargets.map(String), label(progression.standings, Number(retained?.standing), node.unknownValue))}
                                </TextField>
                            </>
                        )}
                        {draft.measure === GoalMeasure.professionSkill && (
                            <>
                                <TextField select size='small' label={text.profession} value={draft.professionKey} onChange={e => change({ professionKey: e.target.value })} helperText={options?.professionKeys.length ? undefined : text.noProfessions} sx={{ minWidth: 200 }}>
                                    {(options?.professionKeys ?? []).map(key => <MenuItem key={key} value={key}>{key}</MenuItem>)}
                                    {retainedOption(retained?.professionKey, options?.professionKeys, retained?.professionKey ?? '')}
                                </TextField>
                                <TextField size='small' type='number' label={text.skill} value={draft.amount} onChange={e => change({ amount: e.target.value })} slotProps={{ htmlInput: { min: 1 } }} sx={{ width: 160 }} />
                            </>
                        )}
                        {draft.measure === GoalMeasure.itemsHeld && (
                            <>
                                <GoalItemPicker catalog={catalog} itemId={draft.itemId} onPick={itemId => change({ itemId })} />
                                <TextField size='small' type='number' label={text.itemId} value={draft.itemId} onChange={e => change({ itemId: e.target.value })} slotProps={{ htmlInput: { min: 1 } }} sx={{ width: 160 }} />
                                <TextField size='small' type='number' label={text.quantity} value={draft.amount} onChange={e => change({ amount: e.target.value })} slotProps={{ htmlInput: { min: 1 } }} sx={{ width: 180 }} />
                            </>
                        )}
                        {draft.measure === GoalMeasure.collection && (
                            <TextField select size='small' label={text.collectionTarget} value={draft.collection} onChange={e => change({ collection: e.target.value })} helperText={options?.collectionTargets.length ? undefined : text.noCollectionTargets} sx={{ minWidth: 220 }}>
                                {(options?.collectionTargets ?? []).map(option => (
                                    <MenuItem key={`${option.kind}:${option.collectibleId}`} value={`${option.kind}:${option.collectibleId}`}>{`${collectionKinds[option.kind]} #${option.collectibleId}`}</MenuItem>
                                ))}
                                {retainedOption(retained?.collection, options?.collectionTargets.map(option => `${option.kind}:${option.collectibleId}`), node.collectionMissing)}
                            </TextField>
                        )}
                        <TextField
                            select size='small' label={text.owners} value={draft.owners} slotProps={multiple}
                            onChange={e => change({ owners: e.target.value as unknown as string[] })}
                            helperText={needsOwner(draft.measure) ? text.ownersHelpRequired : text.ownersHelpOptional} sx={{ minWidth: 220 }}>
                            {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                            {retained?.owners.filter(id => !characters.options.some(option => option.id === id)).map(id => (
                                <MenuItem key={id} value={id}>{characters.nameOf(id)}</MenuItem>
                            ))}
                        </TextField>
                        <TextField size='small' type='date' label={text.deadlineOptional} value={draft.deadline} onChange={e => change({ deadline: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
                    </>
                )}
                {(mode.kind === 'define' || mode.kind === 'links') && (
                    <>
                        <TextField select size='small' label={text.parent} value={draft.parentId} onChange={e => change({ parentId: e.target.value })} sx={{ minWidth: 220 }}>
                            <MenuItem value=''>{text.noParent}</MenuItem>
                            {parentChoices.map(({ goal, depth }) => <MenuItem key={goal.goalId.toString()} value={goal.goalId.toString()}>{indent(depth, goal.name)}</MenuItem>)}
                        </TextField>
                        <TextField
                            select size='small' label={text.dependsOn} value={draft.dependsOn} slotProps={multiple}
                            onChange={e => change({ dependsOn: e.target.value as unknown as string[] })}
                            helperText={text.dependsOnHelp} sx={{ minWidth: 220 }}>
                            {dependencyChoices.map(({ goal, depth }) => <MenuItem key={goal.goalId.toString()} value={goal.goalId.toString()}>{indent(depth, goal.name)}</MenuItem>)}
                        </TextField>
                    </>
                )}
                <Button variant='contained' disabled={runner.busy || !valid} onClick={save}>
                    {mode.kind === 'rename' ? text.saveName : mode.kind === 'links' ? text.saveLinks : mode.kind === 'details' ? text.saveDetails : text.define}
                </Button>
                {(mode.kind !== 'define' || mode.parent) && <Button disabled={runner.busy} onClick={onDone}>{text.cancel}</Button>}
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
