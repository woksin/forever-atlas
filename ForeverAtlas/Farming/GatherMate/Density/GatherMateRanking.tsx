// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Checkbox, FormControlLabel, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { MatrixForWorkspace, type MatrixCharacter } from '../../../Professions/Matrix/Overview/Overview';
import { formatInstant } from '../../money';
import { GatherMateDensityForWorkspace, type GatherMateZone } from './Density';

// Labels describe professions, not the names of individual nodes. See the integration's skill-line sources.
const gatheringProfessions = [
    { id: 182, name: 'Herbalism', category: 'Herb Gathering' },
    { id: 186, name: 'Mining', category: 'Mining' },
    { id: 202, name: 'Engineering', category: 'Extract Gas' },
    { id: 356, name: 'Fishing', category: 'Fishing' },
    { id: 393, name: 'Skinning' },
    { id: 794, name: 'Archaeology', category: 'Archaeology' },
];

const professionsOf = (character: MatrixCharacter) => {
    const keys = new Set(character.professions.map(profession => profession.professionKey));
    return gatheringProfessions.filter(({ id, name }) => {
        const key = name.toLowerCase();
        return keys.has(`skill-line:${id}`) || keys.has(`legacy:${key}`) || keys.has(key);
    });
};

const rankZones = (zones: readonly GatherMateZone[], categories: ReadonlySet<string> | undefined) => zones.map(zone => {
    const types = categories ? zone.nodeTypes.filter(node => categories.has(node.category)) : zone.nodeTypes;
    return { zone, types, count: types.reduce((sum, type) => sum + type.count, 0) };
}).filter(row => row.count > 0).sort((left, right) => right.count - left.count || left.zone.mapId - right.zone.mapId);

const RankedZonesTable = ({ rows }: { rows: ReturnType<typeof rankZones> }) => rows.length === 0
    ? <Typography color='text.secondary'>No imported nodes match the recorded professions.</Typography>
    : <TableContainer>
        <Table size='small' aria-label='GatherMate2 zones ranked by recorded node count'>
            <TableHead><TableRow><TableCell>Rank</TableCell><TableCell>Zone</TableCell><TableCell align='right'>Ranked nodes</TableCell><TableCell>Node types</TableCell></TableRow></TableHead>
            <TableBody>
                {rows.map(({ zone, types, count }, index) => <TableRow key={zone.mapId}>
                    <TableCell>{index + 1}</TableCell>
                    <TableCell>Map {zone.mapId}</TableCell>
                    <TableCell align='right'>{count.toLocaleString()}{count !== zone.count && ` / ${zone.count.toLocaleString()}`}</TableCell>
                    <TableCell>{types.map(type => `${type.category} ID ${type.nodeTypeId}: ${type.count.toLocaleString()}`).join(' · ')}</TableCell>
                </TableRow>)}
            </TableBody>
        </Table>
    </TableContainer>;

const ZoneRanking = ({ zones, workspaceId }: { zones: readonly GatherMateZone[]; workspaceId: Guid }) => {
    const [matrix, refresh] = MatrixForWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const [showAll, setShowAll] = useState(false);
    useRefreshOn(revision, () => { refresh({ workspaceId }); });

    const characters = (matrix.isSuccess && matrix.hasData ? matrix.data.characters : []).map(character => ({
        id: character.characterId.toString(), name: character.characterName, professions: professionsOf(character),
    })).filter(character => character.professions.length > 0);
    const categories = new Set(characters.flatMap(character => character.professions.flatMap(profession => profession.category ? [profession.category] : [])));
    const rows = rankZones(zones, !showAll && categories.size > 0 ? categories : undefined);

    return (
        <>
            <QueryState isPerforming={matrix.isPerforming} hasData={matrix.hasData} isAuthorized={matrix.isAuthorized} isSuccess={matrix.isSuccess}>
                {characters.length > 0
                    ? <Box component='ul' sx={{ my: 0, pl: 2.5 }}>
                        {characters.map(character => <Typography key={character.id} component='li' variant='body2'>
                            {character.name}: {character.professions.map(profession => profession.name).join(', ')}
                        </Typography>)}
                    </Box>
                    : <Typography variant='body2' color='text.secondary'>No matching gathering professions were recorded. Unobserved professions are unknown.</Typography>}
            </QueryState>
            {categories.size > 0
                ? <FormControlLabel label='Include nodes outside recorded professions' control={<Checkbox checked={showAll} onChange={event => setShowAll(event.target.checked)} />} />
                : <Typography variant='body2' color='text.secondary'>Showing all imported nodes; no supported profession filter is available.</Typography>}
            <RankedZonesTable rows={rows} />
        </>
    );
};

export const GatherMateRanking = ({ workspaceId }: { workspaceId: string }) => {
    const id = Guid.parse(workspaceId);
    const [result] = GatherMateDensityForWorkspace.use({ workspaceId: id });
    const snapshot = result.data[0]?.snapshot;

    return (
        <Panel title='Gathering zones · GatherMate2'>
            <Typography variant='body2' color='text.secondary'>
                Imported node count per map is a density proxy, not nodes per area, current spawn availability or expected gold.
                Rankings depend on which places the file covers.
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!snapshot} emptyMessage='Import a GatherMate2 SavedVariables file to compare zones.'>
                {snapshot && <>
                    <Typography variant='caption' color='text.secondary'>GatherMate2 base data · imported {formatInstant(snapshot.importedAt)}</Typography>
                    <ZoneRanking zones={snapshot.zones} workspaceId={id} />
                </>}
            </QueryState>
        </Panel>
    );
};
