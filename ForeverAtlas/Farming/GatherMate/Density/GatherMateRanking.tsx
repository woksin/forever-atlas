// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Checkbox, FormControlLabel, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { MatrixForWorkspace, type MatrixCharacter } from '../../../Professions/Matrix/Overview/Overview';
import { formatInstant } from '../../money';
import { GatherMateDensityForWorkspace, type GatherMateZone } from './Density';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { scrollTableSx } from '../../../Design/responsive';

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

const RankedZonesTable = ({ rows }: { rows: ReturnType<typeof rankZones> }) => {
    const { gatherRanking: ranking } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    return rows.length === 0
    ? <Typography color='text.secondary'>{ranking.noMatches}</Typography>
    : <TableContainer>
        <Table size='small' aria-label={ranking.tableLabel} sx={scrollTableSx}>
            <TableHead><TableRow><TableCell>{ranking.rank}</TableCell><TableCell>{ranking.zone}</TableCell><TableCell align='right'>{ranking.rankedNodes}</TableCell><TableCell>{ranking.nodeTypes}</TableCell></TableRow></TableHead>
            <TableBody>
                {rows.map(({ zone, types, count }, index) => <TableRow key={zone.mapId}>
                    <TableCell component='th' scope='row'>{index + 1}</TableCell>
                    <TableCell>{fillTemplate(ranking.map, { id: zone.mapId })}</TableCell>
                    <TableCell align='right'>{count.toLocaleString(locale)}{count !== zone.count && ` / ${zone.count.toLocaleString(locale)}`}</TableCell>
                    <TableCell>{types.map(type => fillTemplate(ranking.nodeType, { category: type.category, id: type.nodeTypeId, count: type.count.toLocaleString(locale) })).join(' · ')}</TableCell>
                </TableRow>)}
            </TableBody>
        </Table>
    </TableContainer>;
};

const ZoneRanking = ({ zones, workspaceId }: { zones: readonly GatherMateZone[]; workspaceId: Guid }) => {
    const [matrix, refresh] = MatrixForWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const [showAll, setShowAll] = useState(false);
    const { gatherRanking: ranking } = useTranslation(farmingText);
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
                    : <Typography variant='body2' color='text.secondary'>{ranking.noProfessions}</Typography>}
            </QueryState>
            {categories.size > 0
                ? <FormControlLabel label={ranking.includeAll} control={<Checkbox checked={showAll} onChange={event => setShowAll(event.target.checked)} />} />
                : <Typography variant='body2' color='text.secondary'>{ranking.showingAll}</Typography>}
            <RankedZonesTable rows={rows} />
        </>
    );
};

export const GatherMateRanking = ({ workspaceId }: { workspaceId: string }) => {
    const id = Guid.parse(workspaceId);
    const [result] = GatherMateDensityForWorkspace.use({ workspaceId: id });
    const snapshot = result.data[0]?.snapshot;
    const { gatherRanking: ranking } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;

    return (
        <Panel title={ranking.title}>
            <Typography variant='body2' color='text.secondary'>
                {ranking.intro}
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!snapshot} emptyMessage={ranking.empty}>
                {snapshot && <>
                    <Typography variant='caption' color='text.secondary'>{fillTemplate(ranking.snapshot, { when: formatInstant(snapshot.importedAt, undefined, locale) })}</Typography>
                    <ZoneRanking zones={snapshot.zones} workspaceId={id} />
                </>}
            </QueryState>
        </Panel>
    );
};
