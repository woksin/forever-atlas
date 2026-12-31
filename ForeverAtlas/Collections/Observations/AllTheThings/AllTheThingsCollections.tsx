// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AllTheThingsImportPanel } from '../../../Accounts/Import/AllTheThings/Importing/AllTheThingsImportPanel';
import { QueryState } from '../../../Design/QueryState';
import { useScrollToAnchor } from '../../../Design/useScrollToAnchor';
import { collectionsText } from '../../collectionsText';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { AttCollectionsInWorkspace, type AttCollectionObservation } from './AllTheThings';
import './AllTheThingsCollections.css';

const CategoryList = ({ categories }: { categories: AttCollectionObservation['accountCategories'] }) => {
    const { allTheThings } = useTranslation(collectionsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return categories.length === 0
        ? <p className='all-the-things-collections__secondary'>{allTheThings.noTables}</p>
        : categories.map(category => <details key={category.category}>
            <summary>{fillTemplate(allTheThings.collected, { category: category.category, count: category.collectedIds.length })}</summary>
            <p>{fillTemplate(allTheThings.cacheUpdated, { time: category.cacheUpdatedAt ? new Date(category.cacheUpdatedAt).toLocaleString(locale) : allTheThings.unknown })}</p>
            <p>{fillTemplate(allTheThings.ids, { ids: category.collectedIds.join(', ') || allTheThings.none })}</p>
        </details>);
};

const Observations = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = AttCollectionsInWorkspace.use({ workspaceId });
    const { allTheThings } = useTranslation(collectionsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return <QueryState {...query} hasData={query.hasData} isEmpty={query.data.length === 0} emptyReason='needsAddon' emptySection='collections' emptyMessage={allTheThings.empty}>
        {query.data.map(snapshot => <article className='all-the-things-collections__snapshot' key={snapshot.id.toString()}>
            <h3>{snapshot.account}</h3>
            <p className='all-the-things-collections__secondary'>{fillTemplate(allTheThings.source, { source: snapshot.source, revision: snapshot.sourceRevision, time: new Date(snapshot.importedAt).toLocaleString(locale) })}</p>
            <details>
                <summary>{allTheThings.accountCache}</summary>
                <CategoryList categories={snapshot.accountCategories} />
            </details>
            {snapshot.characters.map(character => <details key={character.characterKey}>
                <summary>{character.name ?? character.characterKey}{character.realm && ` — ${character.realm}`}</summary>
                <CategoryList categories={character.categories} />
            </details>)}
        </article>)}
    </QueryState>;
};

export const AllTheThingsCollections = ({ workspaceId }: { workspaceId: Guid }) => {
    const { allTheThings } = useTranslation(collectionsText);
    useScrollToAnchor('allthethings');
    return <section className='all-the-things-collections' id='allthethings' aria-labelledby='all-the-things-collections-title'>
        <h2 id='all-the-things-collections-title'>{allTheThings.title}</h2>
        <p>{allTheThings.notice}</p>
        <Observations workspaceId={workspaceId} />
        <AllTheThingsImportPanel workspaceId={workspaceId} />
    </section>;
};
