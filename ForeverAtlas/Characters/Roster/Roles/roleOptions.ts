// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CharacterRole } from './CharacterRole';

export const roleOptions = [
    { value: CharacterRole.main, label: 'main' },
    { value: CharacterRole.banker, label: 'banker' },
    { value: CharacterRole.crafter, label: 'crafter' },
    { value: CharacterRole.farmer, label: 'farmer' },
] as const;
