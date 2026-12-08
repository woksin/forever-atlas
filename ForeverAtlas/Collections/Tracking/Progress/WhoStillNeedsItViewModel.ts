// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CollectionProgress } from './Progress';

export const kinds = ['mounts', 'companions', 'appearances'] as const;
export type Kind = (typeof kinds)[number];

const optionsFor = (rows: CollectionProgress[], kind: Kind) => {
    const names = new Map<number, string>();
    for (const row of rows) {
        for (const evidence of (row.collectibleEvidence ?? [])) {
            if (evidence.kind !== kind) continue;
            for (const id of evidence.ids) if (!names.has(id)) names.set(id, `#${id}`);
        }
        for (const item of (row.knownCollectibles ?? [])) {
            if (item.kind === kind) names.set(item.id, `${item.name} (#${item.id})`);
        }
    }
    return [...names].sort(([left], [right]) => left - right).map(([id, label]) => ({ id, label }));
};

export class WhoStillNeedsItViewModel {
    kind: Kind = 'mounts';
    assumeMissing = false;
    private ruleset = '';
    private item: number | null = null;
    #optionsCache?: {
        rows: CollectionProgress[];
        kind: Kind;
        activeRuleset: string | undefined;
        options: ReturnType<typeof optionsFor>;
    };

    selectKind(kind: Kind) {
        this.kind = kind;
        this.item = null;
    }

    selectRuleset(ruleset: string) {
        this.ruleset = ruleset;
        this.item = null;
    }

    selectItem(item: number | null) {
        this.item = item;
    }

    setAssumeMissing(assumeMissing: boolean) {
        this.assumeMissing = assumeMissing;
    }

    lookup(rows: CollectionProgress[]) {
        const { kind } = this;
        const rulesets = [...new Set(rows.flatMap(row => row.ruleset ? [row.ruleset] : []))].sort();
        const activeRuleset = rulesets.includes(this.ruleset) ? this.ruleset : rulesets[0];
        const scoped = rows.filter(row => !row.characterId || row.ruleset === activeRuleset);
        const options = this.getOptions(rows, scoped, activeRuleset, kind);
        const selected = options.find(option => option.id === this.item) ?? null;
        const characters = selected ? scoped.flatMap(row => {
            if (!row.characterId) return [];
            const evidence = row.collectibleEvidence?.find(section => section.kind === kind);
            const state = evidence?.ids.includes(selected.id) ? 'observed'
                : !evidence?.observedAt ? 'unknown'
                : evidence.isComplete ? 'missing'
                : this.assumeMissing ? 'assumedMissing' : 'partial';
            return [{ row, characterId: row.characterId, state, observedAt: evidence?.observedAt } as const];
        }) : [];
        return { rulesets, activeRuleset, options, selected, characters };
    }

    private getOptions(rows: CollectionProgress[], scoped: CollectionProgress[], activeRuleset: string | undefined, kind: Kind) {
        const cached = this.#optionsCache;
        // MUI uses option object identity; changing the assumption must not replace the selected value.
        if (cached?.rows === rows && cached.activeRuleset === activeRuleset && cached.kind === kind) return cached.options;

        const options = optionsFor(scoped, kind);
        this.#optionsCache = { rows, activeRuleset, kind, options };
        return options;
    }
}
