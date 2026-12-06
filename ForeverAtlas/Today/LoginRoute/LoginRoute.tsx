// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../Exporting/ExportNotice';
import { Box, Chip, Link, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { InstanceCapSummary } from '../../Agenda/Instances';
import { DemoChip, Panel } from '../../Design/Planning';
import { PrintActions } from '../../Design/PrintActions';
import { loginRouteSummary, reasonAge, reasonWarning, stopState } from './loginRouteSummary';
import type { LoginReason } from './LoginReason';
import type { LoginRouteInputs } from './useLoginRoute';
import { useLoginRoute } from './useLoginRoute';
import { formatRange } from '../../Design/evidence';

type Route = ReturnType<typeof useLoginRoute>;

const Reason = ({ reason, route }: { reason: LoginReason; route: Route }) => {
    const { checklistText } = route;
    const age = reasonAge(reason, route);
    const warning = reasonWarning(reason, route);
    return <>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'baseline', overflowWrap: 'anywhere' }}>
            <Link component={RouterLink} to={reason.to} variant='body2'>{reason.label}</Link>
            <Typography variant='caption' color='text.secondary'>{age}</Typography>
            {reason.someUndated && <Typography variant='caption' color='text.secondary'>{checklistText.undatedEvidence}</Typography>}
            {warning && <Chip size='small' color='warning' label={warning} />}
            {reason.usesFixture && <Chip size='small' variant='outlined' label={checklistText.fixture} />}
        </Box>
        {reason.instanceCap && <InstanceCapSummary estimate={reason.instanceCap} />}
    </>;
};

const Stop = ({ stop, route }: { stop: Route['stops'][number]; route: Route }) => {
    const { text, format } = route;
    const { character, rows, first, verifyOnly, low, high } = stop;
    const state = stopState(stop, route);
    return (
        <Box component='li' sx={{ pl: 0.5 }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', mb: 0.5 }}>
                <Link component={RouterLink} to={`/characters/${character.id}`} sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>{character.name.toString()}</Link>
                {character.isDemo && <DemoChip />}
                {state && <Chip size='small' variant='outlined' color={verifyOnly ? 'warning' : 'default'} label={state} />}
                <Typography variant='caption' color='text.secondary'>{format.fill(text.range, { range: formatRange(String(low), String(high), format.locale) })}</Typography>
            </Box>
            {stop.hearth && <Typography variant='caption' color='text.secondary' sx={{ display: 'block', overflowWrap: 'anywhere' }}>{stop.hearth}</Typography>}
            <Reason reason={first} route={route} />
            {rows.length > 1 && (
                <Box component='details' sx={{ mt: 0.5 }}>
                    <Typography component='summary' variant='body2' sx={{ cursor: 'pointer', width: 'fit-content' }}>
                        {format.fill(text.more, { count: rows.length - 1 })}
                    </Typography>
                    <Box component='ul' sx={{ pl: 2.5, display: 'grid', gap: 0.5 }}>
                        {rows.slice(1).map(row => <li key={row.key}><Reason reason={row} route={route} /></li>)}
                    </Box>
                </Box>
            )}
        </Box>
    );
};

/** A read-only, workspace-wide route. Character filters in the advisor do not change this list. */
export const LoginRoute = (inputs: LoginRouteInputs) => {
    const route = useLoginRoute(inputs);
    const { text, stops, availableMinutes, loading, unavailable, format } = route;
    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            {loading && <Typography role='status' variant='body2'>{text.loading}</Typography>}
            {unavailable && <Typography role='status' variant='body2'>{text.unavailable}</Typography>}
            {!loading && !unavailable && stops.length === 0 && <Typography role='status' variant='body2'>{text.empty}</Typography>}
            {stops.length > 0 && (
                <>
                    <PrintActions audience={ExportAudience.Private} text={loginRouteSummary(route)} />
                    <Typography variant='caption' color='text.secondary'>{availableMinutes === undefined ? text.noBudget : format.fill(text.budget, { minutes: availableMinutes })} · {text.estimateNote}</Typography>
                    <Box component='ol' sx={{ m: 0, pl: 2.5, display: 'grid', gap: 1.5 }}>
                        {stops.map(stop => <Stop key={stop.character.id.toString()} stop={stop} route={route} />)}
                    </Box>
                </>
            )}
        </Panel>
    );
};
