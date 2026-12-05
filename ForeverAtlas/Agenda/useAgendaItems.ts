// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { GoldGoalsInWorkspace } from '../Goals/Gold/Progress/Progress';
import { EquipmentInWorkspace } from '../Characters/Roster/Detail/EquipmentQuery';
import { readEquipmentAuditPreferences } from '../Characters/Equipment/Audit/equipmentPreferences';
import { TimersInWorkspace } from './Timers/Listing/Listing';
import { RemindersInWorkspace } from './Reminders/Listing/Listing';
import { MailExpiriesInWorkspace } from './Mailbox/Expiring/Expiring';
import { toAgendaItems, toGoldGoalAgendaItems } from './agendaItems';

/**
 * The one composition of agenda items (timers, reminders, mail expiry, repair needs and gold goal deadlines) shared by
 * the Agenda page, the week view and the browser notification source, so they cannot drift apart.
 */
export const useAgendaItems = (workspaceId: { toString(): string }, now: Date) => {
    const args = { workspaceId: workspaceId as never };
    const [timers] = TimersInWorkspace.use(args);
    const [reminders] = RemindersInWorkspace.use(args);
    const [mail] = MailExpiriesInWorkspace.use(args);
    const [goldGoals] = GoldGoalsInWorkspace.use(args);
    const [equipment] = EquipmentInWorkspace.use(args);
    const [{ repairThreshold }] = useState(() => readEquipmentAuditPreferences(workspaceId.toString()));
    const items = useMemo(() => [
        ...toAgendaItems(timers.data, reminders.data, now, mail.data, equipment.data, repairThreshold),
        ...toGoldGoalAgendaItems(goldGoals.data[0]?.goals),
    ], [timers.data, reminders.data, mail.data, equipment.data, repairThreshold, goldGoals.data, now]);
    return { items, timers, reminders, mail, goldGoals, equipment };
};
