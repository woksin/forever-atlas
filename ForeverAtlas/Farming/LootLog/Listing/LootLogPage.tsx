// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type FormEvent } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, NumberInput, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { useAccessibility } from '../../../Design/AccessibilityContext';
import { formatDateTime } from '../../../Design/DisplayPreferences';
import { QueryState } from '../../../Design/QueryState';
import { ItemLabel, useItemNames, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ItemsObservedInZone, LootLogEntries, type LootWindow } from './Listing';
import { lootMapLabel, lootSourceLabel, WhereToGetIt } from './WhereToGetIt';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import './LootLogPage.css';

type Filters = { itemId?: number; mapId?: number; sourceType?: string; sourceId?: number };
const pageSize = 30;

const ZoneItems = ({ workspaceId, mapId, names }: { workspaceId: Guid; mapId: number; names: ItemNames }) => {
    const [result] = ItemsObservedInZone.use({ workspaceId, mapId });
    const { lootLog, whereToGet } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    return (
        <details>
            <summary className='loot-log-page__summary'>{fillTemplate(lootLog.zoneSummary, { zone: lootMapLabel(whereToGet, mapId) })}</summary>
            <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={lootLog.zoneEmpty}>
                <ul className='loot-log-page__list'>
                    {result.data.map(item => <li key={item.itemId}>
                        <ItemLabel itemId={item.itemId} names={names} /> · {fillTemplate(lootLog.zoneItem, { units: item.quantity.toLocaleString(locale), windows: item.timesLooted.toLocaleString(locale) })}
                    </li>)}
                </ul>
            </QueryState>
        </details>
    );
};

const Window = ({ row, names }: { row: LootWindow; names: ItemNames }) => {
    const { preferences } = useAccessibility();
    const { lootLog, whereToGet } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const { observation, provenance } = row;
    return (
        <Surface as='article' className='loot-log-page__window'>
            <p className='loot-log-page__window-title'>{formatDateTime(observation.observedAt, preferences.timeFormat, locale)} · {lootMapLabel(whereToGet, observation.mapId)}</p>
            <span className='loot-log-page__caption'>
                {fillTemplate(lootLog.provenance, { version: provenance.addonVersion.toString(), build: provenance.gameBuild.toString() })}
                {!observation.isRateSample && lootLog.incomplete}
            </span>
            {observation.sources.map(source => (
                <div key={`${source.sourceType}:${source.sourceId}`} className='loot-log-page__source'>
                    <p>{lootSourceLabel(whereToGet, source.sourceType, source.sourceId, source.sourceName)}</p>
                    {source.items.length > 0 ? (
                        <ul className='loot-log-page__list loot-log-page__list--tight'>
                            {source.items.map((item, index) => <li key={`${item.itemId}:${index}`}>
                                <ItemLabel itemId={item.itemId} names={names} /> × {item.quantity.toLocaleString(locale)}
                            </li>)}
                        </ul>
                    ) : <span className='loot-log-page__caption'>{lootLog.noItems}</span>}
                </div>
            ))}
        </Surface>
    );
};

const LogEntries = ({ workspaceId, filters, names }: { workspaceId: Guid; filters: Filters; names: ItemNames }) => {
    const [offset, setOffset] = useState(0);
    const { lootLog } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const [result] = LootLogEntries.use({ workspaceId, offset, ...filters });
    const page = result.data[0];
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!page?.matchingWindows} emptyMessage={lootLog.empty}>
            {page && <>
                {page.windows.map(window => <Window key={window.id.toString()} row={window} names={names} />)}
                <div className='loot-log-page__pager'>
                    <Button disabled={result.isPerforming || offset === 0} onClick={() => setOffset(Math.max(0, offset - pageSize))}>{lootLog.previous}</Button>
                    <Button disabled={result.isPerforming || offset + pageSize >= page.matchingWindows} onClick={() => setOffset(offset + pageSize)}>{lootLog.next}</Button>
                    <p role='status' className='loot-log-page__note'>{fillTemplate(lootLog.matching, { count: page.matchingWindows.toLocaleString(locale) })}</p>
                </div>
            </>}
        </QueryState>
    );
};

const idOrUndefined = (value: number | null) => value || undefined;

/** A filter id is blank or a whole number from 1 to 2147483647: the range the native number field refused to submit outside of. */
const isIdFilter = (value: number | null) => value === null || (Number.isInteger(value) && value >= 1 && value <= 2147483647);

const IdField = ({ label, value, onChange }: { label: string; value: number | null; onChange: (value: number | null) => void }) => {
    const id = useId();
    return <div className='loot-log-page__field'>
        <label htmlFor={id}>{label}</label>
        <NumberInput id={id} value={value} onChange={onChange} maximumFractionDigits={20} useGrouping={false} invalid={!isIdFilter(value)} />
    </div>;
};

const WorkspaceLog = ({ workspaceId }: { workspaceId: Guid }) => {
    const names = useItemNames(workspaceId);
    const { lootLog } = useTranslation(farmingText);
    const [filters, setFilters] = useState<Filters>({});
    const [sourceType, setSourceType] = useState('');
    const [itemId, setItemId] = useState<number | null>(null);
    const [mapId, setMapId] = useState<number | null>(null);
    const [sourceId, setSourceId] = useState<number | null>(null);
    const apply = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (![itemId, mapId, sourceId].every(isIdFilter)) return;
        setFilters({ itemId: idOrUndefined(itemId), mapId: idOrUndefined(mapId), sourceId: idOrUndefined(sourceId),
            sourceType: sourceType || undefined });
    };
    return (
        <>
            <form onSubmit={apply} className='loot-log-page__filters'>
                <IdField label={lootLog.itemId} value={itemId} onChange={setItemId} />
                <IdField label={lootLog.mapId} value={mapId} onChange={setMapId} />
                <LabeledDropdown label={lootLog.sourceType} value={sourceType} onChange={setSourceType} width='140px'
                    options={[{ value: '', label: lootLog.anySource }, { value: 'Creature', label: lootLog.creature },
                        { value: 'GameObject', label: lootLog.gameObject }, { value: 'Item', label: lootLog.item }]} />
                <IdField label={lootLog.sourceId} value={sourceId} onChange={setSourceId} />
                <Button type='submit' variant='outline'>{lootLog.filter}</Button>
            </form>
            {filters.itemId && <div>
                <ItemLabel itemId={filters.itemId} names={names} />
                <WhereToGetIt workspaceId={workspaceId} itemId={filters.itemId} />
            </div>}
            {filters.mapId && <ZoneItems key={filters.mapId} workspaceId={workspaceId} mapId={filters.mapId} names={names} />}
            <LogEntries key={JSON.stringify(filters)} workspaceId={workspaceId} filters={filters} names={names} />
        </>
    );
};

export const LootLogPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { common, lootLog } = useTranslation(farmingText);
    return (
        <section className='loot-log-page'>
            <div><AtlasLinkButton variant='ghost' to={selected ? `/farming?workspace=${selected.id}` : '/farming'}>{lootLog.back}</AtlasLinkButton></div>
            <h1 className='loot-log-page__title'>{lootLog.title}</h1>
            <p className='loot-log-page__note'>{lootLog.intro}</p>
            {isFailed ? <Message severity='error' text={lootLog.workspacesFailed} /> : selected
                ? <WorkspaceLog key={selected.id.toString()} workspaceId={selected.id} />
                : <p className='loot-log-page__note'>{isLoading ? common.loading : lootLog.chooseWorkspace}</p>}
        </section>
    );
};
