// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { GoalMeasure } from './GoalMeasure';
import { GoalTreeInWorkspace } from './Overview/Overview';
import { GoalStepKind } from './Overview/GoalStepKind';

export type GoalTreeView = ReturnType<typeof GoalTreeInWorkspace.use>[0]['data'][number];
export type GoalView = GoalTreeView['goals'][number];
export type GoalStepView = GoalView['nextSteps'][number];
export type GoalOptionsView = GoalTreeView['options'];

/** The existing page and the identity of the exact row to reveal there. */
export const stepLink = (step: GoalStepView, workspaceId: string): string | undefined => {
    const link = (path: string, target: Record<string, string>) => `${path}?${new URLSearchParams({ workspace: workspaceId, ...target })}`;
    switch (step.kind) {
        case GoalStepKind.mailRoute:
            return step.itemId != null && step.fromCharacterId && step.characterId && step.ruleId ? link('/inventory', {
                tab: 'routing', itemId: String(step.itemId), source: String(step.fromCharacterId), destination: String(step.characterId), rule: String(step.ruleId),
            }) : undefined;
        case GoalStepKind.restockTarget:
            return step.itemId != null && step.characterId ? link('/inventory', {
                tab: 'restock', character: String(step.characterId), itemId: String(step.itemId),
            }) : undefined;
        case GoalStepKind.shoppingNeed:
        case GoalStepKind.productionPlan:
            return step.planId && step.revision && step.stepIndex != null ? link(`/workshop/plans/${step.planId}`, {
                revision: String(step.revision), step: String(step.stepIndex),
            }) : undefined;
        case GoalStepKind.recipe:
            return step.recipeId != null && step.characterId ? link('/workshop', {
                recipe: String(step.recipeId), crafter: String(step.characterId),
            }) : undefined;
        case GoalStepKind.farmRoute:
            return step.routeId ? link('/farming', { route: String(step.routeId) }) : undefined;
        default: return undefined;
    }
};

/** The saved plan page holding the goal's shopping list, from a shopping-need or plan step that already carries the plan; none otherwise. */
export const shoppingListLink = (goal: GoalView, workspaceId: string): string | undefined => {
    const step = goal.nextSteps.find(candidate => (candidate.kind === GoalStepKind.shoppingNeed || candidate.kind === GoalStepKind.productionPlan)
        && candidate.planId && candidate.revision);
    return step ? `/workshop/plans/${step.planId}?${new URLSearchParams({ workspace: workspaceId, revision: String(step.revision) })}` : undefined;
};

/** Goals in tree order (parents before their sub-goals) with their depth, for pickers. */
export const flattenGoals = (goals: readonly GoalView[]): { goal: GoalView; depth: number }[] => {
    const flat: { goal: GoalView; depth: number }[] = [];
    const visit = (parentId: string | undefined, depth: number) => {
        for (const goal of goals) {
            if ((goal.parentId?.toString() ?? undefined) !== parentId) continue;
            flat.push({ goal, depth });
            visit(goal.goalId.toString(), depth + 1);
        }
    };
    visit(undefined, 0);
    return flat;
};

/** The goal and every goal below it, as identity strings. */
export const subtreeIds = (goals: readonly GoalView[], rootId: string): Set<string> => {
    const found = new Set([rootId]);
    let grew = true;
    while (grew) {
        grew = false;
        for (const goal of goals) {
            const parent = goal.parentId?.toString();
            if (parent && found.has(parent) && !found.has(goal.goalId.toString())) {
                found.add(goal.goalId.toString());
                grew = true;
            }
        }
    }
    return found;
};

/** Keep each matching goal and its ancestor path so that the filtered tree still has roots. */
export const goalIdsWithAncestors = (goals: readonly GoalView[], matches: (goal: GoalView) => boolean): Set<string> => {
    const byId = new Map(goals.map(goal => [goal.goalId.toString(), goal]));
    const visible = new Set<string>();
    for (const goal of goals) {
        if (!matches(goal)) continue;
        let match: GoalView | undefined = goal;
        while (match && !visible.has(match.goalId.toString())) {
            visible.add(match.goalId.toString());
            match = match.parentId ? byId.get(match.parentId.toString()) : undefined;
        }
    }
    return visible;
};

/** Keep the ancestor path to each matching item goal, without matching unobserved IDs or goal titles. */
export const goalIdsForItemName = (goals: readonly GoalView[], names: ReadonlyMap<number, string>, term: string, locale?: string): Set<string> =>
    goalIdsWithAncestors(goals, ({ target: { measure, itemId } }) => measure === GoalMeasure.itemsHeld && itemId != null &&
        names.get(itemId)?.toLocaleLowerCase(locale).includes(term) === true);
