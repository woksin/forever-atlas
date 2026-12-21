// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface HeldStock {
    complete: boolean;
    items: readonly { itemId: number; quantity: number }[];
}

interface ReadinessCardFields {
    characterName?: string;
    consumables: readonly { itemIds: readonly number[]; planned?: number }[];
    bags?: HeldStock;
    bank?: HeldStock;
    durability?: number;
    locked?: boolean;
    attunements: readonly { catalogName: string; complete: boolean }[];
}

const unknown = 'unknown';
const count = (stock: HeldStock | undefined, ids: readonly number[]): number => (stock?.items ?? [])
    .reduce((sum, item) => item.quantity > 0 && ids.includes(item.itemId) ? sum + item.quantity : sum, 0);

const heldLabel = (ids: readonly number[], bags: HeldStock | undefined, bank: HeldStock | undefined): string => {
    const held = count(bags, ids) + count(bank, ids);
    if (bags?.complete && bank?.complete) return `${held}`;
    return held > 0 ? `at least ${held}` : unknown;
};

const singleLine = (name: string | undefined): string => name?.replace(/\s+/g, ' ').trim() || unknown;

/** Shareable allowlist. Item IDs replace user-entered item, checklist and substitution labels. */
export const formatReadinessCard = ({ characterName, consumables, bags, bank, durability, locked, attunements }: ReadinessCardFields): string => {
    const stock = new Set(consumables.filter(row => row.itemIds.length > 0).map(({ itemIds, planned }) =>
        `#${itemIds.join('/#')}: ${planned ?? unknown} planned, ${heldLabel(itemIds, bags, bank)} held`));
    const repair = durability == null ? unknown : `${Number(durability.toFixed(2))}%`;
    const lockout = locked == null ? unknown : locked ? 'saved' : 'free';
    const attuned = attunements.map(({ catalogName, complete }) => `${singleLine(catalogName)}: ${complete ? 'complete' : 'in progress'}`);
    return [
        `${singleLine(characterName)} — raid readiness`,
        `Consumables (bags + bank): ${[...stock].join('; ') || unknown}`,
        `Repair (lowest observed durability): ${repair}`,
        `Lockout: ${lockout}`,
        `Attunement: ${attuned.join('; ') || unknown}`,
    ].join('\n');
};
