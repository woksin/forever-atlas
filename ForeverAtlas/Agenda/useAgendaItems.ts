// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { GoldGoalsInWorkspace } from '../Goals/Gold/Progress/Progress';
import { EquipmentInWorkspace } from '../Characters/Roster/Detail/EquipmentQuery';
import { readEquipmentAuditPreferences } from '../Characters/Equipment/Audit/equipmentPreferences';
import { TimersInWorkspace } from './Timers/Listing/Listing';
import { RemindersInWorkspace } from './Reminders/Listing/Listing';
import { MailExpiriesInWorkspace } from './Mailbox/Expiring/Expiring';
import { SentMailInWorkspace } from './Mailbox/Sent/Sent';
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
    const [{ repairThreshold }] = useState(() => readEquipmentAuditPreferences(workspaceId.toString()));
    const items = useMemo(() => toAgendaItems(timers.data, reminders.data, now, mail.data, equipment.data, repairThreshold, text, locale),
        [timers.data, reminders.data, mail.data, equipment.data, repairThreshold, now, text, locale]);
    return { items, timers, reminders, mail, equipment };
};

/** Week and goal alerts use the progress queries directly; the Agenda timeline only includes gold pace. */
export const useAgendaItems = (workspaceId: { toString(): string }, now: Date) => {
    const agenda = useCharacterAgendaItems(workspaceId, now);
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale;
    const args = { workspaceId: workspaceId as never };
    const [sentMail] = SentMailInWorkspace.use(args);
    const [goldGoals] = GoldGoalsInWorkspace.use(args);
    const items = useMemo(() => [
        ...agenda.items,
        ...toSentMailAgendaItems(sentMail.data, text, locale),
        ...toGoldGoalAgendaItems(goldGoals.data[0]?.goals, text),
    ], [agenda.items, sentMail.data, goldGoals.data, text, locale]);
    return { ...agenda, items, goldGoals };
};
