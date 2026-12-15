// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** A planned price below this share of the usual price shows a warning. The warning never blocks the step. */
export const lowPriceShare = 0.7;

export interface WalkthroughStep {
    key: string;
    /** What the app advises for the stack. */
    action: 'post' | 'vendor';
    /** The unit price the player is about to post at; vendor steps have none to warn about. */
    plannedUnitCopper?: number;
    /** The usual unit price the plan is compared against. */
    usualUnitCopper?: number;
}

export interface Walkthrough {
    /** The step to show now, or undefined when every step is done. */
    current?: WalkthroughStep;
    /** Steps still to do after the current one, in the order they will appear. */
    upcoming: WalkthroughStep[];
    /** One-based position of the current step among all steps ("n of m"). */
    position: number;
    total: number;
    /** True when the current step's planned price is far below the usual price. */
    lowPrice: boolean;
}

export const isFarBelowUsual = (planned?: number, usual?: number): boolean =>
    planned != null && usual != null && usual > 0 && planned < usual * lowPriceShare;

/**
 * Orders the advised steps for a one-at-a-time walk: advised order, minus ticked steps, with skipped steps moved
 * to the end in the order they were skipped. Keys that no longer exist in the advice are ignored.
 */
export const walkthrough = (steps: readonly WalkthroughStep[], done: ReadonlySet<string>, skipped: readonly string[]): Walkthrough => {
    const remaining = steps.filter(step => !done.has(step.key));
    const skippedOrder = new Map(skipped.map((key, index) => [key, index]));
    const fresh = remaining.filter(step => !skippedOrder.has(step.key));
    const later = remaining.filter(step => skippedOrder.has(step.key)).sort((a, b) => skippedOrder.get(a.key)! - skippedOrder.get(b.key)!);
    const [current, ...upcoming] = [...fresh, ...later];
    const doneCount = steps.length - remaining.length;
    return {
        current, upcoming, total: steps.length,
        position: Math.min(doneCount + 1, steps.length),
        lowPrice: current ? isFarBelowUsual(current.plannedUnitCopper, current.usualUnitCopper) : false,
    };
};

/** Marks a step skipped: it moves behind every other step, also when it was skipped before. */
export const skip = (skipped: readonly string[], key: string): string[] => [...skipped.filter(existing => existing !== key), key];
