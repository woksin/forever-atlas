import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
import { Money } from '../../../Design/Planning';
import { authoredRouteText } from '../authoredRouteText';
import type { AuthoredFarmRoutes } from './ListingAuthored';

export type AuthoredRoute = AuthoredFarmRoutes['routes'][number];
export type AuthoredVersion = AuthoredRoute['versions'][number];
export type RouteDefinition = AuthoredVersion['definition'];

export const RouteDefinitionDetails = ({ definition }: { definition: RouteDefinition }) => {
    const text = useTranslation(authoredRouteText);
    const rows = [
        [text.name, definition.name], [text.gameBuild, definition.gameBuild], [text.start, definition.start], [text.end, definition.end],
        [text.zones, definition.zones.join('\n')], [text.waypoints, definition.waypoints.join('\n')],
        [text.requiredLevel, definition.requiredLevel], [text.gear, definition.gear], [text.spec, definition.spec],
        [text.professions, definition.professions], [text.prerequisites, definition.prerequisites], [text.lockoutCap, definition.lockoutCap],
        [text.estimatedMinutes, definition.estimatedMinutes], [text.riskNotes, definition.riskNotes],
    ] as const;
    const candidate = definition.candidate;
    return <>
        <Box component='dl' sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'max-content minmax(0, 1fr)' }, gap: 1 }}>
            {rows.filter(([, value]) => value !== undefined && value !== null && value !== '').map(([label, value]) =>
                <Box key={label} sx={{ display: 'contents' }}>
                    <Typography component='dt' variant='body2' color='text.secondary'>{label}</Typography>
                    <Typography component='dd' variant='body2' sx={{ m: 0, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{value}</Typography>
                </Box>)}
        </Box>
        {candidate && <Box sx={{ overflowWrap: 'anywhere' }}>
            <Typography variant='subtitle2'>{text.candidate}</Typography>
            <Typography variant='body2'>{candidate.source} · {candidate.measuredOn}</Typography>
            <Typography variant='body2'>{text.candidateRate}: <Money copper={candidate.copperPerHour} /></Typography>
            {candidate.conditions && <Typography variant='body2' sx={{ whiteSpace: 'pre-wrap' }}>{candidate.conditions}</Typography>}
        </Box>}
    </>;
};
