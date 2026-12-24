import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { AboutNumbers } from '../../Design/AboutNumbers';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { ItemLabel, itemName, useItemNames, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GearTargetHorizon } from '../../Progression/Gear/Targets/GearTargetHorizon';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { maxCouncilDrops, type CouncilDrops } from './Board/councilDrops';
import { orderWanted } from './councilWanted';
import { councilText } from './councilText';
import { WantedInCouncil, type CouncilWant, type CouncilWantedItem, type CouncilWantedItems } from './Wanted/Wanted';
import '../../Agenda/agenda.css';
import '../groups.css';

const shownAtFirst = 25;

const WantLine = ({ want }: { want: CouncilWant }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const horizons = { [GearTargetHorizon.final]: text.final, [GearTargetHorizon.untilNextTier]: text.next, [GearTargetHorizon.stopgap]: text.stopgap };
    const parts = [
        want.label,
        want.rank == null ? text.wanted.rankUnknown : format.fill(text.wanted.rank, { rank: want.rank }),
        want.horizon == null ? text.wanted.horizonUnknown : horizons[want.horizon],
        want.delta == null ? text.wanted.upgradeUnknown
            : format.fill(text.wanted.upgrade, { delta: format.number(want.delta), scale: want.scaleName ?? text.wanted.scaleUnnamed }),
        ...(want.otherSlotToo ? [text.wanted.otherSlot] : []),
        ...(want.wearsOne ? [text.wanted.wearsOne] : []),
        ...(want.wonDaysAgo == null ? [] : [format.fill(text.wanted.won, { days: want.wonDaysAgo })]),
    ];
    return <li>{parts.join(' · ')}</li>;
};

const WantedList = ({ items, count, names, choose }: {
    items: CouncilWantedItem[]; count: number; names: ItemNames; choose: (itemId: number) => void;
}) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const [all, setAll] = useState(false);
    const fallback = (itemId: number) => format.fill(text.wanted.item, { item: itemId });
    const ordered = orderWanted(items, itemId => itemName(itemId, names, fallback(itemId)), format.locale);
    return <>
        <ul className='groups-list agenda-wrap'>{(all ? ordered : ordered.slice(0, shownAtFirst)).map(({ itemId, members }) => {
            const id = names.has(itemId) ? ` · #${itemId}` : '';
            return <li key={itemId}>
                <Button variant='outline' aria-label={format.fill(text.wanted.open, { item: `${itemName(itemId, names, fallback(itemId))}${id}` })}
                    onClick={() => choose(itemId)}>
                    <span><ItemLabel itemId={itemId} names={names} fallback={fallback(itemId)} />{id}</span>
                </Button>
                <ul>{members.map(want => <WantLine key={want.memberId.toString()} want={want} />)}</ul>
            </li>;
        })}</ul>
        {items.length > shownAtFirst && <div><Button variant='ghost' aria-expanded={all} onClick={() => setAll(!all)}>
            {all ? text.wanted.showFewer : format.fill(text.wanted.showAll, { count: items.length })}
        </Button></div>}
        {count > items.length && <p>{format.fill(text.wanted.limited, { shown: items.length, count })}</p>}
    </>;
};

const WantedItems = ({ wanted, names, choose }: { wanted: CouncilWantedItems; names: ItemNames; choose: (itemId: number) => void }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    if (wanted.profileCount === 0) return <p>{text.wanted.noProfiles}</p>;
    return <>
        <p>
            {format.fill(text.wanted.basis, { count: wanted.profileCount })}
            {wanted.withoutList > 0 && ` ${format.fill(text.wanted.withoutList, { count: wanted.withoutList })}`}
        </p>
        {wanted.sharedCount === 0 && wanted.singleCount === 0 ? <p>{text.wanted.noItems}</p> : <>
            {wanted.sharedCount === 0 ? <p>{text.wanted.noShared}</p> : <>
                <h3 className='agenda-heading agenda-heading--sub'>{format.fill(text.wanted.shared, { count: wanted.sharedCount })}</h3>
                <WantedList items={wanted.shared} count={wanted.sharedCount} names={names} choose={choose} />
            </>}
            {wanted.singleCount > 0 && <details className='agenda-details'>
                <summary>{format.fill(text.wanted.single, { count: wanted.singleCount })}</summary>
                <div className='agenda-stack'><WantedList items={wanted.single} count={wanted.singleCount} names={names} choose={choose} /></div>
            </details>}
        </>}
    </>;
};

const WantedBody = ({ workspaceId, changeToken, choose }: { workspaceId: Guid; changeToken?: string; choose: (itemId: number) => void }) => {
    const [result, refetch] = WantedInCouncil.use({ workspaceId });
    const { answer, rereadFailed } = usePrivatePageAnswer(result, String(workspaceId));
    const refresh = async () => { await refetch({ workspaceId }); };
    useRefreshOn(changeToken, () => { void refresh(); }, true);
    const names = useItemNames(workspaceId);
    const wanted = answer.isReady && answer.hasData ? answer.data : undefined;
    return <div className='agenda-stack'>
        <PrivatePageQueryState {...answer} rereadFailed={rereadFailed} retry={refresh} hasData={answer.hasData} isEmpty={!wanted}>
            {wanted && <WantedItems wanted={wanted} names={names} choose={choose} />}
        </PrivatePageQueryState>
    </div>;
};

/** What the imported profiles list, per item. The profiles are read only once the reader opens it. */
export const CouncilWantedPanel = ({ workspaceId, changeToken, queue, choose }: {
    workspaceId: Guid; changeToken?: string; queue: CouncilDrops; choose: (itemId: number) => boolean;
}) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const [open, setOpen] = useState(false);
    // The list that had no room: any change to the list withdraws the message.
    const [fullQueue, setFullQueue] = useState<CouncilDrops>();
    return <Surface className='agenda-panel agenda-panel--loose council-wanted'>
        <h2 className='agenda-heading'>{text.wanted.heading}</h2>
        <details className='agenda-details' open={open} onToggle={event => { if (event.target === event.currentTarget) setOpen(event.currentTarget.open); }}>
            <summary>{text.wanted.show}</summary>
            {open && <WantedBody workspaceId={workspaceId} changeToken={changeToken} choose={itemId => setFullQueue(choose(itemId) ? undefined : queue)} />}
        </details>
        {fullQueue === queue && <p role='alert'>{format.fill(text.tooManyDrops, { max: maxCouncilDrops, count: 1 })}</p>}
        <AboutNumbers>{text.wanted.about}</AboutNumbers>
    </Surface>;
};
