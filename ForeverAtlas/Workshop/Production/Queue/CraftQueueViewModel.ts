// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SavedPlan } from '../Listing/Listing';

export class CraftQueueViewModel {
    crafter = '';
    private isUpdating = false;
    hasProgressFailure = false;

    chooseCrafter(crafter: string) {
        this.crafter = crafter;
    }

    queueFor(plan: SavedPlan['snapshot']['plan'], completedSteps: readonly number[]) {
        const offset = plan.shopping.length + plan.transfers.length;
        // Keep the saved checklist index through sorting, and the queue number through filtering.
        const orderedSteps = plan.craftSteps.map((step, index) => ({
            step, index: offset + index, crafterId: step.crafterId?.toString() ?? 'unknown',
        })).sort((a, b) => Number(b.step.isIntermediate) - Number(a.step.isIntermediate) || a.step.order - b.step.order);
        const crafters = new Map<string, string>(orderedSteps.map(({ crafterId, step }) => [crafterId, step.crafterName]));
        const visibleSteps = orderedSteps.flatMap(({ step, index, crafterId }, position) =>
            this.crafter && crafterId !== this.crafter ? [] : [{
                step, index, order: position + 1, checked: completedSteps.includes(index),
            }]);
        return { crafters, hasSteps: orderedSteps.length > 0, visibleSteps };
    }

    canSetCompletion(isArchived: boolean) {
        return !isArchived && !this.isUpdating;
    }

    async setCompletion(isArchived: boolean, stepIndex: number, isCompleted: boolean,
        execute: (stepIndex: number, isCompleted: boolean) => Promise<{ isSuccess: boolean }>) {
        if (!this.canSetCompletion(isArchived)) return;

        this.isUpdating = true;
        this.hasProgressFailure = false;
        try {
            const result = await execute(stepIndex, isCompleted);
            this.hasProgressFailure = !result.isSuccess;
        } catch {
            this.hasProgressFailure = true;
        } finally {
            this.isUpdating = false;
        }
    }
}
