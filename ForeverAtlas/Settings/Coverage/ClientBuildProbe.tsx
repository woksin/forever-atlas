// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { CharacterDetail } from '../../Characters/Roster/Detail/Detail';
import { settingsText } from '../settingsText';
import './Coverage.css';

export const ClientBuildProbe = ({ build }: { build: CharacterDetail['clientBuild'] }) => {
    const { coverage: { clientFacts, facts } } = useTranslation(settingsText);
    if (!build) return null;
    const observations = Object.entries({
        [facts.version]: build.version,
        [facts.build]: build.build,
        [facts.buildDate]: build.date,
        [facts.interface]: build.tocVersion,
        [facts.realm]: build.realm,
        [facts.normalizedRealm]: build.normalizedRealm,
        [facts.portal]: build.portal,
        [facts.projectId]: build.projectId,
        [facts.hardcoreActive]: build.hardcoreActive,
        [facts.seasonActive]: build.seasonActive,
        [facts.activeSeasonId]: build.activeSeasonId,
    }).filter(([, value]) => value != null);
    if (observations.length === 0) return null;

    return (
        <details className='coverage-client-facts'>
            <summary>{clientFacts}</summary>
            <dl className='coverage-client-facts__list'>
                {observations.map(([label, value]) => (
                    <div key={label} className='coverage-client-facts__fact'>
                        <dt>{label}</dt>
                        <dd className='coverage-client-facts__value'>{String(value)}</dd>
                    </div>
                ))}
            </dl>
        </details>
    );
};
