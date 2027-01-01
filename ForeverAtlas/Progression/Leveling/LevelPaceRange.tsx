// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { LevelPace } from './Eta/Eta';
import { levelingEtaText } from './Eta/levelingEtaText';
import { formatPlayed } from './formatPlayed';
import { levelingText } from './levelingText';
import { formatRange } from '../../Design/evidence';

export const LevelPaceRange = ({ label, sample, pace, levels = 1 }: { label: string; sample: string; pace: LevelPace; levels?: number }) => {
    const text = useTranslation(levelingEtaText);
    const { played } = useTranslation(levelingText);
    const { fill, locale } = useMessageFormat();
    const { minimumSeconds, medianSeconds, maximumSeconds, sampleCount } = pace;
    const format = (perLevel: number) => perLevel * levels < 60 ? text.underMinute : formatPlayed(perLevel * levels, played);
    if (minimumSeconds == null || medianSeconds == null || maximumSeconds == null) {
        return <p className='progression-text progression-text--small'><strong>{label}:</strong> {text.insufficient} {fill(sample, { count: sampleCount })}</p>;
    }
    const range = fill(text.range, { range: formatRange(format(minimumSeconds), format(maximumSeconds), locale), middle: format(medianSeconds) });

    return (
        <div>
            <h3 className='progression-subheading'>{label}</h3>
            <p className='progression-text progression-text--small'>{range}</p>
            <span className='progression-caption'>{fill(sample, { count: sampleCount })}</span>
        </div>
    );
};
