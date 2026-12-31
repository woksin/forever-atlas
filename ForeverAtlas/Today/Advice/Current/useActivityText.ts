// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { todayText } from '../../todayText';
import { useInstanceCapText } from '../../../Agenda/Instances';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { translateNote } from '../../../Localization/translateNote';
import { sellReasonText } from '../../../Market/Selling/Advisor/sellReasonText';
import { useAdviceNote } from '../useAdviceNote';
import type { Activity } from './adviceTypes';
import { useMailCollectionText } from './useMailCollectionText';

export const useActivityText = () => {
    const cap = useInstanceCapText();
    const format = useMessageFormat();
    const mail = useMailCollectionText();
    const { opportunityReview: opportunity } = useTranslation(todayText);
    const sellReasons = useTranslation(sellReasonText);
    const note = useAdviceNote();
    const why = (activity: Activity) => activity.whyParts.length > 0
        ? activity.whyParts.map(part => part.key.startsWith('sell-advice.') ? translateNote(part, sellReasons) : note(part)).join(' ')
        : note(activity.why);
    const forActivity = (activity: Activity) => {
        const goldBasis = activity.gold ? note(activity.gold.basis) : undefined;
        if (activity.kind === 'market-opportunity') return {
            title: opportunity.title, why: opportunity.why, goldUnknownReason: opportunity.goldReason,
            riskReason: opportunity.riskReason, assumptions: activity.assumptions, goldBasis,
        };
        if (activity.kind === 'instance-cap') return {
            title: cap.title(activity.instanceCap?.logSource),
            why: activity.deadline ? format.fill(cap.text.planned, { when: format.instant(activity.deadline) }) : cap.text.verify,
            goldUnknownReason: cap.text.noReturn,
            riskReason: cap.text.risk,
            // Keep any manual time override appended after the fixed assumptions.
            assumptions: [cap.text.separate, cap.text.fixedMinutes, ...activity.assumptions.slice(2)],
            goldBasis,
        };
        const mailText = mail.forActivity(activity);
        if (mailText) return { ...mailText, goldBasis };
        return {
            title: note(activity.title),
            why: why(activity),
            goldUnknownReason: activity.goldUnknownReason ? note(activity.goldUnknownReason) : undefined,
            riskReason: note(activity.riskReason),
            assumptions: activity.assumptions,
            goldBasis,
        };
    };
    return {
        forActivity,
        checklistTitle: (activity: Activity) => activity.kind === 'instance-cap'
            ? `${forActivity(activity).title} · ${cap.range(activity.instanceCap)}`
            : forActivity(activity).title,
    };
};

/** Titles an activity by its key in the chosen language, for notes that name another activity. */
export const useActivityTitles = (activities: readonly Activity[]) => {
    const { forActivity } = useActivityText();
    return (key: string): string | undefined => {
        const activity = activities.find(candidate => candidate.key === key);
        return activity && forActivity(activity).title;
    };
};
