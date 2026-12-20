// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Scenario } from './Scenario';

export const maxPurchaseGold = 10_000_000_000;
export const maxSaleItems = 10;

const bounded = (value: unknown, max: number) => typeof value === 'number' && value >= 0 && value <= max ? value : undefined;

const allocation = (parts: unknown) => Array.isArray(parts) && parts.length === 4
    ? parts.map(part => bounded(part, 100) ?? 0) : undefined;

const selectedItems = (ids: unknown) => Array.isArray(ids)
    ? [...new Set(ids.filter((id): id is number => typeof id === 'number' && Number.isSafeInteger(id) && id > 0))].slice(0, maxSaleItems)
    : undefined;

export const readScenario = (key: string): Scenario => {
    try {
        const value: unknown = JSON.parse(localStorage.getItem(key) ?? 'null');
        if (!value || typeof value !== 'object') return {};
        const draft = value as Record<string, unknown>;
        return { hours: bounded(draft.hours, 168), purchaseGold: bounded(draft.purchaseGold, maxPurchaseGold),
            mix: allocation(draft.mix), saleIds: selectedItems(draft.saleIds) };
    } catch {
        return {};
    }
};

export const storeScenario = (key: string, value: Scenario) => {
    try {
        localStorage.setItem(key, JSON.stringify(value));
        return true;
    } catch {
        return false;
    }
};
