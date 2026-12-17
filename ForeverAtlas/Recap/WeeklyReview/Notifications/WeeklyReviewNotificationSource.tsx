// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import type { Guid } from '@cratis/fundamentals';
import { useNow } from '../../../Agenda/useNow';
import { dateInZone } from '../../../Agenda/Week/weekItems';
import { formatSignedCopper } from '../../../Farming/money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { BrowserNotificationContext } from '../../../Notifications/BrowserNotificationContext';
import { NotificationCategory } from '../../../Notifications/NotificationCategory';
import { isNotificationClaimed } from '../../../Notifications/notificationHistory';
import { GainsBetweenDates, type CharacterGains } from '../../Gains/Gains';
import { recapPreviousRange } from '../../recapPeriod';
import { WeeklyComparisonInWorkspace } from '../Comparison/Comparison';
import { RecordedWeeklyGold } from '../Money/Money';
import { lastEndedReviewWeek, weeklyReviewCandidateKey } from './weeklyReviewNotification';
import { weeklyReviewNotificationText } from './weeklyReviewNotificationText';

const category = NotificationCategory.WeeklyReview;
type ReviewWeek = NonNullable<ReturnType<typeof lastEndedReviewWeek>>;

const readSucceeded = ({ isReady, isSuccess, isAuthorized }: QueryResultWithState<unknown>) => isReady && isSuccess && isAuthorized;

const levelsGained = (characters: CharacterGains[]) => {
    const observed = characters.flatMap(character => !character.isDemo && character.level.change != null ? [character.level.change] : []);
    return observed.length ? observed.reduce((sum, change) => sum + Math.max(0, change), 0) : undefined;
};

type DigestStats = { activities: number; net?: number; levels?: number };

const digestBody = (text: ReturnType<typeof weeklyReviewNotificationText.forLocale>, locale: string, { activities, net, levels }: DigestStats) => [
    net != null && fillTemplate(text.gold, { amount: formatSignedCopper(net, true, locale) }),
    levels !== undefined && fillTemplate(text.levels, { count: levels.toLocaleString(locale) }),
    fillTemplate(text.activities, { count: activities.toLocaleString(locale) }),
].filter(Boolean).join(' · ');

const useDigestStats = (workspaceId: Guid, week: ReviewWeek, timeZoneId: string): DigestStats | undefined => {
    const [comparison] = WeeklyComparisonInWorkspace.use({ workspaceId, weekStart: week.start, timeZoneId });
    const [gold] = RecordedWeeklyGold.use({ workspaceId, weekStart: week.start, weekEnd: week.end, timeZoneId });
    // Gains compares end-of-day readings; Sunday's close is the baseline for gains made on Monday.
    const [gains] = GainsBetweenDates.use({ workspaceId, fromDate: recapPreviousRange(week)?.end ?? '', toDate: week.end, timeZoneId });
    const loaded = [comparison, gold, gains].every(readSucceeded) && comparison.data?.available && gold.data?.available;
    return loaded ? { activities: comparison.data.activities.length, net: gold.data.netCopper, levels: levelsGained(gains.data) } : undefined;
};

const WeeklyReviewDigest = ({ workspaceId, week, timeZoneId, candidateKey }: {
    workspaceId: Guid; week: ReviewWeek; timeZoneId: string; candidateKey: string;
}) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const text = useTranslation(weeklyReviewNotificationText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const stats = useDigestStats(workspaceId, week, timeZoneId);
    const body = stats && digestBody(text, locale, stats);
    const openPath = `/recap?${new URLSearchParams({ workspace: workspaceId.toString(), reviewWeek: week.start })}`;
    useEffect(() => {
        if (!announce || !body) return;
        announce(category, [{ key: candidateKey, title: text.title, body, openPath }], category);
        return () => announce(category, [], category);
    }, [announce, body, text.title, candidateKey, openPath]);
    return null;
};

const PendingReviewWeek = ({ workspaceId, week, today, timeZoneId }: {
    workspaceId: Guid; week: ReviewWeek; today: string; timeZoneId: string;
}) => {
    const [shown, setShown] = useState<boolean>();
    useEffect(() => {
        let active = true;
        void isNotificationClaimed(workspaceId.toString(), category, week.start).then(claimed => {
            if (active) setShown(claimed);
        });
        return () => { active = false; };
    }, [workspaceId, week.start]);

    const candidateKey = shown === undefined ? undefined : weeklyReviewCandidateKey(today, week, shown);
    return candidateKey ? <WeeklyReviewDigest workspaceId={workspaceId} week={week} timeZoneId={timeZoneId} candidateKey={candidateKey} /> : null;
};

/** Mounted only for an opted-in non-demo workspace with Weekly review enabled. */
export const WeeklyReviewNotificationSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const now = useNow();
    const permission = useContext(BrowserNotificationContext)?.permission;
    if (permission !== 'granted') return null;
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const today = dateInZone(now, timeZoneId);
    const week = lastEndedReviewWeek(today);
    return week ? <PendingReviewWeek key={week.start} workspaceId={workspaceId} week={week} today={today} timeZoneId={timeZoneId} /> : null;
};
