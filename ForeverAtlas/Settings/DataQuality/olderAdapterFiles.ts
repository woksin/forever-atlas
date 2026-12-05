// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AdapterStatus } from '../Addons/AdapterStatus';
import type { AddonCompatibility } from '../Addons/Report/Report';

/** File ages are comparable within the same reported account, not across anonymous Connector aliases. */
export const olderAdapterFiles = (report?: AddonCompatibility) => {
    const dataSources = (report?.addons ?? []).filter(addon => addon.known?.adapter === AdapterStatus.supported);
    const files = dataSources.flatMap(addon =>
        addon.files.map(file => ({ addon, file, written: new Date(file.lastWrite).getTime() })))
        .filter(entry => entry.written > 0);
    const newestByAccount = new Map<string, number>();
    for (const { file, written } of files) {
        newestByAccount.set(file.account, Math.max(newestByAccount.get(file.account) ?? 0, written));
    }
    return files.flatMap(entry => {
        const known = entry.addon.known;
        const newest = newestByAccount.get(entry.file.account) ?? 0;
        if (entry.addon.folder.toLowerCase() === 'foreveratlas') return [];
        if (!known?.importPath || newest <= entry.written) return [];
        return [{ ...entry, path: known.importPath, newest }];
    });
};
