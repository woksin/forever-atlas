// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Checkbox, Chip, LinearProgress, Link, Paper, Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../Design/format';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant } from '../../Farming/money';
import { GoldFeasibilityNote } from '../Gold/Feasibility/GoldFeasibility';
import { GoldGoalFeasibility } from '../Gold/Feasibility/Feasibility';
import { useCollectionKindLabels } from '../../Collections/Goals/collectionKindLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { label, useProgressionLabels } from '../../Progression/progressionShared';
import { GoalMeasure } from './GoalMeasure';
import { GoalState } from './Overview/GoalState';
import { GoalStepKind } from './Overview/GoalStepKind';
import { GoalStepView, GoalView, shoppingListLink, stepLink } from './goalTreeModel';
import { goalTreeText } from './goalTreeText';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';

const stateKeys: Record<GoalState, 'unknown' | 'open' | 'reached' | 'markedDone'> = {
    [GoalState.unknown]: 'unknown',
    [GoalState.open]: 'open',
    [GoalState.reached]: 'reached',
    [GoalState.markedDone]: 'markedDone',
};

const stateColors: Record<GoalState, 'default' | 'success' | 'info'> = {
    [GoalState.unknown]: 'default',
    [GoalState.open]: 'info',
    [GoalState.reached]: 'success',
    [GoalState.markedDone]: 'success',
};

export interface GoalNodeActions {
    busy: boolean;
    onAddSubGoal: (goal: GoalView) => void;
    onRename: (goal: GoalView) => void;
    onEdit: (goal: GoalView) => void;
    onLinks: (goal: GoalView) => void;
    onMark: (goal: GoalView, completed: boolean) => void;
    onArchive: (goal: GoalView) => void;
    /** The goals ticked for a bulk change. Every goal is the player's own statement, so every goal can be ticked. */
    selection?: { has: (goalId: string) => boolean; toggle: (goalId: string) => void };
}

interface GoalNodeProps {
    goal: GoalView;
    goals: readonly GoalView[];
    visibleIds?: ReadonlySet<string>;
    itemNames: ReadonlyMap<number, string>;
    characters: CharacterNames;
    workspaceId: string;
    actions: GoalNodeActions;
    /** Deadline feasibility of gold goals by gold goal id; absent for goals without one. */
    goldFeasibility?: ReadonlyMap<string, GoldGoalFeasibility>;
}

/** What the goal asks for and what was observed, in words. Unknown values read "unknown", never zero. */
const useProgressLine = (itemNames: ReadonlyMap<number, string>) => {
    const { node: text } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const progression = useProgressionLabels();
    const collectionKinds = useCollectionKindLabels();
    const amount = (value: number | undefined | null) => value == null ? text.unknownValue : format.number(value);
    return (goal: GoalView): string => {
        const target = goal.target;
        switch (target.measure) {
            case GoalMeasure.subGoals: return text.subGoalsMeasure;
            case GoalMeasure.gold:
                return goal.subjectMissing ? text.goldMissing : format.fill(text.gold, {
                    name: goal.subjectName ?? '',
                    observed: goal.observed == null ? text.unknownValue : formatCopper(goal.observed, format.locale),
                    target: goal.required == null ? text.unknownValue : formatCopper(goal.required, format.locale),
                });
            case GoalMeasure.level:
                return format.fill(text.level, { observed: amount(goal.observed), required: amount(goal.required) });
            case GoalMeasure.reputation:
                return format.fill(text.reputation, {
                    faction: goal.subjectName ?? format.fill(text.factionFallback, { id: target.factionId ?? 0 }),
                    observed: goal.observed == null ? text.unknownValue : label(progression.standings, goal.observed, text.unknownValue),
                    required: label(progression.standings, goal.required, text.unknownValue),
                });
            case GoalMeasure.professionSkill:
                return format.fill(text.profession, { profession: target.professionKey ?? '', observed: amount(goal.observed), required: amount(goal.required) });
            case GoalMeasure.itemsHeld: {
                const item = (target.itemId == null ? undefined : itemNames.get(target.itemId)) ?? `#${target.itemId ?? ''}`;
                return format.fill(text.items, { item, observed: amount(goal.observed), required: amount(goal.required) });
            }
            case GoalMeasure.collection:
                return goal.subjectMissing ? text.collectionMissing : format.fill(text.collection, {
                    kind: target.collectionKind == null ? '' : collectionKinds[target.collectionKind],
                    id: `#${target.collectibleId ?? ''}`,
                    status: goal.observed ? text.collectionAcquired : text.collectionOpen,
                });
            default:
                return text.manual;
        }
    };
};

