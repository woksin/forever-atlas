// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useRef } from 'react';
import { Guid } from '@cratis/fundamentals';
import { QueryResultWithState } from '@cratis/arc/queries';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { MailExpiriesInWorkspace } from '../Mailbox/Expiring/Expiring';
import { RemindersInWorkspace } from '../Reminders/Listing/Listing';
import { TimersInWorkspace } from '../Timers/Listing/Listing';
import { toAgendaItems } from '../agendaItems';
import { useNow } from '../useNow';
import { notificationsFor } from './agendaNotifications';

const rowsIn = <T extends { workspaceId: Guid }>(result: QueryResultWithState<T[]>, workspaceId: Guid): T[] =>
    result.isSuccess && result.isAuthorized
        ? result.data.filter(row => row.workspaceId.toString() === workspaceId.toString())
        : [];

export const AgendaNotificationSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [timers] = TimersInWorkspace.use({ workspaceId });
    const [reminders] = RemindersInWorkspace.use({ workspaceId });
    const [mail] = MailExpiriesInWorkspace.use({ workspaceId });
    const now = useNow();
    const previousCheck = useRef(new Date());

    useEffect(() => {
        const since = previousCheck.current;
        previousCheck.current = now;
        // Demo imports are isolated in demo workspaces, which the shell does not watch. Also exclude any known demo character.
        const characters = rowsIn(directory, workspaceId);
        const demoIds = new Set(characters.filter(character => character.isDemo).map(character => character.id.toString()));
        const names = new Map(characters.map(character => [character.id.toString(), character.name.toString()]));
        const items = toAgendaItems(rowsIn(timers, workspaceId), rowsIn(reminders, workspaceId), now, rowsIn(mail, workspaceId))
            .filter(item => !item.characterId || !demoIds.has(item.characterId));
        announce?.(NotificationCategory.Agenda, notificationsFor(items, now, since, id => id ? names.get(id) ?? 'Unknown character' : 'Account'));
    }, [announce, directory, timers, reminders, mail, now, workspaceId]);

    return null;
};
