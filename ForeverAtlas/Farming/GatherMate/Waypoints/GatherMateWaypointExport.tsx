// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Autocomplete, Button, createFilterOptions, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useMemo, useState } from 'react';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatInstant } from '../../money';
import { GatherMateWaypointsForWorkspace } from './Waypoints';
import { WaypointCommands } from './WaypointCommands';
import { decodeCoordinate, mapPercent, type MapPoint } from './waypointRoute';

type ImportedNode = Readonly<{ mapId: number; category: string; nodeTypeId: number; packedCoordinate: number }>;
type StartOption = MapPoint & Readonly<{ label: string }>;

const typeLabel = (node: ImportedNode) => `${node.category} ID ${node.nodeTypeId}`;
const filterMaps = createFilterOptions<number>({ limit: 80 });
const filterTypes = createFilterOptions<string>({ limit: 80 });
const filterStarts = createFilterOptions<StartOption>({ limit: 80 });

const MapRoutePlanner = ({ workspaceId, mapId, nodes }: { workspaceId: string; mapId: number; nodes: readonly ImportedNode[] }) => {
    const [types, setTypes] = useState<string[]>([]);
    const [start, setStart] = useState<StartOption | null>(null);
    const [showCommands, setShowCommands] = useState(false);
    const availableTypes = useMemo(() => [...new Set(nodes.map(typeLabel))], [nodes]);
    const points = useMemo(() => {
        const selected = new Set(types);
        return nodes.filter(node => selected.has(typeLabel(node))).map(node => {
            const { x, y } = decodeCoordinate(node.packedCoordinate);
            return { x, y, label: `${mapPercent(x)}, ${mapPercent(y)} · ${typeLabel(node)}` };
        });
    }, [nodes, types]);
    const startIndex = start ? points.findIndex(point => point.label === start.label) : -1;

    return (
        <>
            <Autocomplete multiple limitTags={2} size='small' options={availableTypes} value={types} filterOptions={filterTypes}
                onChange={(_, value) => { setTypes(value); setStart(null); setShowCommands(false); }}
                renderInput={params => <TextField {...params} label='Node types' />} />
            <Autocomplete size='small' options={points} value={start} disabled={points.length === 0} filterOptions={filterStarts}
                getOptionLabel={point => point.label} isOptionEqualToValue={(option, value) => option.label === value.label}
                onChange={(_, value) => { setStart(value); setShowCommands(false); }}
                renderInput={params => <TextField {...params} label='Starting node'
                    helperText='Select a node or search by coordinates or node type.' />} />
            <Stack direction='row'>
                <Button variant='outlined' disabled={startIndex < 0} onClick={() => setShowCommands(!showCommands)} aria-expanded={showCommands}>
                    {showCommands ? 'Close route preview' : 'Generate route'}
                </Button>
            </Stack>
            {showCommands && startIndex >= 0 && <WaypointCommands workspaceId={workspaceId} mapId={mapId} points={points} startIndex={startIndex} />}
        </>
    );
};

const MapSelector = ({ workspaceId, nodes }: { workspaceId: string; nodes: readonly ImportedNode[] }) => {
    const [mapId, setMapId] = useState<number | null>(null);
    const maps = useMemo(() => [...new Set(nodes.map(node => node.mapId))].sort((a, b) => a - b), [nodes]);
    const nodesOnMap = useMemo(() => nodes.filter(node => node.mapId === mapId), [nodes, mapId]);
    return (
        <>
            <Autocomplete size='small' options={maps} value={mapId} filterOptions={filterMaps} getOptionLabel={id => `Map ${id}`}
                onChange={(_, value) => setMapId(value)} renderInput={params => <TextField {...params} label='Map' />} />
            {mapId !== null && <MapRoutePlanner key={mapId} workspaceId={workspaceId} mapId={mapId} nodes={nodesOnMap} />}
        </>
    );
};

const ImportedRoutes = ({ workspaceId }: { workspaceId: string }) => {
    const [result] = GatherMateWaypointsForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const snapshot = result.data[0];
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!snapshot} emptyMessage='Import a GatherMate2 SavedVariables file to plan a route.'>
            {snapshot && <>
                <Typography variant='caption' color='text.secondary'>GatherMate2 base data · imported {formatInstant(snapshot.importedAt)}</Typography>
                <MapSelector key={snapshot.fingerprint} workspaceId={workspaceId} nodes={snapshot.nodes} />
            </>}
        </QueryState>
    );
};

export const GatherMateWaypointExport = ({ workspaceId }: { workspaceId: string }) => {
    const [open, setOpen] = useState(false);
    return (
        <Panel title='TomTom waypoint export'>
            <Typography variant='body2' color='text.secondary'>
                Order imported nodes with a nearest-neighbour heuristic. It uses map coordinates, not terrain or travel time,
                and does not predict spawns or send anything to the game.
            </Typography>
            <Stack direction='row'>
                <Button onClick={() => setOpen(!open)} aria-expanded={open}>{open ? 'Close planner' : 'Plan a waypoint route'}</Button>
            </Stack>
            {open && <ImportedRoutes key={workspaceId} workspaceId={workspaceId} />}
        </Panel>
    );
};
