// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Warcraft Wiki, Mob experience (Con Colors): https://warcraft.wiki.gg/wiki/Mob_experience#Con_Colors
// Use the table's level-60 value (51), not the historical pre-expansion value noted below it.
const greyLevel = (level: number): number => {
    if (level <= 5) return 0;
    if (level < 40) return level - Math.floor(level / 10) - 5;
    if (level < 60) return level - Math.floor(level / 5) - 1;
    return 51;
};

/** XP eligibility by level alone; the Classic Era rule only covers player levels 1–60. */
export const classicRouteXp = (level?: number | null, minimum?: number | null, maximum?: number | null) => {
    if (level == null || minimum == null || maximum == null) return 'unknown';
    if (level < 1 || level > 60) return 'unknown';
    const grey = greyLevel(level);
    if (maximum <= grey) return 'noXp';
    return minimum <= grey ? 'partlyGrey' : 'givesXp';
};