const StepLine = ({ step, characters, workspaceId }: { step: GoalStepView; characters: CharacterNames; workspaceId: string }) => {
    const { step: text } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const values = {
        name: step.name ?? '',
        from: step.fromCharacterId ? characters.nameOf(step.fromCharacterId) : '',
        character: step.characterId ? characters.nameOf(step.characterId) : '',
        amount: step.amount?.toLocaleString(format.locale) ?? '',
    };
    const message = (() => {
        switch (step.kind) {
            case GoalStepKind.shoppingNeed: return text.shoppingNeed;
            case GoalStepKind.mailRoute: return text.mailRoute;
            case GoalStepKind.restockTarget: return text.restockTarget;
            case GoalStepKind.recipe: return text.recipe;
            case GoalStepKind.productionPlan: return text.productionPlan;
            case GoalStepKind.farmRoute: return text.farmRoute;
            default: return null;
        }
    })();
    const to = stepLink(step, workspaceId);
    if (!message || !to) return null;
    return <li><Link component={RouterLink} to={to}>{format.fill(message, values)}</Link></li>;
};

const GoalDates = ({ deadline, lastEditedAt }: Pick<GoalView, 'deadline' | 'lastEditedAt'>) => {
    const { node: text } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    return <>
        {deadline && <Typography variant='body2'>{format.fill(text.deadline, { when: formatInstant(deadline, undefined, format.locale) })}</Typography>}
        {lastEditedAt && <Typography variant='caption' color='text.secondary'>{format.fill(text.lastEditedAt, { when: formatInstant(lastEditedAt, undefined, format.locale) })}</Typography>}
    </>;
};

