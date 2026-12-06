// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { GoldGoalsInWorkspace } from '../Goals/Gold/Progress/Progress';
import { EquipmentInWorkspace } from '../Characters/Roster/Detail/EquipmentQuery';
import { useEquipmentWarnings } from '../Settings/EquipmentWarnings/useEquipmentWarnings';
import { TimersInWorkspace } from './Timers/Listing/Listing';
import { RemindersInWorkspace } from './Reminders/Listing/Listing';
import { MailExpiriesInWorkspace } from './Mailbox/Expiring/Expiring';
import { SentMailInWorkspace } from './Mailbox/Sent/Sent';
import { TradeWindowsInWorkspace } from './GroupLoot/TradeWindows/TradeWindows';
import { toTradeWindowItems } from './GroupLoot/TradeWindows/tradeWindowItems';
import { toAgendaItems, toGoldGoalAgendaItems, toSentMailAgendaItems } from './agendaItems';
import { agendaText } from './agendaText';

/** Agenda's character evidence, also used by the login checklist. */
export const useCharacterAgendaItems = (workspaceId: { toString(): string }, now: Date) => {
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale;
    const args = { workspaceId: workspaceId as never };
    const [timers] = TimersInWorkspace.use(args);
    const [reminders] = RemindersInWorkspace.use(args);
    const [mail] = MailExpiriesInWorkspace.use(args);
    const [equipment] = EquipmentInWorkspace.use(args);
    const { policy: { repairThreshold } } = useEquipmentWarnings(args.workspaceId);
    const items = useMemo(() => toAgendaItems(timers.data, reminders.data, now, mail.data, equipment.data, repairThreshold, text, locale),
        [timers.data, reminders.data, mail.data, equipment.data, repairThreshold, now, text, locale]);
    return { items, timers, reminders, mail, equipment };
};

/** Shared agenda items; each goal surface reads account goals directly for its own view. */
export const useAgendaItems = (workspaceId: { toString(): string }, now: Date) => {
    const agenda = useCharacterAgendaItems(workspaceId, now);
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale;
    const args = { workspaceId: workspaceId as never };
    const [tradeWindows] = TradeWindowsInWorkspace.use(args);
    const [sentMail] = SentMailInWorkspace.use(args);
    const [goldGoals] = GoldGoalsInWorkspace.use(args);
    const items = useMemo(() => [
        ...agenda.items,
        ...toTradeWindowItems(tradeWindows.data, now, text, locale),
        ...toSentMailAgendaItems(sentMail.data, text, locale),
        ...toGoldGoalAgendaItems(goldGoals.data[0]?.goals, text),
    ], [agenda.items, tradeWindows.data, now, sentMail.data, goldGoals.data, text, locale]);
    return { ...agenda, items, goldGoals, tradeWindows };
};
