// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { professionsText } from '../professionsText';
import type { SkillPace } from './SkillPace';
import '../professionsLayout.css';

/** An estimate only: unknown evidence never becomes a zero rate or a target date. */
export const SkillPaceLine = ({ character, professionKey }: { character?: SkillPace; professionKey: string }) => {
    const { pace: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const pace = character?.professions.find(profession => profession.professionKey === professionKey);
    if (character?.hasMixedSources) return <span className='professions-text--block'>{text.mixedSources}</span>;
    if (pace?.pointsPerDay == null) return <span className='professions-text--block'>{text.insufficient}</span>;

    const number = new Intl.NumberFormat(format.locale, { maximumSignificantDigits: 3 });
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    return (
        <span className='professions-text--block'>
            {format.fill(text.rate, { rate: number.format(pace.pointsPerDay), days: number.format(pace.days), readings: pace.readingCount })}
            {pace.target != null && pace.earliest && pace.latest && (
                <span className='professions-text--block'>{format.fill(text.range, {
                    target: pace.target, earliest: date.format(new Date(pace.earliest)), latest: date.format(new Date(pace.latest)),
                })}</span>
            )}
        </span>
    );
};
