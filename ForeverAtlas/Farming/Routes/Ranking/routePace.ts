// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../../Localization/fillTemplate';
import type { FarmingText } from '../../farmingText';
import { formatRate } from '../../money';
import type { FarmRoutePaceRange } from './Ranking';

export const formatRoutePace = (pace: FarmRoutePaceRange | undefined, text: FarmingText, locale?: string): string => {
    if (!pace) return text.routes.pace.tooFew;

    return fillTemplate(text.routes.pace.range, {
        calm: formatRate(pace.calmCopperPerHour, text.common.unknown, locale),
        normal: formatRate(pace.normalCopperPerHour, text.common.unknown, locale),
        fast: formatRate(pace.fastCopperPerHour, text.common.unknown, locale),
    });
};
