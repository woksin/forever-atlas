// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../Exporting/ExportNotice';
import { Tag } from '@cratis/components/Display';
import { AtlasLink } from '../../Design/AtlasLink';
import { InstanceCapSummary } from '../../Agenda/Instances';
import { DemoChip, Panel } from '../../Design/Planning';
import { PrintActions } from '../../Design/PrintActions';
import { loginRouteSummary, reasonAge, reasonWarning, stopState } from './loginRouteSummary';
import type { LoginReason } from './LoginReason';
import type { LoginRouteInputs } from './useLoginRoute';
import { useLoginRoute } from './useLoginRoute';
import { formatRange } from '../../Design/evidence';
import './LoginRoute.css';

type Route = ReturnType<typeof useLoginRoute>;

const Reason = ({ reason, route }: { reason: LoginReason; route: Route }) => {
    const { checklistText } = route;
    const age = reasonAge(reason, route);
    const warning = reasonWarning(reason, route);
    return <>
        <div className='login-route__reason'>
            <AtlasLink to={reason.to}>{reason.label}</AtlasLink>
            <span className='login-route__caption'>{age}</span>
            {reason.someUndated && <span className='login-route__caption'>{checklistText.undatedEvidence}</span>}
            {warning && <Tag severity='warn' value={warning} />}
            {reason.usesFixture && <Tag severity='secondary' value={checklistText.fixture} />}
        </div>
        {reason.instanceCap && <InstanceCapSummary estimate={reason.instanceCap} />}
    </>;
};

const Stop = ({ stop, route }: { stop: Route['stops'][number]; route: Route }) => {
    const { text, format } = route;
    const { character, rows, first, verifyOnly, low, high } = stop;
    const state = stopState(stop, route);
    return (
        <li className='login-route__stop'>
            <div className='login-route__stop-header'>
                <AtlasLink to={`/characters/${character.id}`} className='login-route__character'>{character.name.toString()}</AtlasLink>
                {character.isDemo && <DemoChip />}
                {state && <Tag severity={verifyOnly ? 'warn' : 'secondary'} value={state} />}
                <span className='login-route__caption'>{format.fill(text.range, { range: formatRange(String(low), String(high), format.locale) })}</span>
            </div>
            {stop.hearth && <span className='login-route__caption login-route__caption--block'>{stop.hearth}</span>}
            <Reason reason={first} route={route} />
            {rows.length > 1 && (
                <details className='login-route__more'>
                    <summary>{format.fill(text.more, { count: rows.length - 1 })}</summary>
                    <ul className='login-route__more-list'>
                        {rows.slice(1).map(row => <li key={row.key}><Reason reason={row} route={route} /></li>)}
                    </ul>
                </details>
            )}
        </li>
    );
};

/** A read-only, workspace-wide route. Character filters in the advisor do not change this list. */
export const LoginRoute = (inputs: LoginRouteInputs) => {
    const route = useLoginRoute(inputs);
    const { text, stops, availableMinutes, loading, unavailable, format } = route;
    return (
        <Panel title={text.title}>
            <p className='login-route__note'>{text.note}</p>
            {loading && <p role='status' className='login-route__text'>{text.loading}</p>}
            {unavailable && <p role='status' className='login-route__text'>{text.unavailable}</p>}
            {!loading && !unavailable && stops.length === 0 && <p role='status' className='login-route__text'>{text.empty}</p>}
            {stops.length > 0 && (
                <>
                    <PrintActions audience={ExportAudience.Private} text={loginRouteSummary(route)} />
                    <span className='login-route__caption'>{availableMinutes === undefined ? text.noBudget : format.fill(text.budget, { minutes: availableMinutes })} · {text.estimateNote}</span>
                    <ol className='login-route__stops'>
                        {stops.map(stop => <Stop key={stop.character.id.toString()} stop={stop} route={route} />)}
                    </ol>
                </>
            )}
        </Panel>
    );
};
