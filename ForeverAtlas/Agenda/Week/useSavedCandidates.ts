// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { maximumBlockMinutes, maximumBlockTitle, minimumBlockMinutes } from './weekPlan';
import { PlanHistory, RecommendationsForPlan } from '../../Today/Sessions/Generate/Generate';
import { todayText } from '../../Today/todayText';
import { SavedPlansInWorkspace } from '../../Workshop/Production/Listing/Listing';
import { planProgress } from '../../Workshop/Production/Listing/planProgress';
import { fillTemplate } from '../../Localization/fillTemplate';
import { agendaText } from '../agendaText';

export interface Candidate {
    key: string;
    kind: 'other' | 'farm' | 'craft';
    title: string;
    minutes: number;
    source: string;
    sourceId: string;
    characterId?: string;
    reason: string;
    deadline?: Date;
    readyAt?: Date;
}

export const useSavedCandidates = (workspaceId: Guid, now: Date) => {
    const { week: { plan: text } } = useTranslation(agendaText);
    const { kind: todayKinds } = useTranslation(todayText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [history] = PlanHistory.use({ workspaceId });
    const latest = useMemo(() => {
        const superseded = new Set(history.data.map(plan => String(plan.supersedesPlanId ?? '')));
        return history.data.filter(plan => !superseded.has(String(plan.id)))
            .sort((left, right) => new Date(right.evaluatedAt).getTime() - new Date(left.evaluatedAt).getTime() || String(left.id).localeCompare(String(right.id)))[0];
    }, [history.data]);
    const [recommendations] = RecommendationsForPlan.when(!!latest).use(latest ? { workspaceId, planId: latest.id as never } : undefined);
    const [workshop] = SavedPlansInWorkspace.use({ workspaceId });

    const candidates = useMemo((): Candidate[] => {
        const fromToday: Candidate[] = !latest ? [] : latest.steps.flatMap((step): Candidate[] => {
            const recommendation = recommendations.data.find(row => String(row.id) === String(step.recommendationId));
            const kind: Candidate['kind'] | undefined = recommendation?.kind === 'farm' ? 'farm' : recommendation?.kind === 'craft' ? 'craft' : undefined;
            if (!recommendation || !kind) return [];
            const expired = new Date(latest.validUntil) <= now;
            return [{
                key: `today:${step.recommendationId}`,
                deadline: new Date(latest.validUntil),
                kind,
                title: fillTemplate(text.todayTitle, { kind: todayKinds[kind], activity: step.activityKey }).slice(0, maximumBlockTitle),
                minutes: Math.min(maximumBlockMinutes, Math.max(minimumBlockMinutes, step.minutes)),
                source: 'today-plan',
                sourceId: String(step.recommendationId),
                characterId: recommendation.characterId ? String(recommendation.characterId) : undefined,
                reason: fillTemplate(text.todayReason, { when: new Date(latest.evaluatedAt).toLocaleString(locale), minutes: step.minutes })
                    + (expired ? text.todayExpired : ''),
            }];
        });
        const fromWorkshop: Candidate[] = workshop.data.filter(plan => !plan.isArchived).sort((a, b) => String(a.id).localeCompare(String(b.id))).flatMap((plan): Candidate[] => {
            const progress = planProgress(plan);
            if (progress.total === 0 || progress.checked >= progress.total) return [];
            return [{
                key: `workshop:${plan.id}`,
                kind: 'craft',
                title: fillTemplate(text.workshopTitle, { name: plan.name }).slice(0, maximumBlockTitle),
                minutes: progress.minutes,
                source: 'workshop-plan',
                sourceId: String(plan.id),
                reason: fillTemplate(text.workshopReason, { open: progress.total - progress.checked, total: progress.total, minutes: progress.minutes }),
            }];
        });
        return [...fromToday, ...fromWorkshop];
    }, [latest, recommendations.data, workshop.data, now, text, todayKinds, locale]);

    const sourcesFailed = [history, workshop].some(result => !result.isPerforming && (!result.isAuthorized || !result.isSuccess));
    return { candidates, sourcesFailed, loaded: history.isSuccess && workshop.isSuccess && (!latest || recommendations.isSuccess) };
};
