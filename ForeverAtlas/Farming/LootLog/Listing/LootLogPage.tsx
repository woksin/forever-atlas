// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { Alert, Box, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Link } from 'react-router-dom';
import { useAccessibility } from '../../../Design/AccessibilityContext';
import { formatDateTime } from '../../../Design/DisplayPreferences';
import { QueryState } from '../../../Design/QueryState';
import { ItemLabel, useItemNames, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ItemsObservedInZone, LootLogEntries, type LootWindow } from './Listing';
import { lootMapLabel, lootSourceLabel, WhereToGetIt } from './WhereToGetIt';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';

type Filters = { itemId?: number; mapId?: number; sourceType?: string; sourceId?: number };
const pageSize = 30;

const ZoneItems = ({ workspaceId, mapId, names }: { workspaceId: Guid; mapId: number; names: ItemNames }) => {
    const [result] = ItemsObservedInZone.use({ workspaceId, mapId });
    const { lootLog, whereToGet } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    return (
        <Box component='details'>
            <Typography component='summary' variant='subtitle2' sx={{ cursor: 'pointer' }}>{fillTemplate(lootLog.zoneSummary, { zone: lootMapLabel(whereToGet, mapId) })}</Typography>
            <QueryState {...result} isEmpty={!result.data.length} emptyMessage={lootLog.zoneEmpty}>
                <Box component='ul' sx={{ my: 0.5, pl: 3 }}>
                    {result.data.map(item => <Typography component='li' variant='body2' key={item.itemId}>
                        <ItemLabel itemId={item.itemId} names={names} /> · {fillTemplate(lootLog.zoneItem, { units: item.quantity.toLocaleString(locale), windows: item.timesLooted.toLocaleString(locale) })}
                    </Typography>)}
                </Box>
            </QueryState>
        </Box>
    );
};

const Window = ({ row, names }: { row: LootWindow; names: ItemNames }) => {
    const { preferences } = useAccessibility();
    const { lootLog, whereToGet } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const { observation, provenance } = row;
    return (
        <Paper component='article' variant='outlined' sx={{ p: 1.5 }}>
            <Typography variant='subtitle2'>{formatDateTime(observation.observedAt, preferences.timeFormat)} · {lootMapLabel(whereToGet, observation.mapId)}</Typography>
            <Typography variant='caption' color='text.secondary'>
                {fillTemplate(lootLog.provenance, { version: provenance.addonVersion.toString(), build: provenance.gameBuild.toString() })}
                {!observation.isRateSample && lootLog.incomplete}
            </Typography>
            {observation.sources.map(source => (
                <Box key={`${source.sourceType}:${source.sourceId}`} sx={{ mt: 0.5 }}>
                    <Typography variant='body2'>{lootSourceLabel(whereToGet, source.sourceType, source.sourceId, source.sourceName)}</Typography>
                    {source.items.length > 0 ? (
                        <Box component='ul' sx={{ my: 0, pl: 3 }}>
                            {source.items.map((item, index) => <Typography key={`${item.itemId}:${index}`} component='li' variant='body2'>
                                <ItemLabel itemId={item.itemId} names={names} /> × {item.quantity.toLocaleString(locale)}
                            </Typography>)}
                        </Box>
                    ) : <Typography variant='caption' color='text.secondary'>{lootLog.noItems}</Typography>}
                </Box>
            ))}
        </Paper>
    );
};

const LogEntries = ({ workspaceId, filters, names }: { workspaceId: Guid; filters: Filters; names: ItemNames }) => {
    const [offset, setOffset] = useState(0);
    const { lootLog } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const [result] = LootLogEntries.use({ workspaceId, offset, ...filters });
    const page = result.data[0];
    return (
        <QueryState {...result} isEmpty={!page?.matchingWindows} emptyMessage={lootLog.empty}>
            {page && <>
                {page.windows.map(window => <Window key={window.id.toString()} row={window} names={names} />)}
                <Stack direction='row' spacing={1} alignItems='center'>
                    <Button disabled={result.isPerforming || offset === 0} onClick={() => setOffset(Math.max(0, offset - pageSize))}>{lootLog.previous}</Button>
                    <Button disabled={result.isPerforming || offset + pageSize >= page.matchingWindows} onClick={() => setOffset(offset + pageSize)}>{lootLog.next}</Button>
                    <Typography role='status' variant='body2' color='text.secondary'>{fillTemplate(lootLog.matching, { count: page.matchingWindows.toLocaleString(locale) })}</Typography>
                </Stack>
            </>}
        </QueryState>
    );
};

const idFrom = (fields: FormData, name: string) => Number(fields.get(name)) || undefined;
const idInput = { htmlInput: { min: 1, max: 2147483647, step: 1 } };

const WorkspaceLog = ({ workspaceId }: { workspaceId: Guid }) => {
    const names = useItemNames(workspaceId);
    const { lootLog } = useTranslation(farmingText);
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
                <TextField name='itemId' label={lootLog.itemId} type='number' size='small' slotProps={idInput} />
                <TextField name='mapId' label={lootLog.mapId} type='number' size='small' slotProps={idInput} />
                <TextField select name='sourceType' label={lootLog.sourceType} defaultValue='' size='small' sx={{ minWidth: 140 }}>
                    <MenuItem value=''>{lootLog.anySource}</MenuItem>
                    <MenuItem value='Creature'>{lootLog.creature}</MenuItem>
                    <MenuItem value='GameObject'>{lootLog.gameObject}</MenuItem>
                    <MenuItem value='Item'>{lootLog.item}</MenuItem>
                </TextField>
                <TextField name='sourceId' label={lootLog.sourceId} type='number' size='small' slotProps={idInput} />
                <Button type='submit' variant='outlined'>{lootLog.filter}</Button>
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
    const { common, lootLog } = useTranslation(farmingText);
    return (
        <Stack component='section' spacing={2}>
            <Box><Button component={Link} to={selected ? `/farming?workspace=${selected.id}` : '/farming'}>{lootLog.back}</Button></Box>
            <Typography variant='h1' component='h1'>{lootLog.title}</Typography>
            <Typography color='text.secondary'>{lootLog.intro}</Typography>
            {isFailed ? <Alert severity='error'>{lootLog.workspacesFailed}</Alert> : selected
                ? <WorkspaceLog key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography color='text.secondary'>{isLoading ? common.loading : lootLog.chooseWorkspace}</Typography>}
        </Stack>
    );
};
