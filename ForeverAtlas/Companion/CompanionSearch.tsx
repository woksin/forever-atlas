// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLink } from '../Design/AtlasLink';
import { LabeledTextInput } from '../Design/LabeledTextInput';
import { QueryState } from '../Design/QueryState';
import { useDebounced } from '../Design/useDebounced';
import { SearchScope } from '../Layout/Search/SearchScope';
import { minimumTermLength, searchInput } from '../Layout/Search/searchInput';
import { SearchWorkspace, type SearchHit, type WorkspaceSearch } from '../Workspaces/Search/Finding/Finding';
import { companionItemPath } from './companionRoutes';
import { companionText } from './companionText';
import './CompanionStrip.css';

interface SearchScopeProps {
    workspaceId: Guid;
    marketKey?: string;
}

const isCurrentItemSearch = (answer: WorkspaceSearch | undefined, workspaceId: Guid, term: string) =>
    !!answer?.isSearched && answer.term === term && answer.workspaceId?.toString() === workspaceId.toString() && answer.scope === SearchScope.Item;

const hasItemId = (hit: SearchHit): hit is SearchHit & { itemId: number } => hit.itemId != null;

const SearchResults = ({ workspaceId, marketKey, term }: SearchScopeProps & { term: string }) => {
    const text = useTranslation(companionText);
    const [query] = SearchWorkspace.use({ workspaceId, term, scope: SearchScope.Item, offset: 0, limit: 5 });
    const answer = query.isReady && query.hasData ? query.data : undefined;
    const current = isCurrentItemSearch(answer, workspaceId, term);
    const hits = (current ? answer?.groups ?? [] : []).flatMap(group => group.hits).filter(hasItemId);
    return <QueryState {...query} hasData={current && query.hasData} isEmpty={hits.length === 0} emptyMessage={text.noMatches}>
        <ul className='companion-strip__list'>
            {hits.map(hit => <li key={hit.key}>
                <AtlasLink href={companionItemPath(hit.itemId, workspaceId.toString(), marketKey)} target='_blank' rel='noopener noreferrer'>{hit.name}</AtlasLink>
                {hit.isSample && ` · ${text.sample}`}
            </li>)}
        </ul>
    </QueryState>;
};

export const CompanionSearch = ({ workspaceId, marketKey }: SearchScopeProps) => {
    const text = useTranslation(companionText);
    const [input, setInput] = useState('');
    const term = searchInput(input).boundedTerm;
    const debounced = useDebounced(term, 250);
    return <div role='search' className='companion-strip__search'>
        <LabeledTextInput type='search' label={text.search} value={input} onChange={setInput} />
        {term === debounced && term.length >= minimumTermLength &&
            <SearchResults key={term} workspaceId={workspaceId} marketKey={marketKey} term={term} />}
    </div>;
};
