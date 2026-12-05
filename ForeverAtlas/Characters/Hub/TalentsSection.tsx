// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { TalentsForCharacter } from '../Talents/Observing/TalentsQuery';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

export const TalentsSection = ({ characterId }: Pick<HubProps, 'characterId'>) => {
    const [result] = TalentsForCharacter.use({ characterId: Guid.parse(characterId) });
    const snapshot = result.data?.[0];
    const tabs = (snapshot?.tabs ?? []).slice().sort((left, right) => left.index - right.index);
    const rankedTabs = tabs.map(tab => ({ ...tab, talents: (tab.talents ?? []).filter(talent => talent.rank > 0) }))
        .filter(tab => tab.talents.length > 0);
    const spent = tabs.map(tab => tab.pointsSpent ?? '?').join('/') || 'Unknown';

    return (
        <HubSection
            title='Talents'
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(snapshot?.observedAt, snapshot?.completeness)}
            observedAt={snapshot?.observedAt}
            howToImport='No talents were imported. Log in with the addon enabled and export again.'>
            <Typography variant='body2'>Points per tab: {spent}</Typography>
            <Typography variant='body2'>Unspent points: {snapshot?.unspentPoints ?? 'Unknown'}</Typography>
            {rankedTabs.length > 0 ? (
                <Box component='details'>
                    <Typography component='summary' variant='body2'>Observed ranked talents</Typography>
                    {rankedTabs.map(tab => (
                        <Box key={tab.index} sx={{ pt: 1 }}>
                            <Typography component='h3' variant='subtitle2'>{tab.name ?? `Tab ${tab.index}`}</Typography>
                            <HubRows label={tab.name ?? `Tab ${tab.index}`}>
                                {tab.talents.map(talent => <li key={talent.index}>{talent.name} ({talent.rank}/{talent.maxRank})</li>)}
                            </HubRows>
                        </Box>
                    ))}
                </Box>
            ) : <Typography variant='body2' color='text.secondary'>No ranked talents were observed.</Typography>}
        </HubSection>
    );
};
