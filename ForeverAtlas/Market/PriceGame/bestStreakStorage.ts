// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const bestStreakKey = 'forever-atlas.price-game.best-streak';

/** The best streak kept in this browser; 0 when nothing usable is stored or storage is unavailable. */
export const readBestStreak = (storage?: Pick<Storage, 'getItem'>): number => {
    try {
        const value = Number((storage ?? localStorage).getItem(bestStreakKey));
        return Number.isSafeInteger(value) && value > 0 ? value : 0;
    } catch {
        return 0;
    }
};

export const writeBestStreak = (streak: number, storage?: Pick<Storage, 'setItem'>): void => {
    try {
        (storage ?? localStorage).setItem(bestStreakKey, String(streak));
    } catch {
        // The best streak then lasts only until the game is reset.
    }
};
