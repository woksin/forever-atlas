// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { GoalKind } from '../../Goals/Milestones/GoalKind';
import { fillTemplate } from '../../Localization/fillTemplate';
import { notificationsText } from '../../Notifications/notificationsText';
import { auctionOutcomesBlock, observedAlertsBlock, observedImportsBlock, readStatus, type RecapBlock } from '../../Recap/recapBlocks';
import { formatInZone } from '../../Recap/recapPeriod';
import { recapText } from '../../Recap/recapText';
import { DigestForVisit } from './Digest';
import type { DigestText } from './digestText';
import type { VisitWindow } from './visitContext';

export type DigestBlock = Omit<RecapBlock, 'source' | 'empty'> & { source?: string };

export const useDigestBlocks = (workspaceId: Guid, visit: VisitWindow, text: DigestText) => {
    const [digest] = DigestForVisit.use({ workspaceId, previousVisit: visit.previous.toISOString(), currentVisit: visit.current.toISOString() });
    const recap = useTranslation(recapText);
    const { categories: notificationCategories } = useTranslation(notificationsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { preferences } = useAccessibility();
    const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const formatAt = formatInZone(locale, timeZone, preferences.timeFormat);
    const status = (group: unknown): RecapBlock['status'] => readStatus(digest) ?? (group == null ? 'unavailable' : undefined);
    const data = digest.data;
    const context = { text: recap, locale, notificationCategories };

    const fired = observedAlertsBlock(context, (data?.alerts ?? []).filter(row => !row.acknowledged).map(row => row.alert), formatAt);
    const acknowledged = (data?.alerts ?? []).filter(row => row.acknowledged)
        .map(row => fillTemplate(text.alertAcknowledged, { at: formatAt(row.at), title: row.alert.title }));
    const goals = (data?.goals ?? []).map(goal => fillTemplate(recap.goals.row, {
        at: formatAt(goal.at), name: goal.name, kind: goal.kind === GoalKind.gold ? recap.goals.gold : recap.goals.account,
        event: goal.change === 'reached' ? recap.goals.reached : goal.change === 'markedDone' ? recap.goals.markedDone : recap.goals.added,
    }));
    const timers = (data?.agenda?.timers ?? []).map(row => fillTemplate(text.timerRow, {
        at: formatAt(row.at), character: row.characterName, label: row.timer.label,
        state: row.change === 'expiryPassed' ? text.expiryPassed : row.change === 'ready' ? text.ready : text.readyTimePassed,
    }));
    const mail = (data?.agenda?.mail ?? []).map(row => fillTemplate(row.expiryPassed ? text.mailPassed : text.mailSoon, {
        character: row.characterName, at: formatAt(row.mail.earliestExpiresAt), observedAt: formatAt(row.mail.observedAt),
    }));
    const blocks: DigestBlock[] = [
        { ...observedImportsBlock(context, data?.imports ?? [], formatAt), status: status(data?.imports) },
        { title: text.timers, rows: timers, status: status(data?.agenda?.timers) },
        { ...fired, title: text.alerts, rows: [...(fired.rows ?? []), ...acknowledged], status: status(data?.alerts) },
        { title: recap.goals.title, source: recap.goals.source, rows: goals, note: recap.goals.note,
            summary: goals.length ? fillTemplate(recap.goals.summary, { count: goals.length }) : undefined, status: status(data?.goals) },
        { ...auctionOutcomesBlock(context, data?.auctions?.period), status: status(data?.auctions) },
        { title: text.mail, rows: mail, note: text.mailNote, status: status(data?.agenda?.mail) },
    ];
    return { blocks, formatAt };
};
