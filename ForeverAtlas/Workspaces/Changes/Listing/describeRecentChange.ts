// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** A slice's wording for one kind of change it contributes: the template for a locale, with the panel's `{name}` placeholders. */
export type RecentChangeDescription = (locale: string | undefined) => string;

/** The descriptions slices contribute, by the stable key of the change. */
export type RecentChangeDescriptions = Readonly<Record<string, RecentChangeDescription>>;

/** What a `History/recentChange.ts` module of a slice exports. */
export interface RecentChangeModule {
    readonly recentChangeDescriptions?: RecentChangeDescriptions;
}

/** Merges the slices' modules. A key a slice already described keeps its first description, in module path order. */
export const mergeRecentChangeDescriptions = (modules: Readonly<Record<string, RecentChangeModule>>): RecentChangeDescriptions => {
    const merged: Record<string, RecentChangeDescription> = {};
    for (const path of Object.keys(modules).sort()) {
        for (const [key, description] of Object.entries(modules[path].recentChangeDescriptions ?? {})) {
            if (!Object.prototype.hasOwnProperty.call(merged, key)) merged[key] = description;
        }
    }
    return merged;
};

/**
 * The template for a row: the slice's description when the row carries the key of a described change, otherwise the
 * legacy template of its kind, so a row without a key renders exactly as before.
 */
export const describeRecentChange = (
    row: { readonly change?: string | null },
    descriptions: RecentChangeDescriptions,
    locale: string | undefined,
    legacyTemplate: () => string,
): string => {
    const key = row.change;
    return key !== undefined && key !== null && Object.prototype.hasOwnProperty.call(descriptions, key)
        ? descriptions[key](locale)
        : legacyTemplate();
};
