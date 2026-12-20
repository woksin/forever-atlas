import { useTranslation } from '@cratis/arc.react';
import { useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { formatRange } from '../../../Design/evidence';
import { formatSignedCopper } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RaidNightWrapInWorkspace, type RaidNightWrapNight } from '../RaidNightWrap/RaidNightWrap';
import { RaidNightItemCost, RaidNightWrapPanel } from '../RaidNightWrap/RaidNightWrapPanel';
import type { RaidNightItem, RaidNightRange } from './Reading';
import { raidNightCostText } from './raidNightCostText';
import './RaidNightCost.css';

const rangeLabel = (value: RaidNightRange | null | undefined, unknown: string, locale?: string): string => value == null ? unknown :
    formatRange(formatSignedCopper(value.lowCopper, locale), formatSignedCopper(value.highCopper, locale), locale);

const CostLine = ({ label, value, source, at }: {
    label: string; value?: RaidNightRange; source: string; at?: Date;
}) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    return (
        <div>
            <p className='raid-night__text'>{label}: {rangeLabel(value, text.unknown, format.locale)}</p>
            <p className='raid-night__text raid-night__muted'>
                {at ? format.fill(text.at, { source, time: format.instant(at) }) : source}
            </p>
        </div>
    );
};

const RaidNightItems = ({ items }: { items: RaidNightItem[] }) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    if (items.length === 0) return null;
    return (
        <ul className='raid-night__list'>
            {items.map(item => (
                <li key={item.itemId}>
                    {format.fill(text.item, { id: item.itemId, quantity: item.quantity })}: {rangeLabel(item.value, text.unknown, format.locale)}
                    {item.priceSource && item.pricedAt && ` · ${format.fill(text.at, { source: item.priceSource, time: format.instant(item.pricedAt) })}`}
                </li>
            ))}
        </ul>
    );
};

const RaidNightCard = ({ wrapNight }: { wrapNight: RaidNightWrapNight }) => {
    const night = wrapNight.cost;
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    return (
        <Surface as='article' className='raid-night__card'>
            <div className='raid-night__stack'>
                    <h3 className='raid-night__title'>{night.date} · {night.characterName}</h3>
                    <p className='raid-night__text raid-night__muted'>{text.attendance}</p>
                    {night.attendance.map((entry, index) => (
                        <p key={`${entry.enteredAt}:${index}`} className='raid-night__text'>
                            {format.fill(text.entry, {
                                raid: entry.name ?? (entry.instanceId == null ? text.raid : format.fill(text.instance, { id: entry.instanceId })),
                                time: format.instant(entry.enteredAt),
                            })}
                        </p>
                    ))}
                    <CostLine label={text.consumables} value={night.consumableValue} source={text.consumableSource} />
                    {night.market && <p className='raid-night__text'>{format.fill(text.market, { market: night.market })}</p>}
                    <RaidNightItems items={night.consumables} />
                    <CostLine label={text.repair} value={night.repairSpend} source={text.repairSource} at={night.lastRepairAt} />
                    <CostLine label={text.quote} value={night.repairQuote} source={text.quoteSource} at={night.repairQuotedAt} />
                    <CostLine label={text.gdkp} value={night.gdkpPaid} source={text.gdkpSource} />
                    <CostLine label={text.loot} value={night.lootVendorValue} source={text.lootSource} />
                    <RaidNightItems items={night.loot} />
                    <RaidNightItemCost night={wrapNight} />
                    <CostLine label={text.coin} value={night.lootCoin} source={text.coinSource} at={night.lastLootCoinAt} />
                    <CostLine label={text.comparison} value={night.knownCostLessLoot} source={text.comparisonSource} />
            </div>
        </Surface>
    );
};

const RaidNightReadings = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const [result] = RaidNightWrapInWorkspace.use({ workspaceId, timeZoneId });
    const wrap = result.data[0];
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!wrap} emptyMessage={text.empty}>
            {wrap && <div className='raid-night__list-stack'>
                <p className='raid-night__text raid-night__muted'>{format.fill(text.scope, { zone: timeZoneId })}</p>
                <RaidNightWrapPanel wrap={wrap} />
                {wrap.nights.map(night => <RaidNightCard key={`${night.cost.characterId}:${night.cost.date}`} wrapNight={night} />)}
            </div>}
        </QueryState>
    );
};

export const RaidNightCostPanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const text = useTranslation(raidNightCostText);
    const [open, setOpen] = useState(false);
    return (
        <details id='raid-night-cost' className='raid-night__details' open={open} onToggle={event => setOpen(event.currentTarget.open)}>
            <summary className='raid-night__summary-row'>
                <span className='raid-night__summary'>{text.title}</span>
            </summary>
            {open && <div id='raid-night-cost-details' className='raid-night__details-body'>
                {isDemo ? <p className='raid-night__text'>{text.demo}</p> : <RaidNightReadings key={workspaceId.toString()} workspaceId={workspaceId} />}
            </div>}
        </details>
    );
};
