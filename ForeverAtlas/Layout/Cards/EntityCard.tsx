// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MouseEvent, ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Dialog } from '@cratis/components/Dialogs';
import { Tag } from '@cratis/components/Display';
import { MdInfoOutline } from 'react-icons/md';
import { useLocation } from 'react-router-dom';
import { AttachedPlaceNotes } from '../../Farming/Places/Listing/AttachedPlaceNotes';
import { attachmentKinds } from '../../Farming/Places/attachmentLinks';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { formatCopper, formatRelative } from '../../Design/format';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { useInventoryLabels } from '../../Inventory/useInventoryLabels';
import { ItemCostBasisPanel } from '../../Inventory/Valuation/CostBasis/ItemCostBasisPanel';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ItemMerchantEvidence } from '../../Inventory/ItemCatalog/MerchantSightings/ItemMerchantEvidence';
import { ItemTimelineTrigger } from '../../Inventory/ItemTimeline/Reviewing/ItemTimelineTrigger';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatPrice } from '../../Market/marketFormat';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { WhereIsItem, type ItemAnswer } from '../../Workspaces/Search/Answer/Answer';
import { EntityCardOf, type EntityCard as EntityCardData } from '../../Workspaces/Search/Card/Card';
import { TimerStatus } from '../../Agenda/Timers/TimerStatus';
import { entityCardText } from './entityCardText';
import { entityDestinations, type EntityRef } from './entityDestinations';
import './EntityCard.css';

type Text = ReturnType<typeof useCardText>['text'];

const useCardText = () => {
    const text = useTranslation(entityCardText);
    const format = useMessageFormat();
    const age = (value?: Date | string | null) => value && new Date(value).getTime() <= Date.now()
        ? formatRelative(value, new Date(), format.locale) : text.item.ageUnknown;
    return { text, format, age };
};

const Answer = ({ heading, children }: { heading: string; children: ReactNode }) => (
    <div>
        <h4 className='entity-card__heading'>{heading}</h4>
        {children}
    </div>
);

const Lines = ({ lines }: { lines: string[] }) => <>{lines.map(line => <p key={line} className='entity-card__line'>{line}</p>)}</>;

const FourAnswers = ({ where, needs, worth, due }: { where: string[]; needs: string[]; worth: string[]; due: string[] }) => {
    const { text } = useCardText();
    return (
        <div className='entity-card__stack'>
            <Answer heading={text.headings.where}><Lines lines={where} /></Answer>
            <Answer heading={text.headings.neededBy}><Lines lines={needs} /></Answer>
            <Answer heading={text.headings.worth}><Lines lines={worth} /></Answer>
            <Answer heading={text.headings.due}><Lines lines={due} /></Answer>
        </div>
    );
};

const itemLines = (answer: ItemAnswer, t: Text, fill: ReturnType<typeof useMessageFormat>['fill'], age: (v?: Date | string | null) => string, locale: string | undefined, locationLabel: (location: string) => string) => {
    const where = answer.characters.flatMap(character => {
        const rows = character.locations;
        if (rows.length === 0) return [];
        const quantity = rows.reduce((sum, row) => sum + row.quantity, 0);
        const newest = rows.map(row => row.observedAt).filter(Boolean).sort().pop();
        const locations = rows.map(row => locationLabel(row.location));
        const flags = [rows.some(row => row.completeness === SectionCompleteness.partial) && t.item.holdingPartial,
            rows.some(row => row.isStale) && t.item.holdingStale].filter(Boolean) as string[];
        return [fill(t.item.holding, { character: character.name, quantity, locations: [...locations, ...flags].join(', '), age: age(newest) })];
    });
    const needs = [
        ...(answer.reserve ? [fill(answer.reserve.earmark ? t.item.reserveEarmark : t.item.reserve, { quantity: answer.reserve.quantity, earmark: answer.reserve.earmark })] : []),
        ...(answer.hasSellKeepRule ? [t.item.kept] : []),
        ...answer.characters.filter(character => character.gearSets.length > 0).map(character =>
            fill(t.item.gearSets, { character: character.name, sets: character.gearSets.map(set => set.name).join(', ') })),
        ...(answer.watchedMarkets.length > 0 ? [fill(t.item.watched, { markets: answer.watchedMarkets.join(', ') })] : []),
    ];
    const ask = answer.ask;
    const worth = ask
        ? [fill(ask.isFixture ? t.item.demoAsk : t.item.ask, { price: formatPrice(ask.unitCopper, locale), market: answer.marketKey, source: ask.source || t.item.sourceUnknown, age: age(ask.observedAt) }), t.item.askRangeNote]
        : [answer.marketKey ? fill(t.item.noAsk, { market: answer.marketKey }) : t.item.noMarket];
    const due = answer.transit.map(row => fill(t.item.transit, { quantity: row.quantity, sender: row.sender, recipient: row.recipient, age: age(row.sentAt) }));
    return {
        where: where.length > 0 ? where : [t.item.noHoldings],
        needs: needs.length > 0 ? needs : [t.item.nothingNeeds],
        worth,
        due: due.length > 0 ? due : [t.item.dueNone],
    };
};

