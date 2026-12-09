// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand, type CommandOutcome } from '../../../Design/Commands/commandFeedback.ts';

export interface Weight { token: string; weight: number }
export interface SaveScaleCommand {
    workspaceId: Guid;
    scaleId: Guid;
    name: string;
    weights: Weight[];
    execute: () => Promise<CommandOutcome>;
}

/** Reads `TOKEN = number` lines; undefined when any line is malformed, repeated, out of range, or there are more than 32. */
export const parseWeights = (text: string) => {
    const tokens = new Set<string>();
    const weights: Weight[] = [];
    for (const line of text.split('\n')) {
        if (!line.trim()) continue;
        const match = /^([A-Za-z0-9_]{1,64})\s*=\s*([+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:[eE][+-]?\d+)?)$/.exec(line.trim());
        if (!match) return undefined;
        const [, token, raw] = match;
        const weight = Number(raw);
        if (tokens.has(token) || Math.abs(weight) > 1000 || weights.length >= 32) return undefined;
        tokens.add(token);
        weights.push({ token, weight });
    }
    return weights;
};

/** Owns the scale editor's draft: a name and weight lines, saved as a new scale or over an existing one. */
export class ScaleFormViewModel {
    name = '';
    weightText = '';
    readonly saving = idleFeedback();

    begin(scale?: { name: string; weights: readonly Weight[] }) {
        this.name = scale?.name ?? '';
        this.weightText = scale?.weights.map(row => `${row.token} = ${row.weight}`).join('\n') ?? '';
    }

    get weights() {
        return parseWeights(this.weightText);
    }

    get canSave() {
        return !!this.weights && !!this.name.trim() && !this.saving.busy;
    }

    async save(command: SaveScaleCommand, workspaceId: Guid, existingId: string | undefined, fallback: string) {
        const weights = this.weights;
        if (!this.canSave || !weights) return undefined;
        const scaleId = existingId ? Guid.parse(existingId) : Guid.create();
        const saved = await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.scaleId = scaleId;
            command.name = this.name;
            command.weights = weights;
            return command.execute();
        }, fallback);
        return saved ? scaleId.toString() : undefined;
    }
}
