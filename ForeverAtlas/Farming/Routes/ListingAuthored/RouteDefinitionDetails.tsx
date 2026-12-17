import { useTranslation } from '@cratis/arc.react';
import { Money } from '../../../Design/Planning';
import { authoredRouteText } from '../authoredRouteText';
import type { AuthoredFarmRoutes } from './ListingAuthored';
import '../routes.css';

export type AuthoredRoute = AuthoredFarmRoutes['routes'][number];
export type AuthoredVersion = AuthoredRoute['versions'][number];
export type RouteDefinition = AuthoredVersion['definition'];

export const RouteDefinitionDetails = ({ definition }: { definition: RouteDefinition }) => {
    const text = useTranslation(authoredRouteText);
    const rows = [
        [text.name, definition.name], [text.gameBuild, definition.gameBuild], [text.start, definition.start], [text.end, definition.end],
        [text.zones, definition.zones.join('\n')], [text.waypoints, definition.waypoints.join('\n')],
        [text.requiredLevel, definition.requiredLevel], [text.creatureLevelMin, definition.creatureLevelMin],
        [text.creatureLevelMax, definition.creatureLevelMax], [text.gear, definition.gear], [text.spec, definition.spec],
        [text.professions, definition.professions], [text.prerequisites, definition.prerequisites], [text.lockoutCap, definition.lockoutCap],
        [text.estimatedMinutes, definition.estimatedMinutes], [text.riskNotes, definition.riskNotes],
    ] as const;
    const candidate = definition.candidate;
    return <>
        <dl className='farm-routes__definition'>
            {rows.filter(([, value]) => value !== undefined && value !== null && value !== '').map(([label, value]) =>
                <div key={label} className='farm-routes__definition-row'>
                    <dt className='farm-routes__body farm-routes__body--muted'>{label}</dt>
                    <dd className='farm-routes__body farm-routes__body--wrap'>{value}</dd>
                </div>)}
        </dl>
        {candidate && <div className='farm-routes__candidate'>
            <h6 className='farm-routes__label'>{text.candidate}</h6>
            <p className='farm-routes__body'>{candidate.source} · {candidate.measuredOn}</p>
            <p className='farm-routes__body'>{text.candidateRate}: <Money copper={candidate.copperPerHour} /></p>
            {candidate.conditions && <p className='farm-routes__body farm-routes__body--wrap'>{candidate.conditions}</p>}
        </div>}
    </>;
};
