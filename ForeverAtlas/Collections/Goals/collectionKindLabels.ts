// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { CollectionKind } from './CollectionKind';
import { collectionsText } from '../collectionsText';

const labelsFor = (kind: ReturnType<typeof collectionsText.forLocale>['kind']): Record<CollectionKind, string> => ({
    [CollectionKind.mount]: kind.mount,
    [CollectionKind.pet]: kind.pet,
    [CollectionKind.appearance]: kind.appearance,
    [CollectionKind.achievement]: kind.achievement,
    [CollectionKind.exploration]: kind.exploration,
    [CollectionKind.other]: kind.other,
});

/** English labels for callers that are not localized yet. */
export const collectionKindLabels = labelsFor(collectionsText.forLocale('en').kind);

/** Labels for the active language. */
export const useCollectionKindLabels = (): Record<CollectionKind, string> => labelsFor(useTranslation(collectionsText).kind);
