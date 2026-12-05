// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { ImportHistory } from '../../Accounts/Import/History/History';
import { MailExpiriesInWorkspace } from '../../Agenda/Mailbox/Expiring/Expiring';
import { TimersInWorkspace } from '../../Agenda/Timers/Listing/Listing';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { GoalMilestonesInWorkspace } from '../../Goals/Milestones/Listing/Listing';
import { fillTemplate } from '../../Localization/fillTemplate';
import { AuctionOutcomesInVisit } from '../../Market/Selling/Outcomes/Outcomes';
import { AlertsInWorkspace } from '../../Notifications/AlertHistory/Listing/Listing';
import { notificationsText } from '../../Notifications/notificationsText';
import { alertsBlock, auctionOutcomesBlock, goalMilestonesBlock, importsBlock, readStatus, type RecapBlock } from '../../Recap/recapBlocks';
import { containsVisitInstant, formatInZone } from '../../Recap/recapPeriod';
import { recapText } from '../../Recap/recapText';
import { mailChanges, timerChanges } from './agendaChanges';
import type { DigestText } from './digestText';
import type { VisitWindow } from './visitContext';

export type DigestBlock = Omit<RecapBlock, 'source' | 'empty'> & { source?: string };

export const useDigestBlocks = (workspaceId: Guid, visit: VisitWindow, text: DigestText) => {
    const [imports] = ImportHistory.use({ workspaceId });
    const [alerts] = AlertsInWorkspace.use({ workspaceId });
    const [goals] = GoalMilestonesInWorkspace.use({ workspaceId });
    const [auctions] = AuctionOutcomesInVisit.use({ workspaceId, previousVisit: visit.previous.toISOString(), currentVisit: visit.current.toISOString() });
    const [timers] = TimersInWorkspace.use({ workspaceId });
    const [mail] = MailExpiriesInWorkspace.use({ workspaceId });
    const [directory] = CharactersInWorkspace.use({ workspaceId });

    const recap = useTranslation(recapText);
    const { categories: notificationCategories } = useTranslation(notificationsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { preferences } = useAccessibility();
    const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const formatAt = formatInZone(locale, timeZone, preferences.timeFormat);
    const inVisit = containsVisitInstant(visit.previous, visit.current);
    const recapContext = { text: recap, locale, notificationCategories };
    const characters = readStatus(directory) ? [] : directory.data.filter(character => character.workspaceId.toString() === workspaceId.toString());
    const names = new Map(characters.map(character => [character.id.toString(), character.name]));
    const agendaContext = { text, visit, formatAt, nameOf: (id: { toString(): string }) => names.get(id.toString()) ?? recap.common.unknownCharacter };

    const fired = alertsBlock(recapContext, alerts.data, inVisit, formatAt);
    const acknowledged = alerts.data.flatMap(alert => alert.acknowledgedAt && inVisit(alert.acknowledgedAt)
        ? [fillTemplate(text.alertAcknowledged, { at: formatAt(alert.acknowledgedAt), title: alert.title })] : []);
    const blocks: DigestBlock[] = [
        { ...importsBlock(recapContext, imports.data, inVisit, formatAt), status: readStatus(imports) },
        { title: text.timers, rows: timerChanges(timers.data, agendaContext), status: readStatus(timers) },
        { ...fired, title: text.alerts, rows: [...(fired.rows ?? []), ...acknowledged], status: readStatus(alerts) },
        { ...goalMilestonesBlock(recapContext, goals.data, inVisit, formatAt), status: readStatus(goals) },
        { ...auctionOutcomesBlock(recapContext, auctions.data), status: auctions.data?.inputError ? 'unavailable' : readStatus(auctions) },
        { title: text.mail, rows: mailChanges(mail.data, agendaContext), note: text.mailNote, status: readStatus(mail) },
    ];
    return { blocks, formatAt };
};
