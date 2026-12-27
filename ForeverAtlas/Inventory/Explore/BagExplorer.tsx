// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, TextInput } from '@cratis/components/Common';
import { FilterPanel, useFilterState, type FilterDefinition, type FilterOption } from '@cratis/components/Filter';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useId, useRef, useState } from 'react';
import { MdInventory2 } from 'react-icons/md';
import { QueryState } from '../../Design/QueryState';
import { formatCopper, formatRelative } from '../../Design/format';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useInventoryLabels } from '../useInventoryLabels';
import { HoldingsForExplorer, type ExplorerHolding, type ExplorerHoldings } from './Explore';
import { ExplorerQuality } from './ExplorerQuality';
import { bagExplorerText } from './bagExplorerText';
import './bagExplorer.css';

const batchSize = 100;

type ExplorerText = ReturnType<typeof bagExplorerText.forLocale>;
type Choice = Pick<FilterOption, 'key' | 'label'>;

const choice = (value: string | number, label?: string): Choice => ({ key: String(value), label: label ?? String(value) });

const qualityLabel = (quality: ExplorerQuality, text: ExplorerText) => {
    const name = ExplorerQuality[quality];
    return name && name in text.qualities ? text.qualities[name as keyof ExplorerText['qualities']] : text.unknown;
};

const useFacets = () => {
    const text = useTranslation(bagExplorerText);
    const { locationLabel, format } = useInventoryLabels();
    const unknown = choice('unknown', text.unknown);
    const options: Record<keyof ExplorerText['facets'], (card: ExplorerHolding) => Choice[]> = {
        character: card => [choice(card.characterId.toString(), card.characterName)],
        location: card => [choice(card.location, locationLabel(card.location))],
        quality: card => [choice(card.quality, qualityLabel(card.quality, text))],
        itemClass: card => card.classId == null ? [unknown] : [choice(card.classId, format.fill(text.classId, { id: card.classId }))],
        subclass: card => card.classId == null || card.subclassId == null ? [unknown] : [
            choice(`${card.classId}:${card.subclassId}`, format.fill(text.subclassId, { classId: card.classId, id: card.subclassId })),
        ],
        level: card => card.requiredLevel == null ? [unknown] : [choice(card.requiredLevel, format.number(card.requiredLevel))],
        slot: card => card.equipSlot ? [choice(card.equipSlot)] : [unknown],
        binding: card => bindingChoices(card, text, unknown),
        recipes: card => [card.usedInObservedRecipes ? choice('yes', text.recipeMatch) : choice('noMatch', text.noRecipeMatch)],
        knowledge: card => [choice(card.knowledge, knowledgeLabel(card.knowledge, text))],
    };
    return Object.entries(options).map(([key, values]) => ({ key, label: text.facets[key as keyof ExplorerText['facets']], values }));
};

const bindingChoices = (card: ExplorerHolding, text: ExplorerText, unknown: Choice) => [
    ...(card.boundQuantity > 0 ? [choice('bound', text.bound)] : []),
    ...(card.unboundQuantity > 0 ? [choice('unbound', text.unbound)] : []),
    ...(card.quantity > card.boundQuantity + card.unboundQuantity ? [unknown] : []),
];

const knowledgeLabel = (knowledge: string, text: ExplorerText) => {
    if (knowledge === 'known') return text.fresh;
    if (knowledge === 'stale') return text.stale;
    return text.unknown;
};

type Facet = ReturnType<typeof useFacets>[number];

const filterDefinition = (facet: Facet, cards: ExplorerHolding[], locale: string | undefined): FilterDefinition => {
    const options = new Map<string, FilterOption>();
    for (const card of cards) {
        for (const value of facet.values(card)) {
            const existing = options.get(value.key);
            if (existing) existing.count = (existing.count ?? 0) + 1;
            else options.set(value.key, { ...value, value: value.key, count: 1 });
        }
    }
    return { key: facet.key, label: facet.label, multi: true, options: [...options.values()]
        .sort((a, b) => a.label.localeCompare(b.label, locale, { numeric: true })) };
};

const BagCard = ({ card, now }: { card: ExplorerHolding; now: Date }) => {
    const [open, setOpen] = useState(false);
    const detailId = useId();
    const text = useTranslation(bagExplorerText);
    const { format, locationLabel } = useInventoryLabels();
    const name = card.name ?? format.fill(text.item, { id: card.itemId });
    return <li>
        <button type='button' className='bag-explorer__card' aria-expanded={open} aria-controls={detailId} onClick={() => setOpen(!open)}>
            <MdInventory2 size={24} aria-hidden />
            <span className='bag-explorer__card-body'>
                <strong>{name}</strong>
                <span>{card.characterName} · {locationLabel(card.location)}</span>
                <span>{format.fill(text.quantity, { quantity: card.quantity })}</span>
                <span>{format.fill(text.observed, { age: formatRelative(card.observedAt ?? undefined, now, format.locale) })}</span>
            </span>
        </button>
        <div id={detailId} hidden={!open}>
            {open && <dl className='bag-explorer__detail'>
                <dt>{text.facets.quality}</dt><dd>{qualityLabel(card.quality, text)}</dd>
                <dt>{text.vendorPrice}</dt><dd>{card.vendorSellCopper == null ? text.unknown : formatCopper(card.vendorSellCopper, format.locale)}</dd>
            </dl>}
        </div>
    </li>;
};

