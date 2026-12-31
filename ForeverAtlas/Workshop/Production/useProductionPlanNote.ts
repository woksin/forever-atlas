// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale } from '@cratis/arc.react';
import { useAdviceNote } from '../../Today/Advice/useAdviceNote';
import { productionPlanNoteText } from './productionPlanNoteText';

export const useProductionPlanNote = () => {
    const locale = useLocale()?.formatLocale;
    const quote = useAdviceNote();
    return (sentence: string) => productionPlanNoteText(sentence, locale, quote);
};