const ItemBody = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const { text, format, age } = useCardText();
    const { locationLabel } = useInventoryLabels();
    const { selected: market, isLoading } = useSelectedMarket();
    const expected = { workspaceId, itemId, marketKey: market?.key ?? '' };
    const [result] = WhereIsItem.when(!isLoading).use(expected);
    const answer = result.isReady && result.hasData ? result.data : undefined;
    const matches = answer?.workspaceId?.toString() === workspaceId.toString() && answer.itemId === itemId && answer.marketKey === expected.marketKey;
    if (isLoading || result.isPerforming) return <p className='entity-card__line' role='status'>{text.loading}</p>;
    if (!result.isAuthorized) return <p className='entity-card__line' role='status'>{text.unauthorized}</p>;
    if (!result.isSuccess) return <p className='entity-card__line' role='status'>{text.failed}</p>;
    if (!matches) return <p className='entity-card__line' role='status'>{format.fill(text.notFound, { kind: text.kinds.item })}</p>;
    return <div className='entity-card__stack'>
        <FourAnswers {...itemLines(answer, text, format.fill, age, format.locale, locationLabel)} />
        <ItemCostBasisPanel workspaceId={workspaceId} itemId={itemId} marketKey={expected.marketKey} />
    </div>;
};

const dueLine = (row: EntityCardData['due'][number], t: Text, fill: ReturnType<typeof useMessageFormat>['fill'], instant: (v: Date | string) => string) => {
    if (!row.at) return fill(t.due.timeUnknown, { name: row.name });
    const when = instant(row.at);
    if (row.status === undefined || row.status === null) return fill(t.due.goalRow, { name: row.name, when });
    const status = t.due.status[TimerStatus[row.status] as keyof typeof t.due.status] ?? t.due.status.unknown;
    return fill(t.due.row, { name: row.name, when, status });
};

const cardLines = (card: EntityCardData, t: Text, format: ReturnType<typeof useMessageFormat>, age: (v?: Date | string | null) => string) => {
    const names = (rows: { name: string }[]) => rows.map(row => row.name).join(', ');
    const due = card.due.length > 0 ? card.due.map(row => dueLine(row, t, format.fill, format.instant)) : [t.due.none];
    if (card.kind === 'character') {
        return {
            where: [t.character.whereSelf],
            needs: [card.neededBy.length > 0 ? format.fill(t.character.neededBy, { goals: names(card.neededBy) }) : t.character.neededNone],
            worth: [card.worthCopper === undefined || card.worthCopper === null ? t.character.goldUnknown
                : format.fill(t.character.gold, { gold: formatCopper(card.worthCopper, format.locale), age: age(card.worthObservedAt) })],
            due,
        };
    }
    if (card.kind === 'goal') {
        return {
            where: [card.where.length > 0 ? format.fill(t.goal.owners, { names: names(card.where) }) : t.goal.whereNone],
            needs: [card.neededBy.length > 0 ? format.fill(t.goal.related, { names: names(card.neededBy) }) : t.goal.neededNone],
            worth: [t.goal.worthNone],
            due,
        };
    }
    return {
        where: [card.where.length > 0 ? format.fill(t.timer.where, { name: names(card.where) }) : t.timer.whereUnknown],
        needs: [card.neededBy.length > 0 ? format.fill(t.timer.shared, { names: names(card.neededBy) }) : t.timer.neededNone],
        worth: [t.timer.worthNone],
        due,
    };
};

