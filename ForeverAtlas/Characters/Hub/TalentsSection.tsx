// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useSpecSnapshot } from '../Talents/SpecSnapshot/useSpecSnapshot';
import { TalentsForCharacter } from '../Talents/Observing/TalentsQuery';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

export const TalentsSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub: { talents: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [result] = TalentsForCharacter.use({ characterId: Guid.parse(characterId) });
    const spec = useSpecSnapshot(Guid.parse(workspaceId), Guid.parse(characterId));
    const snapshot = result.data?.[0];
    const tabs = (snapshot?.tabs ?? []).slice().sort((left, right) => left.index - right.index);
    const rankedTabs = tabs.map(tab => ({ ...tab, talents: (tab.talents ?? []).filter(talent => talent.rank > 0) }))
        .filter(tab => tab.talents.length > 0);
    const spent = tabs.map(tab => tab.pointsSpent ?? '?').join('/') || text.unknown;

    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(snapshot?.observedAt, snapshot?.completeness)}
            observedAt={snapshot?.observedAt}
            howToImport={text.howToImport}
            footer={<Typography variant='body2'>{spec.line}</Typography>}>
            <Typography variant='body2'>{format.fill(text.pointsPerTab, { points: spent })}</Typography>
            <Typography variant='body2'>{format.fill(text.unspent, { points: snapshot?.unspentPoints ?? text.unknown })}</Typography>
            {rankedTabs.length > 0 ? (
                <Box component='details'>
                    <Typography component='summary' variant='body2'>{text.rankedTalents}</Typography>
                    {rankedTabs.map(tab => (
                        <Box key={tab.index} sx={{ pt: 1 }}>
                            <Typography component='h3' variant='subtitle2'>{tab.name ?? format.fill(text.tab, { index: tab.index })}</Typography>
                            <HubRows label={tab.name ?? format.fill(text.tab, { index: tab.index })}>
                                {tab.talents.map(talent => <li key={talent.index}>{talent.name} ({talent.rank}/{talent.maxRank})</li>)}
                            </HubRows>
                        </Box>
                    ))}
                </Box>
            ) : <Typography variant='body2' color='text.secondary'>{text.none}</Typography>}
        </HubSection>
    );
};
