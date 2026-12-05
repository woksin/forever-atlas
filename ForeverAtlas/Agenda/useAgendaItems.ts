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

/**
 * Shared Agenda reads for timers, reminders, mail, repairs and gold goals. Week and goal alerts use the
 * goal progress queries directly: the Agenda timeline includes gold pace, not the underlying goal state.
 */
export const useAgendaItems = (workspaceId: { toString(): string }, now: Date) => {
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale;
    const args = { workspaceId: workspaceId as never };
    const [timers] = TimersInWorkspace.use(args);
    const [reminders] = RemindersInWorkspace.use(args);
    const [mail] = MailExpiriesInWorkspace.use(args);
    const [sentMail] = SentMailInWorkspace.use(args);
    const [goldGoals] = GoldGoalsInWorkspace.use(args);
    const [equipment] = EquipmentInWorkspace.use(args);
    const [{ repairThreshold }] = useState(() => readEquipmentAuditPreferences(workspaceId.toString()));
    const items = useMemo(() => [
        ...toAgendaItems(timers.data, reminders.data, now, mail.data, equipment.data, repairThreshold, text, locale),
        ...toSentMailAgendaItems(sentMail.data, text, locale),
        ...toGoldGoalAgendaItems(goldGoals.data[0]?.goals, text),
    ], [timers.data, reminders.data, mail.data, sentMail.data, equipment.data, repairThreshold, goldGoals.data, now, text, locale]);
    return { items, timers, reminders, mail, goldGoals, equipment };
};
