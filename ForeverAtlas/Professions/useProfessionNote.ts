// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatSignedCopper } from '../Design/Planning';
import type { ServerNote } from '../Localization/translateNote';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { useTranslatedNote } from '../Localization/useTranslatedNote';
import { useAdviceNoteAsWritten } from '../Today/Advice/useAdviceNote';
import { professionNoteText, professionValueKinds } from './professionNoteText';

export const useProfessionNote = () => {
    const format = useMessageFormat();
    const advice = useAdviceNoteAsWritten();
    const translate = useTranslatedNote(professionNoteText, professionValueKinds, {
        copper: value => formatSignedCopper(Number(value), format.locale),
        time: format.dateTime,
    });
    return (note: ServerNote): string => {
        if (note.key.startsWith('advice.')) return advice(note);
        return format.locale?.split('-')[0] === 'nb' || Object.prototype.hasOwnProperty.call(professionValueKinds, note.key)
            ? translate(note)
            : note.text;
    };
};
