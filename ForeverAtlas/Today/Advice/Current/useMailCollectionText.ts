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
            };
        },
        evidence: (details: NonNullable<Activity['mailCollection']>, evaluatedAt: Date | undefined, key: string) => {
            if (key === 'advice.mail-latest-send') return format.fill(text.sentAt, { when: format.instant(details.latestSentAt) });
            if (key === 'advice.mail-unobserved-inbox') return text.inboxUnknown;
            if (key === 'advice.mail-observed-inbox' && details.lastInboxObservedAt) return format.fill(text.inboxAt, {
                when: format.instant(details.lastInboxObservedAt), age: formatRelative(details.lastInboxObservedAt, evaluatedAt, format.locale),
            });
            return undefined;
        },
    };
};
