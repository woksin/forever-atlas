// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { CharacterDeaths } from './Observing/Observing';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { deathLogText } from './deathLogText';

export type DeathRecord = CharacterDeaths['records'][number];

export const DeathDescription = ({ death }: { death: DeathRecord }) => {
    const text = useTranslation(deathLogText);
    const { fill } = useMessageFormat();
    return <>{[
        death.level != null ? fill(text.level, { level: death.level }) : text.unknownLevel,
        death.zone ?? text.unknownZone,
        death.cause ? fill(text.cause, { cause: death.cause }) : text.unknownCause,
    ].join(' · ')}</>;
};
