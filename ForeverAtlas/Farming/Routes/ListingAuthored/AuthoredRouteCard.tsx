import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Chip, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { Metric, Money } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { authoredRouteText } from '../authoredRouteText';
import { RouteDefinitionDetails, type AuthoredRoute, type AuthoredVersion, type RouteDefinition } from './RouteDefinitionDetails';
import type { AuthoredFarmRoutes } from './ListingAuthored';

const downloadRoute = (definition: RouteDefinition) => {
    const url = URL.createObjectURL(new Blob([JSON.stringify({ schema: 1, route: definition }, null, 2)], { type: 'application/json' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'forever-atlas-farm-route.json';
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 0);
};

interface Props {
    route: AuthoredRoute;
    results: ReadonlyMap<string, AuthoredFarmRoutes['results'][number]>;
    onEdit: (version: AuthoredVersion) => void;
}

export const AuthoredRouteCard = ({ route, results, onEdit }: Props) => {
    const text = useTranslation(authoredRouteText);
    const format = useMessageFormat();
    const [selected, setSelected] = useState('');
    const defaultVersion = route.versions.find(version => version.id.toString() === route.currentVersionId?.toString()) ?? route.versions.at(-1);
    const version = route.versions.find(row => row.id.toString() === selected) ?? defaultVersion;
    if (!version || !defaultVersion) return null;
    const result = results.get(version.id.toString());

    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1.5}>
            <Stack direction='row' spacing={1} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography component='h3' variant='subtitle1' sx={{ overflowWrap: 'anywhere' }}>{defaultVersion.definition.name}</Typography>
                {version.id.toString() === route.currentVersionId?.toString() && <Chip size='small' label={text.current} />}
                {route.currentVersionId == null && <Chip size='small' label={text.withdrawn} />}
            </Stack>
            <TextField select size='small' label={text.version} value={version.id.toString()} onChange={event => setSelected(event.target.value)}>
                {route.versions.map((row, index) => <MenuItem key={row.id.toString()} value={row.id.toString()}>
                    {format.fill(text.versionLabel, { number: index + 1, build: row.definition.gameBuild })}
                </MenuItem>)}
            </TextField>
            <RouteDefinitionDetails definition={version.definition} />
            <Box>
                <Typography variant='subtitle2'>{text.measured}</Typography>
                {result && <Typography color='text.secondary' variant='body2'>
                    {format.fill(text.measuredCounts, { rated: result.ratedSessions, finished: result.finishedSessions })}
                </Typography>}
                <Stack direction='row' spacing={2} sx={{ flexWrap: 'wrap' }}>
                    <Metric label={text.median} value={<Money copper={result?.medianRealizedCopperPerHour} />} />
                    <Metric label={text.best} value={<Money copper={result?.bestRealizedCopperPerHour} />} />
                </Stack>
                <Typography color='text.secondary' variant='caption'>{text.basis}</Typography>
            </Box>
            <Stack direction='row' spacing={1} sx={{ flexWrap: 'wrap' }}>
                <Button variant='outlined' onClick={() => onEdit(version)}>{text.edit}</Button>
                <Button onClick={() => downloadRoute(version.definition)}>{text.exportFile}</Button>
            </Stack>
            <Typography color='text.secondary' variant='caption'>{text.fileNotice}</Typography>
        </Stack>
    </Paper>;
};
