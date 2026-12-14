// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const SearchScope = {
    Item: 'item',
    Character: 'character',
    Goal: 'goal',
    Place: 'place',
    Encounter: 'encounter',
    Note: 'note',
} as const;

export type SearchScope = typeof SearchScope[keyof typeof SearchScope];
