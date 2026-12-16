// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseGoldToCopper } from '../Farming/money.ts';

export const sessionTargetCopper = (input: string): number | undefined =>
    parseGoldToCopper(input.replace(',', '.')) || undefined;

export const sessionTargetReached = (gainedCopper: number | null | undefined, targetCopper: number | undefined): boolean =>
    gainedCopper != null && targetCopper != null && gainedCopper >= targetCopper;

export const readSessionTarget = (key: string): string => {
    try {
        const input = window.localStorage.getItem(key) ?? '';
        return sessionTargetCopper(input) ? input : '';
    } catch {
        return '';
    }
};

export const writeSessionTarget = (key: string, input: string): void => {
    try {
        if (!input.trim()) window.localStorage.removeItem(key);
        else if (sessionTargetCopper(input)) window.localStorage.setItem(key, input.trim());
    } catch {
        // If storage is unavailable, the target remains in the open strip only.
    }
};
