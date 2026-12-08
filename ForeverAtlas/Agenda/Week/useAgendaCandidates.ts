// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { opportunitiesText } from '../../Market/Opportunities/opportunitiesText';
import { useOpportunityFormat } from '../../Market/Opportunities/Screener/useOpportunityFormat';
import type { RegionalReset } from '../Resets/Upcoming/Upcoming';
import { ResetCadence } from '../Resets/ResetCadence';
import { TimerSource } from '../Timers/TimerSource';
import type { Guid } from '@cratis/fundamentals';
import type { RaidPlan } from '../../Progression/Raids/Plans/Plans';
import { OpportunityPlanState } from '../../Market/Opportunities/Plans/OpportunityPlanState';
import { PlansInWorkspace } from '../../Market/Opportunities/Plans/Plans';
import type { AgendaItem } from '../agendaItems';
import type { AgendaText } from '../agendaText';
import { prepDueAt, usePrepWindows } from '../EventPrep/Listing/usePrepWindows';
import { TimerKind } from '../Timers/TimerKind';
import type { Candidate } from './useSavedCandidates';

/** Only actionable dated evidence; a cancelled raid, stale mailbox or expired adoption is not work. */
export const useAgendaCandidates = (workspaceId: Guid, items: readonly AgendaItem[], raids: readonly RaidPlan[], now: Date,
    regions: ReadonlyMap<string, string>, resets: readonly RegionalReset[], labels: AgendaText['week']['schedule']['activities']) => {
    const market = useTranslation(opportunitiesText);
    const { label } = useOpportunityFormat();
    const { windows, result } = usePrepWindows(workspaceId);
    const [plans] = PlansInWorkspace.use({ workspaceId });
    const rows: Candidate[] = [];
    const append = (type: string, sourceId: string, title: string, reason: string, minutes: number, deadline?: Date,
        readyAt?: Date, characterId?: string, kind: Candidate['kind'] = 'other') => {
        if (deadline && deadline <= now) return;
        const source = `agenda-${type}`;
        rows.push({ key: `${source}:${sourceId}`, source, sourceId, title, minutes, deadline, readyAt, characterId, kind, reason });
    };
    for (const item of items) {
        if (item.state === 'stale') continue;
        if (item.state === 'unknown') {
            const timer = item.timer;
            if (timer?.kind === TimerKind.raidLockout && timer.source === TimerSource.observed && !timer.supersededByObserved) {
                const region = regions.get(String(timer.characterId));
                const reset = resets.find(row => row.cadence === ResetCadence.weekly && String(row.region) === region);
                if (reset?.nextAt) append('timer', String(timer.id), item.title, labels.reset, 30, undefined, new Date(reset.nextAt), item.characterId);
            }
            continue;
        }
        if (item.mail && item.at && item.characterId) append('mail', item.characterId, item.title, item.detail, 5, item.at, undefined, item.characterId);
        const timer = item.timer;
        if (!timer || timer.kind === TimerKind.other || timer.supersededByObserved || (!item.at && item.state === 'notReady')) continue;
        const craft = timer.kind === TimerKind.professionCooldown;
        append('timer', String(timer.id), item.title, item.detail, craft ? 10 : 30, undefined, item.at, item.characterId, craft ? 'craft' : 'other');
    }
    for (const raid of raids.filter(row => !row.cancelled)) append('raid', String(raid.id), raid.contentName, labels.raid, 15, new Date(raid.plannedAt));
    for (const window of windows) append('prep', String(window.id), window.details.title, labels.prep, 15,
        new Date(window.details.startsAt), new Date(prepDueAt(window)));
    for (const plan of plans.data.filter(row => row.state === OpportunityPlanState.saved && !row.evidenceExpired)) {
        append('opportunity', String(plan.id), label(market.strategies, plan.scenario.strategy), labels.opportunity, 15, new Date(plan.validUntil));
    }
    return { rows: rows.sort((a, b) => a.key.localeCompare(b.key)), loaded: result.isSuccess && plans.isSuccess };
};
