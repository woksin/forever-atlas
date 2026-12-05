// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { todayText } from '../../todayText';
import { useInstanceCapText } from '../../../Agenda/Instances';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { Activity } from './adviceTypes';
import { useMailCollectionText } from './useMailCollectionText';

export const useActivityText = () => {
    const cap = useInstanceCapText();
    const format = useMessageFormat();
    const mail = useMailCollectionText();
    const { opportunityReview: opportunity } = useTranslation(todayText);
    const forActivity = (activity: Activity) => {
        if (activity.kind === 'market-opportunity') return {
            title: opportunity.title, why: opportunity.why, goldUnknownReason: opportunity.goldReason,
            riskReason: opportunity.riskReason, assumptions: activity.assumptions,
        };
        if (activity.kind !== 'instance-cap') return mail.forActivity(activity);
        return {
            title: cap.title(activity.instanceCap?.logSource),
            why: activity.deadline ? format.fill(cap.text.planned, { when: format.instant(activity.deadline) }) : cap.text.verify,
            goldUnknownReason: cap.text.noReturn,
            riskReason: cap.text.risk,
            // Keep any manual time override appended after the fixed assumptions.
            assumptions: [cap.text.separate, cap.text.fixedMinutes, ...activity.assumptions.slice(2)],
        };
    };
    return {
        forActivity,
        checklistTitle: (activity: Activity) => activity.kind === 'instance-cap'
            ? `${forActivity(activity).title} · ${cap.range(activity.instanceCap)}`
            : forActivity(activity).title,
    };
};
