import { useTranslation } from '@cratis/arc.react';
import { useId } from 'react';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { formatRange } from '../../../Design/evidence';
import { formatSignedCopper } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { RaidNightRange } from '../RaidNightCost/Reading';
import { raidNightCostText } from '../RaidNightCost/raidNightCostText';
import type { RaidNightBossSnapshot, RaidNightWrap, RaidNightWrapNight } from './RaidNightWrap';
import { raidNightWrapText } from './raidNightWrapText';

const useWrapCosts = () => {
    const text = useTranslation(raidNightWrapText);
    const { unknown } = useTranslation(raidNightCostText);
    const { locale } = useMessageFormat();
    const range = (value: RaidNightRange | null | undefined) => value == null ? unknown :
        formatRange(formatSignedCopper(value.lowCopper, locale), formatSignedCopper(value.highCopper, locale), locale);
    return {
        range,
        perItem: (night: RaidNightWrapNight) => night.itemsReceived === 0 ? text.notApplicable : range(night.costPerItem),
    };
};

export const RaidNightItemCost = ({ night }: { night: RaidNightWrapNight }) => {
    const text = useTranslation(raidNightWrapText);
    const format = useMessageFormat();
    const { perItem } = useWrapCosts();
    return <>
        <p className='raid-night__text'>{format.fill(text.itemsReceived, { count: night.itemsReceived })}</p>
        <p className='raid-night__text'>{text.costPerItem}: {perItem(night)}</p>
    </>;
};

const BossCounters = ({ snapshot }: { snapshot: RaidNightBossSnapshot }) => {
    const text = useTranslation(raidNightWrapText);
    const { unknown } = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    const sourceId = useId();
    const hasInstance = snapshot.counters.some(row => row.instance != null);
    const metric = (value?: number | null) => value == null ? unknown : format.number(value);
    return <div className='raid-night__stack'>
        <h4 id={sourceId} className='raid-night__text'>{format.fill(text.bossSource, {
            character: snapshot.characterName, addon: snapshot.addon, date: format.instant(snapshot.fileModifiedAt),
        })}</h4>
        <NativeCardTable aria-labelledby={sourceId} observeRows>
            <thead><tr>
                {hasInstance && <th scope='col'>{text.instance}</th>}
                <th scope='col'>{text.boss}</th>
                <th scope='col'>{text.difficulty}</th>
                <th scope='col'>{text.kills}</th>
                <th scope='col'>{text.wipes}</th>
            </tr></thead>
            <tbody>{snapshot.counters.map(row => <tr key={`${row.instance ?? ''}:${row.boss}:${row.difficulty}`}>
                {hasInstance && <td>{row.instance ?? unknown}</td>}
                <th scope='row'>{row.boss}</th>
                <td>{row.difficulty}</td>
                <td>{metric(row.kills)}</td>
                <td>{metric(row.wipes)}</td>
            </tr>)}</tbody>
        </NativeCardTable>
    </div>;
};

export const RaidNightWrapPanel = ({ wrap }: { wrap: RaidNightWrap }) => {
    const text = useTranslation(raidNightWrapText);
    const format = useMessageFormat();
    const { range, perItem } = useWrapCosts();
    const trendId = useId();
    const bossesId = useId();
    return <>
        <section aria-labelledby={trendId} className='raid-night__stack'>
            <h3 id={trendId} className='raid-night__title'>{text.trend}</h3>
            <p className='raid-night__text raid-night__muted'>{text.method}</p>
            <NativeCardTable aria-labelledby={trendId} observeRows>
                <thead><tr>
                    <th scope='col'>{text.date}</th>
                    <th scope='col'>{text.character}</th>
                    <th scope='col'>{text.knownCost}</th>
                    <th scope='col'>{text.itemCount}</th>
                    <th scope='col'>{text.costPerItem}</th>
                </tr></thead>
                <tbody>{wrap.nights.map(night => <tr key={`${night.cost.characterId}:${night.cost.date}`}>
                    <th scope='row'>{night.cost.date}</th>
                    <td>{night.cost.characterName}</td>
                    <td>{range(night.knownCost)}</td>
                    <td>{format.number(night.itemsReceived)}</td>
                    <td>{perItem(night)}</td>
                </tr>)}</tbody>
            </NativeCardTable>
        </section>
        {wrap.bossSnapshots.length > 0 && <section aria-labelledby={bossesId} className='raid-night__stack'>
            <h3 id={bossesId} className='raid-night__title'>{text.bosses}</h3>
            {wrap.bossSnapshots.map(snapshot => <BossCounters key={`${snapshot.characterId}:${snapshot.addon}`} snapshot={snapshot} />)}
        </section>}
    </>;
};