const ExplorerResults = ({ data }: { data: ExplorerHoldings }) => {
    const text = useTranslation(bagExplorerText);
    const { format } = useInventoryLabels();
    const facets = useFacets();
    const [open, setOpen] = useState(false);
    const [limit, setLimit] = useState(batchSize);
    const [search, setSearch] = useState('');
    const searchId = useId();
    const anchor = useRef<HTMLButtonElement>(null);
    const filters = facets.map(facet => filterDefinition(facet, data.cards, format.locale));
    const state = useFilterState(filters);
    const activeFacets = facets.filter(facet => state.filterValues[facet.key]?.size);
    const wanted = search.trim().toLocaleLowerCase(format.locale);
    const isWanted = (card: ExplorerHolding) => !wanted || String(card.itemId) === wanted || !!card.name?.toLocaleLowerCase(format.locale).includes(wanted);
    const matching = data.cards.map((card, index) => ({ card, index })).filter(({ card }) => isWanted(card) &&
        activeFacets.every(facet => facet.values(card).some(option => state.filterValues[facet.key].has(option.key))));
    const now = new Date();
    const close = () => setOpen(false);

    return <>
        {data.isCapped && <p role='status'>{text.capped}</p>}
        {data.mailGapNote && <p role='status'>{format.fill(text.mailGap, { characters: data.mailUnobservedFor.join(', ') })}</p>}
        {data.cards.length === 0 ? <p role='status'>{text.noHoldings}</p> : <>
            <div className='inventory-form-actions bag-explorer__tools'>
                <div className='bag-explorer__search'>
                    <label htmlFor={searchId}>{text.search}</label>
                    <TextInput id={searchId} value={search} onChange={value => {
                        setSearch(value);
                        setLimit(batchSize);
                    }} />
                </div>
                <Button ref={anchor} variant='outline' aria-haspopup='dialog' aria-expanded={open} onClick={() => setOpen(!open)}>{text.filters}</Button>
                {activeFacets.length > 0 && <Button variant='ghost' onClick={() => {
                    activeFacets.forEach(facet => state.handleClearFilter(facet.key));
                    setLimit(batchSize);
                }}>{text.reset}</Button>}
            </div>
            <FilterPanel isOpen={open} anchorRef={anchor} onClose={close} filters={filters} aria-label={text.filters}
                clearFilterAriaLabel={text.clearFilter} filterValues={state.filterValues} rangeValues={state.rangeValues}
                expandedFilterKey={state.expandedFilterKey} onExpandedFilterChange={state.setExpandedFilterKey}
                onRangeChange={state.handleRangeChange} onFilterToggle={(key, option, multi) => {
                    state.handleToggleFilter(key, option, multi);
                    setLimit(batchSize);
                }} onFilterClear={key => {
                    state.handleClearFilter(key);
                    setLimit(batchSize);
                }} />
            <p role='status'>{matching.length === 0 ? text.noMatches : format.fill(text.count, { shown: Math.min(limit, matching.length), total: matching.length })}</p>
            {matching.length > 0 && <ul className='bag-explorer__grid' role='list'>
                {matching.slice(0, limit).map(({ card, index }) => <BagCard key={`${card.characterId}:${card.location}:${card.itemId}:${card.auctionId ?? index}`} card={card} now={now} />)}
            </ul>}
            {matching.length > limit && <div><Button variant='outline' onClick={() => setLimit(limit + batchSize)}>{text.more}</Button></div>}
        </>}
    </>;
};

export const BagExplorer = ({ workspaceId, revision }: { workspaceId: Guid; revision: string }) => {
    const text = useTranslation(bagExplorerText);
    const [result, refresh] = HoldingsForExplorer.use({ workspaceId });
    useRefreshOn(revision, () => { refresh({ workspaceId }); });
    return <section className='inventory-stack'>
        <h2 className='inventory-heading'>{text.heading}</h2>
        <p className='inventory-secondary'>{text.tableAlternative}</p>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData}
            isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {result.hasData && result.data?.cards && <ExplorerResults data={result.data} />}
        </QueryState>
    </section>;
};
