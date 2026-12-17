import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Chip } from '@cratis/components/Display';
import { Metric, Money } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { CharacterOption } from '../../useCharacterNames';
import { authoredRouteText } from '../authoredRouteText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { RouteDefinitionDetails, type AuthoredRoute, type AuthoredVersion, type RouteDefinition } from './RouteDefinitionDetails';
import type { AuthoredFarmRoutes } from './ListingAuthored';
import { classicRouteXp } from './classicRouteXp';
import '../routes.css';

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
    xpCharacter?: CharacterOption;
    onEdit: (version: AuthoredVersion) => void;
}

export const AuthoredRouteCard = ({ route, results, xpCharacter, onEdit }: Props) => {
    const text = useTranslation(authoredRouteText);
    const format = useMessageFormat();
    const [selected, setSelected] = useState('');
    const defaultVersion = route.versions.find(version => version.id.toString() === route.currentVersionId?.toString()) ?? route.versions[route.versions.length - 1];
    const version = route.versions.find(row => row.id.toString() === selected) ?? defaultVersion;
    if (!version || !defaultVersion) return null;
    const result = results.get(version.id.toString());
    const { creatureLevelMin, creatureLevelMax } = version.definition;
    const xp = text.xpStatus[classicRouteXp(xpCharacter?.level, creatureLevelMin, creatureLevelMax)];

    return <Surface className='farm-routes__card'>
        <div className='farm-routes__stack farm-routes__stack--card'>
            <div className='farm-routes__row'>
                <h3 className='farm-routes__subtitle'>{defaultVersion.definition.name}</h3>
                {version.id.toString() === route.currentVersionId?.toString() && <Chip label={text.current} />}
                {route.currentVersionId == null && <Chip label={text.withdrawn} />}
            </div>
            <LabeledDropdown label={text.version} value={version.id.toString()} onChange={setSelected}
                options={route.versions.map((row, index) => ({ value: row.id.toString(), label: format.fill(text.versionLabel, { number: index + 1, build: row.definition.gameBuild }) }))} />
            <p className='farm-routes__body'>{xpCharacter
                ? format.fill(text.xpForCharacter, { character: xpCharacter.name, status: xp })
                : format.fill(text.xpWithoutCharacter, { status: xp })}</p>
            <RouteDefinitionDetails definition={version.definition} />
            <div>
                <h6 className='farm-routes__label'>{text.measured}</h6>
                {result && <p className='farm-routes__body farm-routes__body--muted'>
                    {format.fill(text.measuredCounts, { rated: result.ratedSessions, finished: result.finishedSessions })}
                </p>}
                <div className='farm-routes__row farm-routes__row--wide'>
                    <Metric label={text.median} value={<Money copper={result?.medianRealizedCopperPerHour} />} />
                    <Metric label={text.best} value={<Money copper={result?.bestRealizedCopperPerHour} />} />
                </div>
                <span className='farm-routes__caption'>{text.basis}</span>
            </div>
            <div className='farm-routes__row'>
                <Button variant='outline' onClick={() => onEdit(version)}>{text.edit}</Button>
                <Button variant='ghost' onClick={() => downloadRoute(version.definition)}>{text.exportFile}</Button>
            </div>
            <span className='farm-routes__caption'>{text.fileNotice}</span>
        </div>
    </Surface>;
};
