// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatCopper, formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { todayText } from '../../todayText';
import type { Activity } from './adviceTypes';

export const useMailCollectionText = () => {
    const { mailCollection: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const title = (character: string) => format.fill(text.title, { character });
    return {
        title,
        forActivity: (activity: Activity) => {
            const details = activity.mailCollection;
            if (!details) return undefined;
            return {
                title: activity.characterName ? title(activity.characterName) : activity.title.text,
                why: format.fill(text.why, { count: details.itemCount, gold: formatCopper(details.moneyCopper, format.locale) }),
                goldUnknownReason: text.goldReason,
                riskReason: text.riskReason,
                // Keep any manual time override that was appended after the fixed assumption.
                assumptions: [text.timeAssumption, ...activity.assumptions.slice(1)],
            };
        },
        evidence: (details: NonNullable<Activity['mailCollection']>, evaluatedAt: Date | undefined) => {
            const { latestSentAt, lastInboxObservedAt } = details;
            return [
                format.fill(text.sentAt, { when: format.instant(latestSentAt) }),
                lastInboxObservedAt ? format.fill(text.inboxAt, {
                    when: format.instant(lastInboxObservedAt), age: formatRelative(lastInboxObservedAt, evaluatedAt, format.locale),
                }) : text.inboxUnknown,
            ];
        },
    };
};
