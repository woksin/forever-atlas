// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** What a closed title must tell about the section: something went wrong, or something is not saved. */
export type SectionSign = 'problem' | 'unsaved' | undefined;

/** A section is open while it has something to show, unless the user has opened or closed it. */
export const isSectionOpen = (choice: boolean | undefined, hasData: boolean) => choice ?? hasData;

/** A draft is unsaved when it differs from every state that needs no saving. Both sides must list their keys in one order. */
export const isUnsavedDraft = <T>(draft: T, clean: readonly T[]) => {
    const text = JSON.stringify(draft);
    return !clean.some(state => JSON.stringify(state) === text);
};