const EntityBody = ({ workspaceId, entity }: { workspaceId: Guid; entity: EntityRef }) => {
    const { text, format, age } = useCardText();
    const [result] = EntityCardOf.use({ workspaceId, kind: entity.kind, key: entity.id });
    const card = result.isReady && result.hasData ? result.data : undefined;
    if (result.isPerforming) return <p className='entity-card__line' role='status'>{text.loading}</p>;
    if (!result.isAuthorized) return <p className='entity-card__line' role='status'>{text.unauthorized}</p>;
    if (!result.isSuccess) return <p className='entity-card__line' role='status'>{text.failed}</p>;
    if (!card || card.key !== entity.id || card.kind !== entity.kind) {
        return <p className='entity-card__line' role='status'>{format.fill(text.notFound, { kind: text.kinds[entity.kind] })}</p>;
    }
    return (
        <div className='entity-card__stack'>
            {card.isDemo && <Tag className='entity-card__sample' severity='secondary' value={text.sampleData} />}
            <FourAnswers {...cardLines(card, text, format, age)} />
        </div>
    );
};

interface EntityCardTriggerProps {
    entity: EntityRef;
    /** The name as the screen shows it; the card falls back to the id for an item the catalog never observed. */
    name: string;
}

/**
 * A small button placed right after an item, character, goal or timer name. It opens one card with the same four answers for every
 * entity type and an "Open in" row that keeps the shared filters and names the current page as the way back (B-392, ADR 0194).
 */
export const EntityCardTrigger = ({ entity, name }: EntityCardTriggerProps) => {
    const { text } = useCardText();
    const [opened, setOpened] = useState(false);
    const open = (event: MouseEvent<HTMLElement>) => { event.stopPropagation(); setOpened(true); };
    return (
        <>
            <Button variant='ghost' size='small' className='entity-card__trigger' aria-label={text.trigger.replace('{name}', name)} aria-haspopup='dialog' aria-expanded={opened}
                onClick={open} icon={<MdInfoOutline size={16} aria-hidden />} />
            {opened && <EntityCardDialog entity={entity} name={name} onClose={() => setOpened(false)} />}
        </>
    );
};

const EntityCardDialog = ({ entity, name, onClose }: { entity: EntityRef; name: string; onClose: () => void }) => {
    const { text, format } = useCardText();
    const location = useLocation();
    const { selected, isLoading } = useSelectedWorkspace();
    const itemNames = useItemNames(selected?.id);
    const isItem = entity.kind === 'item';
    const itemId = isItem ? Number(entity.id) : 0;
    const itemKnown = isItem && itemNames.has(itemId);
    const title = isItem ? (itemKnown ? itemNames.get(itemId)!.name : format.fill(text.item.idLabel, { id: entity.id })) : name;
    return (
        <Dialog title={title} buttons={null} dismissable width='min(380px, 92vw)' onClose={onClose}>
            <div className='entity-card__stack entity-card__stack--popover'>
                {isItem && !itemKnown && !isLoading && <p className='entity-card__line' role='note'>{format.fill(text.item.idOnly, { id: entity.id })}</p>}
                {!selected
                    ? <p className='entity-card__line' role='status'>{isLoading ? text.loading : text.noWorkspace}</p>
                    : isItem ? <>
                        <ItemBody workspaceId={selected.id} itemId={itemId} />
                        <ItemMerchantEvidence workspaceId={selected.id} itemId={itemId} />
                        {Number.isSafeInteger(itemId) && itemId > 0 && <div><ItemTimelineTrigger workspaceId={selected.id} itemId={itemId} label={title} /></div>}
                    </> : <EntityBody workspaceId={selected.id} entity={entity} />}
                {selected && (entity.kind === 'item' || entity.kind === 'goal') && <AttachedPlaceNotes workspaceId={selected.id}
                    attachment={{ kind: attachmentKinds[entity.kind], key: entity.id }} onOpen={onClose} />}
                <div className='entity-card__footer'>
                    <span className='entity-card__open-in'>{text.openIn}</span>
                    {entityDestinations(entity, location).map(destination => (
                        <AtlasLinkButton key={destination.label} variant='ghost' size='small' to={destination.to} onClick={onClose}>{text[destination.label]}</AtlasLinkButton>
                    ))}
                    <Button variant='ghost' size='small' className='entity-card__close' onClick={onClose} label={text.close} />
                </div>
            </div>
        </Dialog>
    );
};
