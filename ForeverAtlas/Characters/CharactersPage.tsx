// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../Design/AtlasLink';
import { CharacterComparisonLink } from './Compare/Observing/CharacterComparisonPage';
import { journalText } from './Journal/journalText';
import { journalLink } from './Journal/Listing/journalView';
import { IdentityReviewPanel } from './Identity/Review/IdentityReviewPanel';
import { PlannedAltsPanel } from './PlannedAlts/PlannedAltsPanel';
import { AccountCurrencyTotals } from './Roster/Currencies/AccountCurrencyTotals';
import { FlightMapsPanel } from './Travel/FlightMaps/FlightMapsPanel';
import { CharacterDirectory } from './Roster/Directory/CharacterDirectoryPage';
import { RosterPlanPanel } from './RosterPlan/Comparison/RosterPlanPanel';
import { charactersText } from './charactersText';
import './CharactersPage.css';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';

export const CharactersPage = () => {
    const { page } = useTranslation(charactersText);
    const journal = useTranslation(journalText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <section className='characters-page'>
            <h1 className='characters-page__title'>{page.title}</h1>
            {selected ? <>
                <nav className='characters-page__links' aria-label={page.linksLabel}>
                    <AtlasLinkButton to={journalLink(selected.id)} variant='outline' size='small'>{journal.title}</AtlasLinkButton>
                    <CharacterComparisonLink workspaceId={selected.id} />
                </nav>
                <CharacterDirectory workspaceId={selected.id.toString()} />
                <PlannedAltsPanel key={selected.id.toString()} workspaceId={selected.id} />
                <RosterPlanPanel key={selected.id.toString()} workspaceId={selected.id} />
                <AccountCurrencyTotals workspaceId={selected.id} />
                <FlightMapsPanel key={selected.id.toString()} workspaceId={selected.id} />
                <IdentityReviewPanel workspaceId={selected.id} />
            </> : <p className='characters-page__note'>{isLoading ? page.loading : page.noWorkspace}</p>}
        </section>
    );
};
