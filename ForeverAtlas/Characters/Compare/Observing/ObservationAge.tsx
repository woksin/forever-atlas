// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Typography } from '@mui/material';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceSource } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { characterComparisonText } from './characterComparisonText';

interface ObservationAgeProps {
    observedAt?: Date | null;
    completeness?: SectionCompleteness | null;
    source?: EvidenceSource;
    manual?: boolean;
    label?: string;
}

export const ObservationAge = ({ observedAt, completeness, source = 'characterSection', manual, label }: ObservationAgeProps) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    const limits = useEvidenceAgeLimits();
    const at = observedAt && Number.isFinite(new Date(observedAt).getTime()) ? observedAt : undefined;
    const age = assessEvidenceAge(at, source, limits);
    const evidence = [
        at ? format.fill(manual ? text.recorded : text.observed, { age: formatRelative(at, undefined, format.locale) }) : text.unknownAge,
        completeness === SectionCompleteness.partial && text.partial,
        age.stale && text.stale,
        ...evidenceAgeMarkers(age, format.locale),
    ].filter(Boolean).join(' · ');
    return <Typography component='div' variant='caption' color='text.secondary' title={at ? format.instant(at) : undefined}>
        {label ? format.fill(label, { evidence }) : evidence}
    </Typography>;
};
