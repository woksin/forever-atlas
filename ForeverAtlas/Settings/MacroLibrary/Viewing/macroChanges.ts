// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { MacroEntry } from '../MacroLibraryReport';

type Change = 'added' | 'changed' | 'removed';
export interface MacroRow { macro: MacroEntry; change?: Change }

export const macroChanges = (current: readonly MacroEntry[], previous?: readonly MacroEntry[]): MacroRow[] => {
    if (!previous) return current.map(macro => ({ macro }));

    const before = new Map(previous.map(macro => [macro.id, macro]));
    const rows = current.map((macro): MacroRow => {
        const prior = before.get(macro.id);
        before.delete(macro.id);
        if (!prior) return { macro, change: 'added' };
        return prior.name !== macro.name || prior.icon !== macro.icon || prior.body !== macro.body
            ? { macro, change: 'changed' }
            : { macro };
    });
    return [...rows, ...Array.from(before.values(), (macro): MacroRow => ({ macro, change: 'removed' }))];
};
