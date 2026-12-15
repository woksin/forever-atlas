// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const scoreKinds = ['mounts', 'companions', 'toys', 'titles', 'reputations'] as const;
export type ScoreKind = typeof scoreKinds[number];
export const maxWeight = 100;

export interface ScoreChoice { tracked: boolean; weight: number }
export type ScoreChoices = Record<ScoreKind, ScoreChoice>;

export const defaultScoreChoices = (): ScoreChoices =>
    Object.fromEntries(scoreKinds.map(kind => [kind, { tracked: true, weight: 1 }])) as ScoreChoices;

const keyFor = (workspaceId: string) => `forever-atlas:collection-score:${workspaceId}`;

/** The weights query argument. A category the player stopped tracking has weight 0. */
export const toWeightsArgument = (choices: ScoreChoices) =>
    scoreKinds.map(kind => `${kind}:${choices[kind].tracked ? choices[kind].weight : 0}`).join(',');

export const readScoreChoices = (workspaceId: string): ScoreChoices => {
    const choices = defaultScoreChoices();
    try {
        const saved: unknown = JSON.parse(localStorage.getItem(keyFor(workspaceId)) ?? 'null');
        if (saved === null || typeof saved !== 'object') return choices;
        for (const kind of scoreKinds) {
            const entry = (saved as Record<string, unknown>)[kind] as Partial<ScoreChoice> | undefined;
            if (entry && typeof entry.tracked === 'boolean' && Number.isInteger(entry.weight) && entry.weight! >= 1 && entry.weight! <= maxWeight)
                choices[kind] = { tracked: entry.tracked, weight: entry.weight! };
        }
    } catch {
        // An unreadable stored choice falls back to the defaults.
    }
    return choices;
};

export const writeScoreChoices = (workspaceId: string, choices: ScoreChoices) => {
    try {
        localStorage.setItem(keyFor(workspaceId), JSON.stringify(choices));
    } catch {
        // The choice then lasts for this visit only.
    }
};
