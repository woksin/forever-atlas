// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { CharacterComparisonLink } from './Compare/Observing/CharacterComparisonPage';
import { journalText } from './Journal/journalText';
import { journalLink } from './Journal/Listing/journalView';
import { IdentityReviewPanel } from './Identity/Review/IdentityReviewPanel';
import { AccountCurrencyTotals } from './Roster/Currencies/AccountCurrencyTotals';
import { FlightMapsPanel } from './Travel/FlightMaps/FlightMapsPanel';
import { CharacterDirectory } from './Roster/Directory/CharacterDirectoryPage';
import { RosterPlanPanel } from './RosterPlan/Comparison/RosterPlanPanel';
import { charactersText } from './charactersText';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';

export const CharactersPage = () => {
    const { page } = useTranslation(charactersText);
    const journal = useTranslation(journalText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            {selected ? <>
                <Button component={Link} to={journalLink(selected.id)} sx={{ alignSelf: 'flex-start' }}>{journal.title}</Button>
                <CharacterComparisonLink workspaceId={selected.id} />
                <CharacterDirectory workspaceId={selected.id.toString()} />
                <RosterPlanPanel key={selected.id.toString()} workspaceId={selected.id} />
                <AccountCurrencyTotals workspaceId={selected.id} />
                <FlightMapsPanel key={selected.id.toString()} workspaceId={selected.id} />
                <IdentityReviewPanel workspaceId={selected.id} />
            </> : <Typography color='text.secondary'>{isLoading ? page.loading : page.noWorkspace}</Typography>}
        </Box>
    );
};
