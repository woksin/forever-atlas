// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { TablePreferenceSnapshot } from '../TablePreferences/TablePreferenceSnapshot';
import { SavedViewPath } from './SavedViewPath';

export interface SavedView {
    id: string;
    name: string;
    path: SavedViewPath;
    query: string;
    tablePreferences?: TablePreferenceSnapshot;
}
