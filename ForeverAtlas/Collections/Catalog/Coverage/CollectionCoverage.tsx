// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { useCollectionKindLabels } from '../../Goals/collectionKindLabels';
import { collectionsText } from '../../collectionsText';
import { QueryState } from '../../../Design/QueryState';
import { CollectionSourcesInWorkspace } from './Coverage';

export const CollectionCoverage = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = CollectionSourcesInWorkspace.use({ workspaceId });
    const { coverage } = useTranslation(collectionsText);
    const collectionKindLabels = useCollectionKindLabels();
    return <section aria-labelledby='collection-catalog'>
        <Typography component='h2' variant='h2' id='collection-catalog'>{coverage.title}</Typography>
        <QueryState {...result} isEmpty={!result.data.length} emptyReason='noImport' emptySection='collections' emptyMessage={coverage.empty}>
            <ul>{result.data.map(entry => <li key={`${entry.kind}:${entry.collectibleId}`}>
                {entry.provenance.isFixture && <strong>{coverage.fixture}</strong>}
                {collectionKindLabels[entry.kind]} #{entry.collectibleId}: {entry.name} · {entry.sourceLabel}
                <Typography variant='body2'>{entry.version} · {entry.provenance.source} · {entry.provenance.licenseLabel}</Typography>
            </li>)}</ul>
        </QueryState>
    </section>;
};
