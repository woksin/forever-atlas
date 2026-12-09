// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SavedView } from './SavedView';

export type SavedViewLink = SavedView & (
    { params: Record<string, string>; unavailable?: never } |
    { params?: never; unavailable: string }
);
