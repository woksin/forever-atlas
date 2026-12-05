// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { ItemSources } from './Listing';

export const lootSourceLabel = (type?: string | null, id?: number | null, name?: string | null) => {
    if (!type) return 'Unknown source';
    const identity = `${type}${id == null ? '' : ` #${id}`}`;
    return name ? `${name} (${identity})` : identity;
};

export const lootMapLabel = (id?: number | null) => id == null ? 'Unknown zone' : `Map #${id}`;

const percent = new Intl.NumberFormat(undefined, { style: 'percent', maximumFractionDigits: 1 });

const SourceList = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = ItemSources.use({ workspaceId, itemId });
    return (
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage='No personal loot observations for this item yet.'>
            <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                {result.data.map(source => (
                    <Box component='li' key={`${source.sourceType}:${source.sourceId}:${source.mapId}`} sx={{ mb: 0.5 }}>
                        <Typography variant='body2'>{lootSourceLabel(source.sourceType, source.sourceId, source.sourceName)} · {lootMapLabel(source.mapId)}</Typography>
                        <Typography variant='caption' color='text.secondary' component='div'>
                            {source.timesLooted.toLocaleString()} times looted · {source.quantity.toLocaleString()} units · {source.windowsObserved.toLocaleString()} loot windows observed
                        </Typography>
                        <Typography variant='caption' color='text.secondary' component='div'>
                            {source.observedRate == null ? 'Observed rate unavailable' :
                                `${percent.format(source.observedRate)} — your observed rate, small sample (${source.sampleDrops}/${source.sampleWindows} eligible windows)`}
                        </Typography>
                    </Box>
                ))}
            </Box>
            <Typography variant='caption' color='text.secondary'>Only captured loot windows, not all kills or opens. Rates exclude incomplete captures and are not game drop rates.</Typography>
        </QueryState>
    );
};

export const WhereToGetIt = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [open, setOpen] = useState(false);
    return (
        <Box component='details' onToggle={event => setOpen(event.currentTarget.open)} sx={{ py: 0.5 }}>
            <Typography component='summary' variant='body2' sx={{ cursor: 'pointer', color: 'primary.main' }}>
                Where to get it (your observations)
            </Typography>
            {open && <SourceList key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} />}
        </Box>
    );
};
