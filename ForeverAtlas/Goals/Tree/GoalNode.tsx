// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { ProgressBar, Tag, type TagSeverity } from '@cratis/components/Display';
import { formatCopper, formatRelative } from '../../Design/format';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant } from '../../Farming/money';
import { GoldFeasibilityNote } from '../Gold/Feasibility/GoldFeasibility';
import { GoldGoalFeasibility } from '../Gold/Feasibility/Feasibility';
import { useCollectionKindLabels } from '../../Collections/Goals/collectionKindLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { label, useProgressionLabels } from '../../Progression/progressionShared';
import { GoalMeasure } from './GoalMeasure';
import type { GoalPace } from './Pace/GoalPace';
import { GoalPaceChip } from './Pace/GoalPaceChip';
import { GoalState } from './Overview/GoalState';
import { GoalStepKind } from './Overview/GoalStepKind';
import { AtlasLink } from '../../Design/AtlasLink';
import { GoalStepView, GoalView, shoppingListLink, stepLink } from './goalTreeModel';
import { goalTreeText } from './goalTreeText';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';
import '../Goals.css';

const stateKeys: Record<GoalState, 'unknown' | 'open' | 'reached' | 'markedDone'> = {
    [GoalState.unknown]: 'unknown',
    [GoalState.open]: 'open',
    [GoalState.reached]: 'reached',
    [GoalState.markedDone]: 'markedDone',
};

const stateSeverities: Record<GoalState, TagSeverity> = {
    [GoalState.unknown]: 'secondary',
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
    paceByGoal: ReadonlyMap<string, GoalPace>;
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
    return <li><AtlasLink to={to}>{format.fill(message, values)}</AtlasLink></li>;
};

const GoalDates = ({ deadline, lastEditedAt }: Pick<GoalView, 'deadline' | 'lastEditedAt'>) => {
    const { node: text } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    return <>
        {deadline && <p className='goals-body2'>{format.fill(text.deadline, { when: formatInstant(deadline, undefined, format.locale) })}</p>}
        {lastEditedAt && <span className='goals-caption goals-secondary'>{format.fill(text.lastEditedAt, { when: formatInstant(lastEditedAt, undefined, format.locale) })}</span>}
    </>;
};

