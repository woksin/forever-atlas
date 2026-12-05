// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AdviceForWorkspace } from '../../Today/Advice/Current/Current';
import { useTranslation } from '@cratis/arc.react';
import { labelOf, todayText } from '../../Today/todayText';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 3;

/** The best-ranked Today recommendations for this character. Advice is computed on read; it has no import time of its own. */
export const TodaySection = ({ characterId, workspaceId, characterName }: HubProps & { characterName: string }) => {
    const { kind: kindLabels } = useTranslation(todayText);
    const { selected: market } = useSelectedMarket();
    const [result] = AdviceForWorkspace.use({ workspaceId: Guid.parse(workspaceId), marketKey: market?.key ?? 'default' });
    const data = result.hasData ? result.data : undefined;
    const mine = (data?.activities ?? []).filter(activity => activity.characterId?.toString() === characterId).slice(0, top);
    return (
        <HubSection
            title='Today'
            isLoading={!result.hasData && result.isPerforming}
            freshness={mine.length > 0 ? 'fresh' : 'none'}
            observedAt={data?.evaluatedAt}
            howToImport='Nothing is recommended for this character yet. Import more of its data (bags, professions, lockouts) so activities can be ranked.'
            link={{ to: `/today?character=${encodeURIComponent(characterName)}`, label: 'Open Today' }}>
            <HubRows label='Recommendations'>
                {mine.map(activity => (
                    <li key={activity.key}>{activity.title} — {labelOf(kindLabels, activity.kind)}, {activity.eligibility}{activity.hasStaleInputs ? ', uses stale inputs' : ''}</li>
                ))}
            </HubRows>
            {mine.length > 0 && <Typography variant='caption' color='text.secondary'>Ranked at {data?.evaluatedAt ? new Date(data.evaluatedAt).toLocaleTimeString() : 'unknown time'}; the Today page has the evidence.</Typography>}
        </HubSection>
    );
};
