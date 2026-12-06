// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Paper, Stack, Typography } from '@mui/material';
import { AllTheThingsImportPanel } from '../../../Accounts/Import/AllTheThings/Importing/AllTheThingsImportPanel';
import { QueryState } from '../../../Design/QueryState';
import { collectionsText } from '../../collectionsText';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { AttCollectionsInWorkspace, type AttCollectionObservation } from './AllTheThings';
import { panelPadding } from '../../../Design/responsive';

const CategoryList = ({ categories }: { categories: AttCollectionObservation['accountCategories'] }) => {
    const { allTheThings } = useTranslation(collectionsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return categories.length === 0
    ? <Typography color='text.secondary'>{allTheThings.noTables}</Typography>
    : categories.map(category => <details key={category.category}>
        <summary>{fillTemplate(allTheThings.collected, { category: category.category, count: category.collectedIds.length })}</summary>
        <Typography>{fillTemplate(allTheThings.cacheUpdated, { time: category.cacheUpdatedAt ? new Date(category.cacheUpdatedAt).toLocaleString(locale) : allTheThings.unknown })}</Typography>
        <Typography sx={{ overflowWrap: 'anywhere' }}>{fillTemplate(allTheThings.ids, { ids: category.collectedIds.join(', ') || allTheThings.none })}</Typography>
    </details>);
};

const Observations = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = AttCollectionsInWorkspace.use({ workspaceId });
    const { allTheThings } = useTranslation(collectionsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return <QueryState {...query} isEmpty={query.data.length === 0} emptyReason='needsAddon' emptySection='collections' emptyMessage={allTheThings.empty}>
        {query.data.map(snapshot => <Paper variant='outlined' key={snapshot.id.toString()} sx={{ p: panelPadding }}>
            <Typography variant='h3' component='h3'>{snapshot.account}</Typography>
            <Typography color='text.secondary'>{fillTemplate(allTheThings.source, { source: snapshot.source, revision: snapshot.sourceRevision, time: new Date(snapshot.importedAt).toLocaleString(locale) })}</Typography>
            <details>
                <summary>{allTheThings.accountCache}</summary>
                <CategoryList categories={snapshot.accountCategories} />
            </details>
            {snapshot.characters.map(character => <details key={character.characterKey}>
                <summary>{character.name ?? character.characterKey}{character.realm && ` — ${character.realm}`}</summary>
                <CategoryList categories={character.categories} />
            </details>)}
        </Paper>)}
    </QueryState>;
};

export const AllTheThingsCollections = ({ workspaceId }: { workspaceId: Guid }) => {
    const { allTheThings } = useTranslation(collectionsText);
    return <Stack spacing={2} component='section' id='allthethings'>
        <Typography variant='h2' component='h2'>{allTheThings.title}</Typography>
        <Typography>{allTheThings.notice}</Typography>
        <Observations workspaceId={workspaceId} />
        <AllTheThingsImportPanel workspaceId={workspaceId} />
    </Stack>;
};
