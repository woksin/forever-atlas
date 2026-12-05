// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Link, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { formatRelative } from '../../Design/format';
import { DemoChip, Panel } from '../../Design/Planning';
import { LoginPriority } from './LoginPriority';
import type { LoginReason } from './LoginReason';
import type { LoginRouteInputs } from './useLoginRoute';
import { useLoginRoute } from './useLoginRoute';

type Route = ReturnType<typeof useLoginRoute>;

const Reason = ({ reason, route }: { reason: LoginReason; route: Route }) => {
    const { now, text, checklistText, format } = route;
    const ageLabel = reason.adviceRank === undefined ? checklistText.evidenceAge : checklistText.oldestEvidenceAge;
    const age = reason.evidenceAt
        ? format.fill(ageLabel, { age: formatRelative(reason.evidenceAt, now, format.locale) })
        : checklistText.unknownAge;
    const warning = reason.stale ? text.stale : reason.priority === LoginPriority.Verify ? text.verify : undefined;
    return (
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'baseline', overflowWrap: 'anywhere' }}>
            <Link component={RouterLink} to={reason.to} variant='body2'>{reason.label}</Link>
            <Typography variant='caption' color='text.secondary'>{age}</Typography>
            {reason.someUndated && <Typography variant='caption' color='text.secondary'>{checklistText.undatedEvidence}</Typography>}
            {warning && <Chip size='small' color='warning' label={warning} />}
            {reason.usesFixture && <Chip size='small' variant='outlined' label={checklistText.fixture} />}
        </Box>
    );
};

const Stop = ({ stop, route }: { stop: Route['stops'][number]; route: Route }) => {
    const { text, format } = route;
    const { character, rows, first, fits, stale, verifyOnly, low, high } = stop;
    const state = stale ? text.stale : verifyOnly ? text.verify : fits === true ? text.inSession : fits === false ? text.later : undefined;
    return (
        <Box component='li' sx={{ pl: 0.5 }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', mb: 0.5 }}>
                <Link component={RouterLink} to={`/characters/${character.id}`} sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>{character.name.toString()}</Link>
                {character.isDemo && <DemoChip />}
                {state && <Chip size='small' variant='outlined' color={verifyOnly ? 'warning' : 'default'} label={state} />}
                <Typography variant='caption' color='text.secondary'>{format.fill(text.range, { low, high })}</Typography>
            </Box>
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
                    <Typography variant='caption' color='text.secondary'>{availableMinutes === undefined ? text.noBudget : format.fill(text.budget, { minutes: availableMinutes })} · {text.estimateNote}</Typography>
                    <Box component='ol' sx={{ m: 0, pl: 2.5, display: 'grid', gap: 1.5 }}>
                        {stops.map(stop => <Stop key={stop.character.id.toString()} stop={stop} route={route} />)}
                    </Box>
                </>
            )}
        </Panel>
    );
};
