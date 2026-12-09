// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const specSnapshotText = defineTranslations('en', {
    title: 'Spec and talent points',
    preview: 'Spec and talent points (unverified)',
    reading: 'Spec {name} ({points}), {readingAge}, unverified',
    readingAge: 'read {age}',
    unknownAge: 'reading age unknown',
    unknownSnapshot: 'Spec and talent points unknown',
    unknown: 'unknown',
    loading: 'Loading the spec snapshot…',
    unavailable: 'Spec snapshot unavailable.',
}, {
    nb: {
        title: 'Spesialisering og talentpoeng',
        preview: 'Spesialisering og talentpoeng (ubekreftet)',
        reading: 'Spesialisering {name} ({points}), {readingAge}, ubekreftet',
        readingAge: 'lest {age}',
        unknownAge: 'ukjent alder på avlesningen',
        unknownSnapshot: 'Ukjent spesialisering og ukjente talentpoeng',
        unknown: 'ukjent',
        loading: 'Henter spesialisering…',
        unavailable: 'Spesialiseringen kunne ikke hentes.',
    },
});
