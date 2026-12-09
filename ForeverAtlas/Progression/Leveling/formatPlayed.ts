// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate';
import type { LevelingText } from './levelingText';

/** Played time as days, hours and minutes; unknown stays unknown. */
export const formatPlayed = (seconds: number | undefined | null, text: LevelingText['played']): string => {
    if (seconds === undefined || seconds === null) return text.unknown;
    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    if (days > 0) return fillTemplate(text.days, { days, hours, minutes });
    return hours > 0 ? fillTemplate(text.hours, { hours, minutes }) : fillTemplate(text.minutes, { minutes });
};
