// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { TranslationCatalogue } from '@cratis/arc/localization';
import { formatNoteValues, translateNote, type ServerNote, type ValueFormats, type ValueKinds } from './translateNote';

export const useTranslatedNote = (
    catalogue: TranslationCatalogue<Readonly<Record<string, string>>>,
    kinds: ValueKinds,
    formats: ValueFormats,
) => {
    const text = useTranslation(catalogue);
    return (note: ServerNote): string => translateNote(formatNoteValues(note, kinds, formats), text);
};
