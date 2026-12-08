import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RareSightingsInWorkspace } from './Sightings';
import { sightingText } from './sightingText';
import './Sightings.css';

export const SightingsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = RareSightingsInWorkspace.use({ workspaceId });
    const format = useMessageFormat();
    const text = useTranslation(sightingText);
    return (
        <QueryState {...query} hasData={query.hasData} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
            <p className='sightings-text sightings-muted'>{text.respawnUnknown}</p>
            <ul className='sightings-list'>
                {query.data.map(({ characterId, characterName, sighting }) => {
                    const kind = sighting.classification;
                    const label = kind === 'rare' || kind === 'rareelite' || kind === 'elite' || kind === 'worldboss' ? text[kind] : kind;
                    return <li className='sightings-item' key={JSON.stringify([characterId, sighting.name, sighting.zone, kind])}>
                        <span className='sightings-primary'>{`${sighting.name} · ${label}`}</span>
                        <span className='sightings-secondary'>{format.fill(text.lastSeen, { character: characterName, zone: sighting.zone, time: format.instant(sighting.at) })}</span>
                    </li>;
                })}
            </ul>
        </QueryState>
    );
};
