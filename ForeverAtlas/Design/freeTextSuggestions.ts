// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface SuggestOption {
    key: string;
    label: string;
}

/** How many suggestions are shown at once; the rest appear as the user keeps typing. */
export const defaultMaxSuggestions = 80;

/** Options whose label contains the typed text (case-insensitive), capped; all options when nothing is typed. */
export const filterSuggestions = (options: readonly SuggestOption[], typed: string, maxOptions = defaultMaxSuggestions): SuggestOption[] => {
    const needle = typed.trim().toLowerCase();
    const matches = needle === '' ? options : options.filter(option => option.label.toLowerCase().includes(needle));
    return matches.slice(0, maxOptions);
};
