// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface TablePreferences {
    visibleColumns: readonly string[];
    /** An empty key preserves the table's original order. */
    sortBy: string;
    direction: 'asc' | 'desc';
    rowLimit: number;
}
