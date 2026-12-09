// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useMemo, useRef } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryResultWithState } from '@cratis/arc/queries';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useGoalDeadlineNotifications } from '../../Goals/Notifications/useGoalDeadlineNotifications';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import type { NotificationCandidate } from '../../Notifications/NotificationCandidate';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { useAgendaItems } from '../useAgendaItems';
import { useNow } from '../useNow';
import { notificationsFor } from './agendaNotifications';
import { agendaText } from '../agendaText';
import { prepWindowText } from '../EventPrep/prepWindowText';
import { prepDueAt, prepEndsAt, usePrepWindows } from '../EventPrep/Listing/usePrepWindows';

const rowsIn = <T extends { workspaceId: Guid }>(result: QueryResultWithState<T[]>, workspaceId: Guid): T[] =>
    result.isSuccess && result.isAuthorized
        ? result.data.filter(row => row.workspaceId.toString() === workspaceId.toString())
        : [];

export const AgendaNotificationSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(agendaText);
    const prep = useTranslation(prepWindowText);
    const { windows } = usePrepWindows(workspaceId);
    const announce = useContext(BrowserNotificationContext)?.announce;
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const now = useNow();
    const { items: agendaItems, goldGoals } = useAgendaItems(workspaceId, now);
    const activeIds = useMemo(() => new Set(rowsIn(directory, workspaceId).map(character => character.id.toString())), [directory, workspaceId]);
    useGoalDeadlineNotifications(workspaceId, now, goldGoals, activeIds);
    const previousCheck = useRef(new Date());

    useEffect(() => {
        const since = previousCheck.current;
        previousCheck.current = now;
        // Demo imports are isolated in demo workspaces, which the shell does not watch. Also exclude any known demo character.
        const characters = rowsIn(directory, workspaceId);
        const demoIds = new Set(characters.filter(character => character.isDemo).map(character => character.id.toString()));
        const names = new Map(characters.map(character => [character.id.toString(), character.name.toString()]));
        const items = agendaItems
            .filter(item => !item.characterId || !demoIds.has(item.characterId));
        announce?.(NotificationCategory.Agenda, notificationsFor(items, now, since, id => id ? names.get(id) ?? text.notifications.unknownCharacter : text.notifications.account, text));
    }, [announce, text, directory, agendaItems, now, workspaceId]);

    useEffect(() => {
        const at = now.getTime();
        const candidates = windows.flatMap((window): NotificationCandidate[] => {
            const due = prepDueAt(window);
            const end = prepEndsAt(window);
            return due <= at && at < end
                ? [{ key: `prep-window:${window.id}@${due}`, title: prep.notification, body: window.details.title, validUntil: end }]
                : [];
        });
        announce?.(NotificationCategory.Agenda, candidates, 'event-prep');
    }, [announce, now, prep, windows]);

    return null;
};
