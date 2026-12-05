// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { collectionKindLabels } from '../../Goals/collectionKindLabels';
import { QueryState } from '../../../Design/QueryState';
import { CollectionSourcesInWorkspace } from './Coverage';

export const CollectionCoverage = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = CollectionSourcesInWorkspace.use({ workspaceId });
    return <section aria-labelledby='collection-catalog'>
        <Typography component='h2' variant='h2' id='collection-catalog'>Source coverage</Typography>
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage='No collectible sources are cataloged for this workspace. You can still track IDs manually.'>
            <ul>{result.data.map(entry => <li key={`${entry.kind}:${entry.collectibleId}`}>
                {entry.provenance.isFixture && <strong>Synthetic fixture · </strong>}
                {collectionKindLabels[entry.kind]} #{entry.collectibleId}: {entry.name} · {entry.sourceLabel}
                <Typography variant='body2'>{entry.version} · {entry.provenance.source} · {entry.provenance.licenseLabel}</Typography>
            </li>)}</ul>
        </QueryState>
    </section>;
};
