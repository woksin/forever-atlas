// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { HeadlineCard } from '../../../Design/HeadlineCard';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { formatRate } from '../../money';
import { RankingForWorkspace } from './Ranking';
import { chooseRouteHeadline, routeAlternatives, routeBasis } from './routeHeadline';
import '../../../Today/Advice/Current/ActivityViews.css';

/** The best route first: its gold per hour in large type, what it rests on, and a few ranked alternatives. */
export const RouteHeadline = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const [result] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const [chosen, setChosen] = useState<string>();
    const { common, routes } = useTranslation(farmingText);
    const text = routes.headline;
    const locale = useLocale()?.formatLocale;
    if (!result.isSuccess) return null;

    const headline = chooseRouteHeadline(result.data, chosen);
    if (!headline) {
        return (
            <Surface as='section' className='activity-views__hero' aria-label={text.ariaLabel}>
                <p className='activity-views__text'>{text.emptyMessage}</p>
                <Button variant='solid' size='small' label={text.emptyAction}
                    onClick={() => document.getElementById('log-session-title')?.scrollIntoView?.({ block: 'start' })} />
            </Surface>
        );
    }

    const basis = routeBasis(headline, isDemo);
    return (
        <HeadlineCard
            ariaLabel={text.ariaLabel}
            label={text.label}
            title={headline.name}
            value={formatRate(headline.estimateCopperPerHour, common.unknown, locale)}
            valueTitle={text.valueTitle}
            basis={basis.kind === 'example' ? text.basisExample
                : basis.kind === 'sessions' ? fillTemplate(text.basisSessions, { count: basis.count })
                    : text.basisBenchmark}
            statedDefaults={headline.statedDefaults}
            alternativesLabel={text.alternatives}
            alternatives={routeAlternatives(result.data, headline.routeId.toString()).map(route => ({
                key: route.routeId.toString(),
                title: route.name,
                value: formatRate(route.estimateCopperPerHour, common.unknown, locale),
                ariaLabel: fillTemplate(text.makeHeadline, { title: route.name }),
            }))}
            onChoose={setChosen} />
    );
};
