// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FlightMapsInWorkspace } from './FlightMaps';
import { flightMapsText } from './flightMapsText';

export const FlightMapsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(flightMapsText);
    const format = useMessageFormat();
    const [zone, setZone] = useState('');
    const [query] = FlightMapsInWorkspace.use({ workspaceId, zone });
    const data = query.hasData ? query.data : undefined;
    const now = new Date();
    const list = new Intl.ListFormat(format.locale);
    const collation = new Intl.Collator(format.locale);

    return <Panel title={text.title}>
        <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
            isEmpty={!data?.zones.length} emptyMessage={text.noMaps}>
            {data?.zones.length ? <Stack spacing={1.5}>
                <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
                <TextField select size='small' label={text.zone} value={data.zone ?? ''} onChange={event => setZone(event.target.value)}>
                    {[...data.zones].sort(collation.compare).map(option => <MenuItem key={option} value={option}>{option}</MenuItem>)}
                </TextField>
                {data.alts.map(({ characterId, name, reading }) => <Box key={characterId.toString()} sx={{ overflowWrap: 'anywhere' }}>
                    <Typography component='h3' variant='subtitle2'>{name}</Typography>
                    <Typography variant='body2' color='text.secondary'>
                        {reading ? format.fill(text.reading, { age: formatRelative(reading.observedAt, now, format.locale) }) : text.unknown}
                    </Typography>
                    {reading && <Typography variant='body2'>
                        {reading.nodes.length ? list.format([...reading.nodes].sort(collation.compare)) : text.empty}
                    </Typography>}
                </Box>)}
            </Stack> : null}
        </QueryState>
    </Panel>;
};
