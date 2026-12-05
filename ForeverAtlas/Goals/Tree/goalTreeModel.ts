// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { GoalMeasure } from './GoalMeasure';
import { GoalTreeInWorkspace } from './Overview/Overview';
import { GoalStepKind } from './Overview/GoalStepKind';

export type GoalTreeView = ReturnType<typeof GoalTreeInWorkspace.use>[0]['data'][number];
export type GoalView = GoalTreeView['goals'][number];
export type GoalStepView = GoalView['nextSteps'][number];
export type GoalOptionsView = GoalTreeView['options'];

/** The screen that already holds the detail for a step. A step without a screen has no link. */
export const stepLink = (step: GoalStepView, workspaceId: string): string | undefined => {
    const path = stepPath(step);
    return path && `${path}?workspace=${workspaceId}`;
};

const stepPath = (step: GoalStepView): string | undefined => {
    switch (step.kind) {
        case GoalStepKind.importObservation: return '/welcome';
        case GoalStepKind.setGoldGoal:
        case GoalStepKind.reviewGoldPace: return '/ledger';
        case GoalStepKind.farmGold: return '/farming';
        case GoalStepKind.levelCharacter:
        case GoalStepKind.earnReputation: return '/progression';
        case GoalStepKind.raiseProfession: return '/professions';
        case GoalStepKind.transferFromCharacter: return '/inventory';
        case GoalStepKind.buyOnMarket: return step.itemId == null ? '/market' : `/market/items/${step.itemId}`;
        case GoalStepKind.craftInWorkshop: return '/workshop';
        case GoalStepKind.addCollectionTarget:
        case GoalStepKind.planCollection: return '/guide';
        default: return undefined;
    }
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

/** Keep the ancestor path to each matching item goal, without matching unobserved IDs or goal titles. */
export const goalIdsForItemName = (goals: readonly GoalView[], names: ReadonlyMap<number, string>, term: string, locale?: string): Set<string> => {
    const byId = new Map(goals.map(goal => [goal.goalId.toString(), goal]));
    const visible = new Set<string>();
    for (const goal of goals) {
        const { measure, itemId } = goal.target;
        if (measure !== GoalMeasure.itemsHeld || itemId == null) continue;
        const name = names.get(itemId);
        if (!name?.toLocaleLowerCase(locale).includes(term)) continue;

        let match: GoalView | undefined = goal;
        while (match && !visible.has(match.goalId.toString())) {
            visible.add(match.goalId.toString());
            match = match.parentId ? byId.get(match.parentId.toString()) : undefined;
        }
    }
    return visible;
};
