// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CollectionKind } from './CollectionKind';

export const collectionKindLabels: Record<CollectionKind, string> = {
    [CollectionKind.mount]: 'Mount',
    [CollectionKind.pet]: 'Pet',
    [CollectionKind.appearance]: 'Appearance',
    [CollectionKind.achievement]: 'Achievement',
    [CollectionKind.exploration]: 'Exploration',
    [CollectionKind.other]: 'Other collectible',
};
