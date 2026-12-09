// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { ItemSources } from './Listing';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText, FarmingText } from '../../farmingText';
import './WhereToGetIt.css';

export const lootSourceLabel = (text: FarmingText['whereToGet'], type?: string | null, id?: number | null, name?: string | null) => {
    if (!type) return text.unknownSource;
    const identity = `${type}${id == null ? '' : ` #${id}`}`;
    return name ? `${name} (${identity})` : identity;
};

export const lootMapLabel = (text: FarmingText['whereToGet'], id?: number | null) => id == null ? text.unknownZone : fillTemplate(text.map, { id });

const SourceList = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = ItemSources.use({ workspaceId, itemId });
    const { whereToGet } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const percent = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1 });
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={whereToGet.empty}>
            <ul className='where-to-get-it__sources'>
                {result.data.map(source => (
                    <li key={`${source.sourceType}:${source.sourceId}:${source.mapId}`} className='where-to-get-it__source'>
                        <p className='where-to-get-it__label'>{lootSourceLabel(whereToGet, source.sourceType, source.sourceId, source.sourceName)} · {lootMapLabel(whereToGet, source.mapId)}</p>
                        <div className='where-to-get-it__caption'>
                            {fillTemplate(whereToGet.counts, { times: source.timesLooted.toLocaleString(locale), quantity: source.quantity.toLocaleString(locale), windows: source.windowsObserved.toLocaleString(locale) })}
                        </div>
                        <div className='where-to-get-it__caption'>
                            {source.observedRate == null ? whereToGet.rateUnavailable :
                                fillTemplate(whereToGet.rate, { percent: percent.format(source.observedRate), drops: source.sampleDrops, windows: source.sampleWindows })}
                        </div>
                    </li>
                ))}
            </ul>
            <span className='where-to-get-it__caption'>{whereToGet.caveat}</span>
        </QueryState>
    );
};

export const WhereToGetIt = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [open, setOpen] = useState(false);
    const { whereToGet } = useTranslation(farmingText);
    return (
        <details className='where-to-get-it' onToggle={event => setOpen(event.currentTarget.open)}>
            <summary className='where-to-get-it__summary'>
                {whereToGet.summary}
            </summary>
            {open && <SourceList key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} />}
        </details>
    );
};
