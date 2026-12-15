// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface KeptChoice {
    /** The value to use: the requested one while it exists, otherwise the fallback. */
    value: string;
    /** The requested value that no longer exists, set only once the available values are known, so the screen can say it switched. */
    lost?: string;
}

/**
 * Keeps the player's chosen character, scope or tab across a data refresh.
 * The choice is replaced only when the data has loaded and no longer contains it; until then the fallback is shown without calling the choice lost.
 */
export const keptChoice = (requested: string | null | undefined, available: readonly string[], fallback: string, isLoaded: boolean): KeptChoice => {
    if (!requested || requested === fallback) return { value: fallback };
    if (available.includes(requested)) return { value: requested };
    return { value: fallback, lost: isLoaded ? requested : undefined };
};
