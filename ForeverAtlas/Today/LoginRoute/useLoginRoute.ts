// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { AgendaItem } from '../../Agenda/agendaItems';
import { useCharacterAgendaItems } from '../../Agenda/useAgendaItems';
import { loginChecklistText } from '../../Characters/LoginChecklist/loginChecklistText';
import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { StorageCapacityInWorkspace } from '../../Inventory/Storage/Capacity/Capacity';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { AuctionsInWorkspace } from '../../Market/Auctions/Monitoring/Monitoring';
import { RelistWorklistInWorkspace } from '../../Market/Auctions/RelistWorklist/RelistWorklist';
import type { Advice } from '../Advice/Current/adviceTypes';
import { useMailCollectionText } from '../Advice/Current/useMailCollectionText';
import { labelOf, todayText } from '../todayText';
import { adviceReasons, agendaReasons, auctionReasons, bagReasons, passedAuctionReasons } from './loginReasons';
import { loginRouteText } from './loginRouteText';
import { planLoginRoute } from './planLoginRoute';

interface QueryStatus {
    isPerforming: boolean;
    isSuccess: boolean;
    isAuthorized: boolean;
    hasData: boolean;
}

const sourceUnavailable = (query: QueryStatus): boolean => !query.isAuthorized || (!query.isPerforming && !query.isSuccess);
const awaitingData = (query: QueryStatus) => query.isAuthorized && query.isPerforming && !query.hasData;
const canRead = (query?: QueryStatus) => !!query?.hasData && !sourceUnavailable(query);

export interface LoginRouteInputs {
    workspaceId: Guid;
    now: Date;
    roster: QueryStatus & { data: readonly CharacterDirectoryEntry[] };
    advice: QueryStatus & { data?: Advice };
}

export const useLoginRoute = ({ workspaceId, now, roster, advice }: LoginRouteInputs) => {
    const text = useTranslation(loginRouteText);
    const checklistText = useTranslation(loginChecklistText);
    const { eligibility } = useTranslation(todayText);
    const format = useMessageFormat();
    const mailText = useMailCollectionText();
    const agenda = useCharacterAgendaItems(workspaceId, now);
    const [capacity] = StorageCapacityInWorkspace.use({ workspaceId });
    const [auctions] = AuctionsInWorkspace.use({ workspaceId });
    const [worklist] = RelistWorklistInWorkspace.use({ workspaceId });
    const sources = [roster, advice, agenda.timers, agenda.reminders, agenda.mail, agenda.equipment, capacity, auctions, worklist];
    const loading = sources.some(awaitingData);
    const unavailable = sources.some(sourceUnavailable);
    const agendaSources: Partial<Record<AgendaItem['type'], QueryStatus>> = {
        timer: agenda.timers, reminder: agenda.reminders, mail: agenda.mail, repair: agenda.equipment,
    };
    const items = agenda.items.filter(({ type }) => canRead(agendaSources[type]));
    const adviceData = canRead(advice) ? advice.data : undefined;
    const availableMinutes = adviceData?.plan.availableMinutes;
    const checklist = { now, format, text: checklistText };
    const reasons = [
        ...agendaReasons(items, checklist, text),
        ...bagReasons(canRead(capacity) ? capacity.data : [], checklist),
        ...auctionReasons(canRead(auctions) ? auctions.data : [], { now, format, text }),
        ...passedAuctionReasons(canRead(worklist) ? worklist.data?.rows : undefined, { now, format, text }),
        ...adviceReasons(adviceData?.activities ?? [], checklist, (activity, stale) => format.fill(checklistText.pick, {
            label: mailText.forActivity(activity).title,
            state: labelOf(eligibility, stale ? 'verify-first' : activity.eligibility),
        })),
    ];
    const stops = planLoginRoute(canRead(roster) ? roster.data : [], reasons, { now, availableMinutes, refreshLabel: text.oldCharacter });
    return { stops, availableMinutes, loading, unavailable, now, text, checklistText, format };
};
