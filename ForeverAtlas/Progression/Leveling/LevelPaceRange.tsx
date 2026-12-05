// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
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
    const range = minimumSeconds != null && medianSeconds != null && maximumSeconds != null
        ? fill(text.range, { range: formatRange(format(minimumSeconds), format(maximumSeconds), locale), middle: format(medianSeconds) })
        : text.insufficient;

    return (
        <Box>
            <Typography component='h3' variant='subtitle1'>{label}</Typography>
            <Typography variant='body2'>{range}</Typography>
            <Typography variant='caption' color='text.secondary'>{fill(sample, { count: sampleCount })}</Typography>
        </Box>
    );
};
