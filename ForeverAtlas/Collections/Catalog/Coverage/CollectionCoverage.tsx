// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useCollectionKindLabels } from '../../Goals/collectionKindLabels';
import { collectionsText } from '../../collectionsText';
import { QueryState } from '../../../Design/QueryState';
import { CollectionSourcesInWorkspace } from './Coverage';
import './CollectionCoverage.css';

export const CollectionCoverage = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = CollectionSourcesInWorkspace.use({ workspaceId });
    const { coverage } = useTranslation(collectionsText);
    const collectionKindLabels = useCollectionKindLabels();
    return <section className='collection-coverage' aria-labelledby='collection-catalog'>
        <h2 id='collection-catalog'>{coverage.title}</h2>
        <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyReason='noImport' emptySection='collections' emptyMessage={coverage.empty}>
            <ul role='list'>{result.data.map(entry => <li key={`${entry.kind}:${entry.collectibleId}`}>
                {entry.provenance.isFixture && <strong>{coverage.fixture}</strong>}
                {collectionKindLabels[entry.kind]} #{entry.collectibleId}: {entry.name} · {entry.sourceLabel}
                <p>{entry.version} · {entry.provenance.source} · {entry.provenance.licenseLabel}</p>
            </li>)}</ul>
        </QueryState>
    </section>;
};
