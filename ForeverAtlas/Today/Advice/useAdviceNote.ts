// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { basisLabel, formatSignedCopper } from '../../Design/Planning';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useTranslatedNote } from '../../Localization/useTranslatedNote';
import { workshopText } from '../../Workshop/workshopText';
import { adviceNoteText, adviceValueKinds, adviceValueText } from './adviceNoteText';

/** `titleOf` titles another activity by its key; a note that names one shows the English text without it. */
export const useAdviceNote = (titleOf?: (activityKey: string) => string | undefined) => {
    const format = useMessageFormat();
    const text = useTranslation(adviceValueText);
    const { disposal } = useTranslation(workshopText);
    const scoreTerms: Record<string, string> = {
        'gold-per-hour': text.goldPerHour,
        'progress-per-hour': text.progressPerHour,
        'preference': text.preference,
        'risk': text.risk,
        'gold-goal-behind': text.goldGoalBehind,
    };
    return useTranslatedNote(adviceNoteText, adviceValueKinds, {
        copper: value => formatSignedCopper(Number(value), format.locale),
        time: format.dateTime,
        points: value => format.number(Number(value), 2),
        scoreTerm: value => scoreTerms[value],
        activity: value => titleOf?.(value),
        score: value => format.number(Number(value)),
        location: value => value === 'Bags' ? text.bags : value === 'Bank' ? text.bank : value,
        saleBasis: value => value === 'vendor' ? disposal.vendorFloor : basisLabel(value, format.locale),
        character: value => value || text.unknownCharacter,
        item: value => /^\d+$/.test(value) ? format.fill(text.itemNumber, { id: value }) : value,
    });
};
