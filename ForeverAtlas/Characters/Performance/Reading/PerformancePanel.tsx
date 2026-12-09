// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { useId, useState } from 'react';
import { useNow } from '../../../Agenda/useNow';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { PerformanceTrend } from './PerformanceTrend';
import { PerformanceHistoryForCharacter } from './Reading';
import { performanceText } from './performanceText';
import './PerformancePanel.css';

export const PerformancePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(performanceText);
    const format = useMessageFormat();
    const titleId = useId();
    const now = useNow();
    const [selected, setSelected] = useState<number>();
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const [result] = PerformanceHistoryForCharacter.use({ workspaceId, characterId, timeZoneId });
    const history = result.data.find(row => row.id.toString() === characterId.toString() && row.workspaceId.toString() === workspaceId.toString());
    const encounters = new Map<number, string>();
    for (const { encounter } of history?.points ?? []) {
        if (!encounters.has(encounter.encounterId)) encounters.set(encounter.encounterId, encounter.encounterName);
    }
    const encounterId = selected !== undefined && encounters.has(selected) ? selected : encounters.keys().next().value;
    const points = history?.points.filter(point => point.encounter.encounterId === encounterId).reverse() ?? [];
    return <Surface as='section' className='performance-panel' aria-labelledby={titleId}>
        <h2 id={titleId} className='performance-panel__title'>{text.title}</h2>
        <p className='performance-panel__text performance-panel__text--secondary'>{text.note}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={!history || points.length === 0} emptyMessage={text.notObserved}>
            {history && <>
                <p className='performance-panel__text performance-panel__text--secondary'>{format.fill(text.fileAge, {
                    when: format.instant(history.fileModifiedAt), age: formatRelative(history.fileModifiedAt, now, format.locale),
                })}</p>
                <div className='performance-panel__encounter'>
                    <label id={`${titleId}-encounter-label`} htmlFor={`${titleId}-encounter`}>{text.encounter}</label>
                    <Dropdown<number | null> id={`${titleId}-encounter`} aria-labelledby={`${titleId}-encounter-label`} placeholder='' value={encounterId ?? null}
                        onChange={value => { if (value != null) setSelected(value); }}
                        options={[...encounters].map(([id, name]) => ({ value: id, label: `${name} (#${id})` }))} />
                </div>
                <p className='performance-panel__text performance-panel__text--secondary'>{text.contextNote}</p>
                <div className='performance-panel__table'><PerformanceTrend points={points} /></div>
            </>}
        </QueryState>
    </Surface>;
};
