// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { PrepWindowsInWorkspace, type PrepWindow } from './Listing';

export { prepDueAt, prepEndsAt } from './prepWindowDates';

const empty: PrepWindow[] = [];

export const usePrepWindows = (workspaceId: Guid) => {
    const [result] = PrepWindowsInWorkspace.use({ workspaceId });
    const windows = result.isSuccess && result.isAuthorized
        ? result.data.find(book => String(book.id) === String(workspaceId))?.windows ?? empty
        : empty;
    return { result, windows };
};
