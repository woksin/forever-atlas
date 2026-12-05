// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { Alert, Box, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { Link } from 'react-router-dom';
import { useAccessibility } from '../../../Design/AccessibilityContext';
import { formatDateTime } from '../../../Design/DisplayPreferences';
import { QueryState } from '../../../Design/QueryState';
import { ItemLabel, useItemNames, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ItemsObservedInZone, LootLogEntries, type LootWindow } from './Listing';
import { lootMapLabel, lootSourceLabel, WhereToGetIt } from './WhereToGetIt';

type Filters = { itemId?: number; mapId?: number; sourceType?: string; sourceId?: number };
const pageSize = 30;

const ZoneItems = ({ workspaceId, mapId, names }: { workspaceId: Guid; mapId: number; names: ItemNames }) => {
    const [result] = ItemsObservedInZone.use({ workspaceId, mapId });
    return (
        <Box component='details'>
            <Typography component='summary' variant='subtitle2' sx={{ cursor: 'pointer' }}>Items observed in {lootMapLabel(mapId)} (all imported windows)</Typography>
            <QueryState {...result} isEmpty={!result.data.length} emptyMessage='No items observed in this zone.'>
                <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                    {result.data.map(item => <Typography component='li' variant='body2' key={item.itemId}>
                        <ItemLabel itemId={item.itemId} names={names} /> · {item.quantity.toLocaleString()} units · {item.timesLooted.toLocaleString()} windows
                    </Typography>)}
                </Box>
            </QueryState>
        </Box>
    );
};

const Window = ({ row, names }: { row: LootWindow; names: ItemNames }) => {
    const { preferences } = useAccessibility();
    const { observation, provenance } = row;
    return (
        <Paper component='article' variant='outlined' sx={{ p: 1.5 }}>
            <Typography variant='subtitle2'>{formatDateTime(observation.observedAt, preferences.timeFormat)} · {lootMapLabel(observation.mapId)}</Typography>
            <Typography variant='caption' color='text.secondary'>
                Forever Atlas addon · v{provenance.addonVersion.toString()} · game build {provenance.gameBuild.toString()}
                {!observation.isRateSample && ' · Incomplete capture'}
            </Typography>
            {observation.sources.map(source => (
                <Box key={`${source.sourceType}:${source.sourceId}`} sx={{ mt: 0.5 }}>
                    <Typography variant='body2'>{lootSourceLabel(source.sourceType, source.sourceId, source.sourceName)}</Typography>
                    {source.items.length > 0 ? (
                        <Box component='ul' sx={{ my: 0, pl: 3 }}>
                            {source.items.map((item, index) => <Typography key={`${item.itemId}:${index}`} component='li' variant='body2'>
                                <ItemLabel itemId={item.itemId} names={names} /> × {item.quantity.toLocaleString()}
                            </Typography>)}
                        </Box>
                    ) : <Typography variant='caption' color='text.secondary'>No item in the captured slots for this source.</Typography>}
                </Box>
            ))}
        </Paper>
    );
};

const LogEntries = ({ workspaceId, filters, names }: { workspaceId: Guid; filters: Filters; names: ItemNames }) => {
    const [offset, setOffset] = useState(0);
    const [result] = LootLogEntries.use({ workspaceId, offset, ...filters });
    const page = result.data[0];
    return (
        <QueryState {...result} isEmpty={!page?.matchingWindows} emptyMessage='No captured loot windows match. Import ForeverAtlas.lua in Settings after logging loot in game.'>
            {page && <>
                {page.windows.map(window => <Window key={window.id.toString()} row={window} names={names} />)}
                <Stack direction='row' spacing={1} alignItems='center'>
                    <Button disabled={result.isPerforming || offset === 0} onClick={() => setOffset(Math.max(0, offset - pageSize))}>Previous</Button>
                    <Button disabled={result.isPerforming || offset + pageSize >= page.matchingWindows} onClick={() => setOffset(offset + pageSize)}>Next</Button>
                    <Typography role='status' variant='body2' color='text.secondary'>{page.matchingWindows.toLocaleString()} matching windows</Typography>
                </Stack>
            </>}
        </QueryState>
    );
};

const idFrom = (fields: FormData, name: string) => Number(fields.get(name)) || undefined;
const idInput = { htmlInput: { min: 1, max: 2147483647, step: 1 } };

const WorkspaceLog = ({ workspaceId }: { workspaceId: Guid }) => {
    const names = useItemNames(workspaceId);
    const [filters, setFilters] = useState<Filters>({});
    const apply = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const fields = new FormData(event.currentTarget);
        setFilters({ itemId: idFrom(fields, 'itemId'), mapId: idFrom(fields, 'mapId'), sourceId: idFrom(fields, 'sourceId'),
            sourceType: String(fields.get('sourceType') ?? '') || undefined });
    };
    return (
        <>
            <Box component='form' onSubmit={apply} sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <TextField name='itemId' label='Item ID' type='number' size='small' slotProps={idInput} />
                <TextField name='mapId' label='Map ID' type='number' size='small' slotProps={idInput} />
                <TextField select name='sourceType' label='Source type' defaultValue='' size='small' sx={{ minWidth: 140 }}>
                    <MenuItem value=''>Any source</MenuItem>
                    <MenuItem value='Creature'>Creature</MenuItem>
                    <MenuItem value='GameObject'>Game object</MenuItem>
                    <MenuItem value='Item'>Item</MenuItem>
                </TextField>
                <TextField name='sourceId' label='NPC or object ID' type='number' size='small' slotProps={idInput} />
                <Button type='submit' variant='outlined'>Filter</Button>
            </Box>
            {filters.itemId && <Box>
                <ItemLabel itemId={filters.itemId} names={names} />
                <WhereToGetIt workspaceId={workspaceId} itemId={filters.itemId} />
            </Box>}
            {filters.mapId && <ZoneItems key={filters.mapId} workspaceId={workspaceId} mapId={filters.mapId} names={names} />}
            <LogEntries key={JSON.stringify(filters)} workspaceId={workspaceId} filters={filters} names={names} />
        </>
    );
};

export const LootLogPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Stack component='section' spacing={2}>
            <Box><Button component={Link} to={selected ? `/farming?workspace=${selected.id}` : '/farming'}>Back to Farming</Button></Box>
            <Typography variant='h1' component='h1'>Loot log</Typography>
            <Typography color='text.secondary'>Your own addon observations, not a drop table. The log records visible loot slots, not confirmed pickups or all kills and opens.</Typography>
            {isFailed ? <Alert severity='error'>Workspaces could not be loaded.</Alert> : selected
                ? <WorkspaceLog key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'Choose a workspace to view loot observations.'}</Typography>}
        </Stack>
    );
};
