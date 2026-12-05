// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Paper, Stack, Typography } from '@mui/material';
import { AllTheThingsImportPanel } from '../../../Accounts/Import/AllTheThings/Importing/AllTheThingsImportPanel';
import { QueryState } from '../../../Design/QueryState';
import { AttCollectionsInWorkspace, type AttCollectionObservation } from './AllTheThings';

const CategoryList = ({ categories }: { categories: AttCollectionObservation['accountCategories'] }) => categories.length === 0
    ? <Typography color='text.secondary'>No supported tables in this file.</Typography>
    : categories.map(category => <details key={category.category}>
        <summary>{category.category}: {category.collectedIds.length} collected</summary>
        <Typography>ATT cache updated: {category.cacheUpdatedAt ? new Date(category.cacheUpdatedAt).toLocaleString() : 'unknown'}</Typography>
        <Typography sx={{ overflowWrap: 'anywhere' }}>IDs: {category.collectedIds.join(', ') || 'none'}</Typography>
    </details>);

const Observations = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = AttCollectionsInWorkspace.use({ workspaceId });
    return <QueryState {...query} isEmpty={query.data.length === 0} emptyMessage='No AllTheThings snapshots imported.'>
        {query.data.map(snapshot => <Paper variant='outlined' key={snapshot.id.toString()} sx={{ p: 2 }}>
            <Typography variant='h3' component='h3'>{snapshot.account}</Typography>
            <Typography color='text.secondary'>Source: {snapshot.source} · schema pin {snapshot.sourceRevision} · observed by Atlas {new Date(snapshot.importedAt).toLocaleString()}</Typography>
            <details>
                <summary>Account cache</summary>
                <CategoryList categories={snapshot.accountCategories} />
            </details>
            {snapshot.characters.map(character => <details key={character.characterKey}>
                <summary>{character.name ?? character.characterKey}{character.realm && ` — ${character.realm}`}</summary>
                <CategoryList categories={character.categories} />
            </details>)}
        </Paper>)}
    </QueryState>;
};

export const AllTheThingsCollections = ({ workspaceId }: { workspaceId: Guid }) => <Stack spacing={2} component='section' id='allthethings'>
    <Typography variant='h2' component='h2'>AllTheThings collections</Typography>
    <Typography>These counts reflect the saved ATT caches, not a game catalog. Character and account counts can overlap. Missing data does not mean uncollected.</Typography>
    <Observations workspaceId={workspaceId} />
    <AllTheThingsImportPanel workspaceId={workspaceId} />
</Stack>;
