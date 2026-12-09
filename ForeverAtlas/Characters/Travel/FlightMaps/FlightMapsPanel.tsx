// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Dropdown } from '@cratis/components/Dropdown';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FlightMapsInWorkspace } from './FlightMaps';
import { flightMapsText } from './flightMapsText';
import '../Travel.css';

export const FlightMapsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(flightMapsText);
    const format = useMessageFormat();
    const [zone, setZone] = useState('');
    const zoneId = useId();
    const [query] = FlightMapsInWorkspace.use({ workspaceId, zone });
    const data = query.isReady && query.hasData ? query.data : undefined;
    const now = new Date();
    const list = new Intl.ListFormat(format.locale);
    const collation = new Intl.Collator(format.locale);

    return <Panel title={text.title}>
        <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
            isEmpty={!data?.zones.length} emptyMessage={text.noMaps}>
            {data?.zones.length ? <div className='travel-flight-maps'>
                <p className='travel-flight-maps__line travel-flight-maps__line--secondary'>{text.note}</p>
                <div className='travel-flight-maps__zone'>
                    <label id={`${zoneId}-label`} htmlFor={zoneId}>{text.zone}</label>
                    <Dropdown<string | null> id={zoneId} aria-labelledby={`${zoneId}-label`} placeholder='' value={data.zone ?? ''}
                        onChange={value => { if (value != null) setZone(value); }}
                        options={[...data.zones].sort(collation.compare).map(option => ({ value: option, label: option }))} />
                </div>
                {data.alts.map(({ characterId, name, reading }) => <div className='travel-flight-maps__alt' key={characterId.toString()}>
                    <h3 className='travel-flight-maps__heading'>{name}</h3>
                    <p className='travel-flight-maps__line travel-flight-maps__line--secondary'>
                        {reading ? format.fill(text.reading, { age: formatRelative(reading.observedAt, now, format.locale) }) : text.unknown}
                    </p>
                    {reading && <p className='travel-flight-maps__line'>
                        {reading.nodes.length ? list.format([...reading.nodes].sort(collation.compare)) : text.empty}
                    </p>}
                </div>)}
            </div> : null}
        </QueryState>
    </Panel>;
};
