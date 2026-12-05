// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AdviceForWorkspace } from '../../Today/Advice/Current/Current';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../Today/todayText';
import { charactersText } from '../charactersText';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 3;

/** The best-ranked Today recommendations for this character. Advice is computed on read; it has no import time of its own. */
export const TodaySection = ({ characterId, workspaceId, characterName }: HubProps & { characterName: string }) => {
    const { kind: kindLabels } = useTranslation(todayText);
    const { hub: { today: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const { selected: market } = useSelectedMarket();
    const [result] = AdviceForWorkspace.use({ workspaceId: Guid.parse(workspaceId), marketKey: market?.key ?? 'default' });
    const data = result.hasData ? result.data : undefined;
    const mine = (data?.activities ?? []).filter(activity => activity.characterId?.toString() === characterId).slice(0, top);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={mine.length > 0 ? 'fresh' : 'none'}
            observedAt={data?.evaluatedAt}
            howToImport={text.howToImport}
            link={{ to: `/today?character=${encodeURIComponent(characterName)}`, label: text.open }}>
            <HubRows label={text.recommendations}>
                {mine.map(activity => (
                    <li key={activity.key}>{format.fill(text.row, { title: activity.title, kind: labelOf(kindLabels, activity.kind), eligibility: activity.eligibility, stale: activity.hasStaleInputs ? text.staleInputs : '' })}</li>
                ))}
            </HubRows>
            {mine.length > 0 && <Typography variant='caption' color='text.secondary'>{format.fill(text.ranked, { time: data?.evaluatedAt ? format.time(data.evaluatedAt) : text.unknownTime })}</Typography>}
        </HubSection>
    );
};
