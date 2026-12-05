// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { ItemSources } from './Listing';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText, FarmingText } from '../../farmingText';

export const lootSourceLabel = (text: FarmingText['whereToGet'], type?: string | null, id?: number | null, name?: string | null) => {
    if (!type) return text.unknownSource;
    const identity = `${type}${id == null ? '' : ` #${id}`}`;
    return name ? `${name} (${identity})` : identity;
};

export const lootMapLabel = (text: FarmingText['whereToGet'], id?: number | null) => id == null ? text.unknownZone : fillTemplate(text.map, { id });

const SourceList = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = ItemSources.use({ workspaceId, itemId });
    const { whereToGet } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const percent = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1 });
    return (
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage={whereToGet.empty}>
            <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                {result.data.map(source => (
                    <Box component='li' key={`${source.sourceType}:${source.sourceId}:${source.mapId}`} sx={{ mb: 0.5 }}>
                        <Typography variant='body2'>{lootSourceLabel(whereToGet, source.sourceType, source.sourceId, source.sourceName)} · {lootMapLabel(whereToGet, source.mapId)}</Typography>
                        <Typography variant='caption' color='text.secondary' component='div'>
                            {fillTemplate(whereToGet.counts, { times: source.timesLooted.toLocaleString(locale), quantity: source.quantity.toLocaleString(locale), windows: source.windowsObserved.toLocaleString(locale) })}
                        </Typography>
                        <Typography variant='caption' color='text.secondary' component='div'>
                            {source.observedRate == null ? whereToGet.rateUnavailable :
                                fillTemplate(whereToGet.rate, { percent: percent.format(source.observedRate), drops: source.sampleDrops, windows: source.sampleWindows })}
                        </Typography>
                    </Box>
                ))}
            </Box>
            <Typography variant='caption' color='text.secondary'>{whereToGet.caveat}</Typography>
        </QueryState>
    );
};

export const WhereToGetIt = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [open, setOpen] = useState(false);
    const { whereToGet } = useTranslation(farmingText);
    return (
        <Box component='details' onToggle={event => setOpen(event.currentTarget.open)} sx={{ py: 0.5 }}>
            <Typography component='summary' variant='body2' sx={{ cursor: 'pointer', color: 'primary.main' }}>
                {whereToGet.summary}
            </Typography>
            {open && <SourceList key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} />}
        </Box>
    );
};