/** One goal with its observed progress, next steps and sub-goals. All values come from the server. */
export const GoalNode = ({ goal, goals, visibleIds, itemNames, characters, workspaceId, actions, goldFeasibility, paceByGoal }: GoalNodeProps) => {
    const { node: text, state, bulk, step: stepText } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const progressLine = useProgressLine(itemNames);
    const locale = format.locale;
    const id = goal.goalId.toString();
    const children = goals.filter(candidate => candidate.parentId?.toString() === id &&
        (!visibleIds || visibleIds.has(candidate.goalId.toString())));
    const done = goal.state === GoalState.reached || goal.state === GoalState.markedDone;
    const pace = done ? undefined : paceByGoal.get(id);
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
        <li className='goals-node'>
            <div className='goals-card'>
                <div className='goals-row'>
                    {actions.selection && (
                        <Checkbox className='goals-checkbox' disabled={actions.busy} checked={actions.selection.has(id)} onChange={() => actions.selection?.toggle(id)}
                            aria-label={format.fill(bulk.select, { name: goal.name })} />
                    )}
                    <h3 className='goals-h6 goals-wrap'>{goal.name}<EntityCardTrigger entity={{ kind: 'goal', id: goal.goalId.toString() }} name={goal.name} /></h3>
                    <Tag severity={stateSeverities[goal.state]} value={stateLabel ?? ''} />
                    {goal.isOverdue && <Tag severity='danger' value={text.overdue} />}
                    <span className='goals-body goals-secondary'>{owners}</span>
                </div>
                <p className='goals-body'>{progressLine(goal)}</p>
                {percent !== undefined && <ProgressBar className='goals-progress' mode='determinate' showValue={false} value={percent} aria-label={format.fill(text.progressLabel, { name: goal.name, percent })} />}
                {perOwner && goal.owners.length > 1 && goal.observed != null && <span className='goals-caption goals-secondary'>{text.lowestOwner}</span>}
                {goal.unknownOwners > 0 && (
                    <span className='goals-caption goals-secondary'>
                        {format.fill(goal.unknownOwners === 1 ? text.unknownOwnersOne : text.unknownOwnersMany, { count: goal.unknownOwners })}
                        {goal.isLowerBound && ` ${text.lowerBound}`}
                    </span>
                )}
                {goal.oldestObservedAt && goal.target.measure !== GoalMeasure.collection && (
                    <span className='goals-caption goals-secondary'>{format.fill(text.oldestObservation, { when: formatRelative(goal.oldestObservedAt, undefined, locale) })}</span>
                )}
                {goal.markedDoneAt && <p className='goals-body2'>{format.fill(text.markedDoneAt, { when: formatRelative(goal.markedDoneAt, undefined, locale) })}</p>}
                <GoalDates deadline={goal.deadline} lastEditedAt={goal.lastEditedAt} />
                {pace && <GoalPaceChip pace={pace} measure={goal.target.measure} />}
                {feasibility && <GoldFeasibilityNote feasibility={feasibility} compact />}
                {waitingOn.length > 0 && <p className='goals-body2'>{format.fill(text.waitingOn, { goals: waitingOn.join(', ') })}</p>}
                {goal.children > 0 && (
                    <p className='goals-body2'>
                        {goal.openChildren === 0 && !done ? text.allSubGoalsDone : format.fill(text.subGoals, { open: goal.openChildren, total: goal.children })}
                    </p>
                )}
                {goal.isOpenLeaf && goal.waitingOn.length === 0 && (
                    <div>
                        <h4 className='goals-subtitle2'>{text.nextSteps}</h4>
                        {goal.nextSteps.length > 0 ? <ul className='goals-steps'>
                            {goal.nextSteps.map(step => <StepLine key={step.kind} step={step} characters={characters} workspaceId={workspaceId} />)}
                        </ul> : <p className='goals-body2 goals-secondary'>{text.noKnownStep}</p>}
                        {shoppingList && <AtlasLink to={shoppingList}>{stepText.shoppingList}</AtlasLink>}
                    </div>
                )}
                <div className='goals-actions'>
                    <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onAddSubGoal(goal)} aria-label={format.fill(text.addSubGoalLabel, { name: goal.name })}>{text.addSubGoal}</Button>
                    {goal.markedDoneAt
                        ? <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onMark(goal, false)} aria-label={format.fill(text.reopenLabel, { name: goal.name })}>{text.reopen}</Button>
                        : goal.state !== GoalState.reached && <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onMark(goal, true)} aria-label={format.fill(text.markDoneLabel, { name: goal.name })}>{text.markDone}</Button>}
                    <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onRename(goal)} aria-label={format.fill(text.renameLabel, { name: goal.name })}>{text.rename}</Button>
                    <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onEdit(goal)} aria-label={format.fill(text.editLabel, { name: goal.name })}>{text.edit}</Button>
                    <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onLinks(goal)} aria-label={format.fill(text.linksLabel, { name: goal.name })}>{text.links}</Button>
                    <Button type='button' variant='ghost' size='small' disabled={actions.busy} onClick={() => actions.onArchive(goal)} aria-label={format.fill(text.archiveLabel, { name: goal.name })}>{text.archive}</Button>
                </div>
            </div>
            {children.length > 0 && (
                <ul className='goals-node-children'>
                    {children.map(child => <GoalNode key={child.goalId.toString()} goal={child} goals={goals} visibleIds={visibleIds} itemNames={itemNames} characters={characters} workspaceId={workspaceId} actions={actions} goldFeasibility={goldFeasibility} paceByGoal={paceByGoal} />)}
                </ul>
            )}
        </li>
    );
};
