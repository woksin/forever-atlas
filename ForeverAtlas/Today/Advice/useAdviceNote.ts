// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { basisLabel, formatSignedCopper } from '../../Design/Planning';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useTranslatedNote } from '../../Localization/useTranslatedNote';
import { workshopText } from '../../Workshop/workshopText';
import { adviceNoteText, adviceValueKinds, adviceValueText } from './adviceNoteText';

export const useAdviceNote = () => {
    const format = useMessageFormat();
    const text = useTranslation(adviceValueText);
    const { disposal } = useTranslation(workshopText);
    return useTranslatedNote(adviceNoteText, adviceValueKinds, {
        copper: value => formatSignedCopper(Number(value), format.locale),
        time: format.dateTime,
        score: value => format.number(Number(value)),
        location: value => value === 'Bags' ? text.bags : value === 'Bank' ? text.bank : value,
        saleBasis: value => value === 'vendor' ? disposal.vendorFloor : basisLabel(value, format.locale),
        character: value => value || text.unknownCharacter,
        item: value => /^\d+$/.test(value) ? format.fill(text.itemNumber, { id: value }) : value,
    });
};
