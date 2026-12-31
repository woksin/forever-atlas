// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { basisLabel, formatSignedCopper } from '../../Design/Planning';
import type { ServerNote } from '../../Localization/translateNote';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useTranslatedNote } from '../../Localization/useTranslatedNote';
import { workshopText } from '../../Workshop/workshopText';
import { adviceNoteText, adviceValueKinds, adviceValueText, scoreComponentText } from './adviceNoteText';

const term = (labels: Readonly<Record<string, string>>, value: string) => Object.prototype.hasOwnProperty.call(labels, value) ? labels[value] : undefined;

/** Score terms and stamp notes are translated only for display, never in the plan. */
export const useScoreComponentText = () => {
    const { names, notes } = useTranslation(scoreComponentText);
    return {
        name: (value: string) => term(names, value) ?? value,
        note: (value: string) => term(notes, value) ?? value,
    };
};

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
    const translate = useTranslatedNote(adviceNoteText, adviceValueKinds, {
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
        optionalCopper: value => value === '' ? text.unknown : /^-?\d+$/.test(value) ? formatSignedCopper(Number(value), format.locale) : undefined,
        stockLocation: value => term(text.stockLocation, value.toLowerCase()),
        knowledge: value => term(text.knowledge, value),
        priceConfidence: value => term(text.priceConfidence, value),
        completeness: value => term(text.completeness, value),
        referenceMethod: value => term(text.referenceMethod, value),
        referenceBasis: value => value === 'reference price' ? text.referencePrice : term(text.referenceMethod, value) ?? value,
        syntheticMark: value => value === 'fixture' ? text.syntheticMark : '',
        contentTiming: value => term(text.contentTiming, value),
        contentStatus: value => term(text.contentStatus, value),
    });
    return (note: ServerNote) => {
        if (note.key === 'advice.cooldown-recipes') return translate({ ...note, values: [note.values.join(', ')] });
        if (note.key === 'advice.training-rank-caps') {
            if (note.values.length === 0 || note.values.length % 2 !== 0) return note.text;
            const ranks: string[] = [];
            for (let i = 0; i < note.values.length; i += 2) {
                const [name, cap] = note.values.slice(i, i + 2);
                if (!name || !/^\d+$/.test(cap)) return note.text;
                ranks.push(`${name} ${cap}`);
            }
            return translate({ ...note, values: [ranks.join(', ')] });
        }
        return translate(note);
    };
};

/** New page-only consumers show the exact server sentence in English. */
export const useAdviceNoteAsWritten = () => {
    const { locale } = useMessageFormat();
    const translate = useAdviceNote();
    return (note: ServerNote) => locale?.split('-')[0] === 'nb' ? translate(note) : note.text;
};