/** One goal with its observed progress, next steps and sub-goals. All values come from the server. */
export const GoalNode = ({ goal, goals, visibleIds, itemNames, characters, workspaceId, actions, goldFeasibility }: GoalNodeProps) => {
    const { node: text, state, bulk, step: stepText } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const progressLine = useProgressLine(itemNames);
    const locale = format.locale;
    const id = goal.goalId.toString();
    const children = goals.filter(candidate => candidate.parentId?.toString() === id &&
        (!visibleIds || visibleIds.has(candidate.goalId.toString())));
    const done = goal.state === GoalState.reached || goal.state === GoalState.markedDone;
    const feasibility = !done && goal.target.measure === GoalMeasure.gold && goal.target.goldGoalId
        ? goldFeasibility?.get(goal.target.goldGoalId.toString())
        : undefined;
    const measured = goal.target.measure !== GoalMeasure.manual && goal.target.measure !== GoalMeasure.collection && goal.target.measure !== GoalMeasure.subGoals;
    const stateLabel = goal.state === GoalState.reached && goal.target.measure === GoalMeasure.subGoals
        ? state.subGoalsDone : state[stateKeys[goal.state]];
    const percent = measured && goal.observed != null && goal.required != null && goal.required > 0
        ? Math.min(100, Math.floor((goal.observed / goal.required) * 100))
        : undefined;
    const perOwner = goal.target.measure === GoalMeasure.level || goal.target.measure === GoalMeasure.reputation || goal.target.measure === GoalMeasure.professionSkill;
    const shoppingList = shoppingListLink(goal, workspaceId);
    const owners = goal.owners.length === 0 ? text.wholeWorkspace : goal.owners.map(owner => characters.nameOf(owner)).join(', ');
    const waitingOn = goal.waitingOn
        .map(waiting => goals.find(candidate => candidate.goalId.toString() === waiting.toString())?.name)
        .filter((name): name is string => !!name);
    return (
        <Box component='li' sx={{ listStyle: 'none' }}>
            <Paper variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.75 }}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                    {actions.selection && (
                        <Checkbox size='small' sx={{ p: 0.25 }} disabled={actions.busy} checked={actions.selection.has(id)} onChange={() => actions.selection?.toggle(id)}
                            slotProps={{ input: { 'aria-label': format.fill(bulk.select, { name: goal.name }) } }} />
                    )}
                    <Typography variant='h6' component='h3' sx={{ overflowWrap: 'anywhere' }}>{goal.name}<EntityCardTrigger entity={{ kind: 'goal', id: goal.goalId.toString() }} name={goal.name} /></Typography>
                    <Chip size='small' color={stateColors[goal.state]} variant={goal.state === GoalState.markedDone ? 'outlined' : 'filled'} label={stateLabel ?? ''} />
                    {goal.isOverdue && <Chip size='small' color='error' label={text.overdue} />}
                    <Typography color='text.secondary'>{owners}</Typography>
                </Box>
                <Typography>{progressLine(goal)}</Typography>
                {percent !== undefined && <LinearProgress variant='determinate' value={percent} aria-label={format.fill(text.progressLabel, { name: goal.name, percent })} />}
                {perOwner && goal.owners.length > 1 && goal.observed != null && <Typography variant='caption' color='text.secondary'>{text.lowestOwner}</Typography>}
                {goal.unknownOwners > 0 && (
                    <Typography variant='caption' color='text.secondary'>
                        {format.fill(goal.unknownOwners === 1 ? text.unknownOwnersOne : text.unknownOwnersMany, { count: goal.unknownOwners })}
                        {goal.isLowerBound && ` ${text.lowerBound}`}
                    </Typography>
                )}
                {goal.oldestObservedAt && goal.target.measure !== GoalMeasure.collection && (
                    <Typography variant='caption' color='text.secondary'>{format.fill(text.oldestObservation, { when: formatRelative(goal.oldestObservedAt, undefined, locale) })}</Typography>
                )}
                {goal.markedDoneAt && <Typography variant='body2'>{format.fill(text.markedDoneAt, { when: formatRelative(goal.markedDoneAt, undefined, locale) })}</Typography>}
                <GoalDates deadline={goal.deadline} lastEditedAt={goal.lastEditedAt} />
                {feasibility && <GoldFeasibilityNote feasibility={feasibility} compact />}
                {waitingOn.length > 0 && <Typography variant='body2'>{format.fill(text.waitingOn, { goals: waitingOn.join(', ') })}</Typography>}
                {goal.children > 0 && (
                    <Typography variant='body2'>
                        {goal.openChildren === 0 && !done ? text.allSubGoalsDone : format.fill(text.subGoals, { open: goal.openChildren, total: goal.children })}
                    </Typography>
                )}
                {goal.isOpenLeaf && goal.waitingOn.length === 0 && (
                    <Box>
                        <Typography variant='subtitle2' component='h4'>{text.nextSteps}</Typography>
                        {goal.nextSteps.length > 0 ? <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
                            {goal.nextSteps.map(step => <StepLine key={step.kind} step={step} characters={characters} workspaceId={workspaceId} />)}
                        </Box> : <Typography variant='body2' color='text.secondary'>{text.noKnownStep}</Typography>}
                        {shoppingList && <Link component={RouterLink} variant='body2' to={shoppingList}>{stepText.shoppingList}</Link>}
                    </Box>
                )}
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                    <Button size='small' disabled={actions.busy} onClick={() => actions.onAddSubGoal(goal)} aria-label={format.fill(text.addSubGoalLabel, { name: goal.name })}>{text.addSubGoal}</Button>
                    {goal.markedDoneAt
                        ? <Button size='small' disabled={actions.busy} onClick={() => actions.onMark(goal, false)} aria-label={format.fill(text.reopenLabel, { name: goal.name })}>{text.reopen}</Button>
                        : goal.state !== GoalState.reached && <Button size='small' disabled={actions.busy} onClick={() => actions.onMark(goal, true)} aria-label={format.fill(text.markDoneLabel, { name: goal.name })}>{text.markDone}</Button>}
                    <Button size='small' disabled={actions.busy} onClick={() => actions.onRename(goal)} aria-label={format.fill(text.renameLabel, { name: goal.name })}>{text.rename}</Button>
                    <Button size='small' disabled={actions.busy} onClick={() => actions.onEdit(goal)} aria-label={format.fill(text.editLabel, { name: goal.name })}>{text.edit}</Button>
                    <Button size='small' disabled={actions.busy} onClick={() => actions.onLinks(goal)} aria-label={format.fill(text.linksLabel, { name: goal.name })}>{text.links}</Button>
                    <Button size='small' disabled={actions.busy} onClick={() => actions.onArchive(goal)} aria-label={format.fill(text.archiveLabel, { name: goal.name })}>{text.archive}</Button>
                </Box>
            </Paper>
            {children.length > 0 && (
                <Box component='ul' sx={{ m: 0, mt: 1, pl: { xs: 1.5, sm: 3 }, display: 'flex', flexDirection: 'column', gap: 1, borderLeft: 1, borderColor: 'divider' }}>
                    {children.map(child => <GoalNode key={child.goalId.toString()} goal={child} goals={goals} visibleIds={visibleIds} itemNames={itemNames} characters={characters} workspaceId={workspaceId} actions={actions} goldFeasibility={goldFeasibility} />)}
                </Box>
            )}
        </Box>
    );
};
