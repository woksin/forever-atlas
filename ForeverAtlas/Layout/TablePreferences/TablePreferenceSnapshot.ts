// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TableId } from './TableId';
import { TablePreferences } from './TablePreferences';

export interface TablePreferenceSnapshot {
    version: 1;
    tableId: TableId;
    preferences: TablePreferences;
}
