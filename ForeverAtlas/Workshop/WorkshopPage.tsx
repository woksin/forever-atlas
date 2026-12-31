// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../Economy/Pricing/PriceHistoryLabel';
import { useItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../Design/useRevealLinkedRow';
import { useId, useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { workshopText } from './workshopText';
import { CompareWithListingValuesForWorkspace, CooldownChoice, DisposalComparison, RecipeComparison } from './Comparison/Compare/Compare';
import { MarketSelector } from '../Market/MarketSelector';
import { type SelectedMarket, useSelectedMarket } from '../Market/useSelectedMarket';
import { byListingValue, ListingValueEvidence, ListingValueHeadingCell } from '../Market/Selling/ListingValues/ListingValueEvidence';
import { listingValueText } from '../Market/Selling/ListingValues/listingValueText';
import { DisenchantYieldPanel } from './Enchanting/Yields/DisenchantYieldPanel';
import { RecipeVendorSightingsPanel } from './Crafting/VendorSightings/RecipeVendorSightingsPanel';
import { ProfessionSkillLinesPanel } from '../Professions/Matrix/SkillLines/ProfessionSkillLinesPanel';
import { WhoCanCraftPanel } from './Crafting/Crafters/WhoCanCraftPanel';
import { craftersText } from './Crafting/Crafters/craftersText';
import { ProductionPlanner } from './Production/Plan/ProductionPlanner';
import { SavedPlansPanel } from './Production/Listing/SavedPlansPanel';
import { NoHoldingsYet } from './Demo/Load/NoHoldingsYet';
import { IdleCooldownPanel } from '../Professions/Cooldowns/Idle/IdleCooldownPanel';
import { useRecipeRevision } from '../Professions/Recipes/Observing/useRecipeRevision';
import { useAccountRevision } from '../Inventory/Holdings/useAccountRevision';
import { VendorFloorsInWorkspace } from '../Inventory/ItemCatalog/VendorFloor/VendorFloor';
import { VendorFloorEvidence } from '../Economy/Pricing/VendorFloorEvidence';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { DemoChip, EstimateChip, FixtureNotice, KnowledgeChip, Money, NoteList, Panel, basisLabel, observedLabel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useRefreshOn } from '../Design/useRefreshOn';
import { NativeCardTable } from '../Design/NativeCardTable';
import { formatRange } from '../Design/evidence';
import { useProductionPlanNote } from './Production/useProductionPlanNote';
import { useAdviceNoteAsWritten } from '../Today/Advice/useAdviceNote';
import './workshop.css';

const marketKey = 'default';
const useSaleBasisLabel = () => {
    const { disposal } = useTranslation(workshopText);
    const locale = useMessageFormat().locale;
    return (basis: string) => basis === 'vendor' ? disposal.vendorFloor : basisLabel(basis, locale);
};

const VerdictChip = ({ verdict }: { verdict: string }) => {
    const { verdict: text } = useTranslation(workshopText);
    switch (verdict) {
        case 'craft': return <Tag severity='success' value={text.craft} />;
        case 'buy': return <Tag severity='info' value={text.buy} />;
        default: return <Tag severity='secondary' value={text.unknown} />;
    }
};

const RecipesTable = ({ recipes, selectedId, onSelect }: { recipes: RecipeComparison[]; selectedId?: number; onSelect: (recipeId: number) => void }) => {
    const { recipes: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const [sortByValue, setSortByValue] = useState(false);
    const [params] = useSearchParams();
    const linkedRecipe = params.get('recipe');
    const reveal = useRevealLinkedRow();
    return (
    <NativeCardTable layout='scroll' aria-label={text.ariaLabel} className='workshop-recipes' regionClassName='workshop-table-region'>
        <thead>
            <tr>
                {text.headings.map(heading => <th key={heading} scope='col'>{heading}</th>)}
                <ListingValueHeadingCell sorted={sortByValue} onToggle={() => setSortByValue(previous => !previous)} />
            </tr>
        </thead>
        <tbody>
            {byListingValue(recipes, sortByValue).map(recipe => {
                const linked = String(recipe.recipeId) === linkedRecipe;
                const selected = recipe.recipeId === selectedId;
                const able = recipe.producers.filter(producer => producer.knowsRecipe && producer.meetsSkill);
                return (
                    <tr key={recipe.recipeId} data-selected={selected ? 'true' : undefined} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                        <td>
                            <button type='button' className='workshop-recipes__select' onClick={() => onSelect(recipe.recipeId)} aria-current={selected ? 'true' : undefined}>
                                {recipe.recipeName}{recipe.outputQuantity > 1 ? format.fill(text.makes, { quantity: recipe.outputQuantity }) : ''}
                            </button>
                            {' '}<Tag severity='secondary' value={recipe.catalogSource === 'observed' ? text.observed : text.synthetic} />
                        </td>
                        <td className='workshop-recipes__profession'>{recipe.professionKey} {recipe.catalogSource === 'synthetic' ? recipe.requiredSkill : ''}</td>
                        <td><Money copper={recipe.craftCostCopper} /></td>
                        <td><Money copper={recipe.buyCopper} /></td>
                        <td>{basisLabel(recipe.buyBasis, format.locale)}</td>
                        <td><VerdictChip verdict={recipe.verdict} /></td>
                        <td><Money copper={recipe.vendorMarginCopper} /><VendorFloorEvidence quote={recipe.vendorFloor} /></td>
                        <td><Money copper={recipe.marketMarginCopper} /></td>
                        <td>{recipe.maxCraftsFromOwned}</td>
                        <td>{able.length > 0 ? able.map(producer => producer.characterName).join(', ') : text.noOne}</td>
                        <td><ListingValueEvidence value={recipe.sellThroughValue} showPrice /></td>
                    </tr>
                );
            })}
        </tbody>
    </NativeCardTable>
    );
};

const ObservationSummary = ({ recipe }: { recipe: RecipeComparison }) => {
    const { detail: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    if (recipe.observations.length === 0) return null;
    const variableOutput = recipe.maxOutputQuantity && recipe.maxOutputQuantity > recipe.outputQuantity && recipe.outputQuantity > 0;
    return (
        <p className='workshop-text workshop-text--secondary'>
            {format.fill(text.observedBy, { observations: recipe.observations.map(row => `${row.characterName} (${format.dateTime(row.observedAt)})`).join(', ') })}
            {variableOutput ? format.fill(text.variableOutput, { range: formatRange(String(recipe.outputQuantity), String(recipe.maxOutputQuantity ?? 0), format.locale) }) : ''}
        </p>
    );
};

const reagentLabel = (recipe: RecipeComparison, reagent: RecipeComparison['reagents'][number]) => {
    const idLabel = `Item #${reagent.itemId}`;
    return recipe.catalogSource === 'observed' && reagent.itemId > 0 && reagent.name !== idLabel
        ? `${reagent.name} (#${reagent.itemId})` : reagent.name;
};

const RecipeDetail = ({ recipe }: { recipe: RecipeComparison }) => {
    const { detail: text, cooldown: cooldownText } = useTranslation(workshopText);
    const format = useMessageFormat();
    const note = useAdviceNoteAsWritten();
    const cooldownLabels: Record<string, string> = { ready: cooldownText.ready, waiting: cooldownText.waiting, unknown: cooldownText.unknown };
    const cooldownNote = () => {
        if (!recipe.cooldownGroup) return recipe.catalogSource === 'observed' ? cooldownText.notObserved : '';
        if (recipe.catalogSource === 'observed') return cooldownText.observedPerCrafter;
        return recipe.cooldownHours
            ? format.fill(cooldownText.usesGroupHours, { group: recipe.cooldownGroup, hours: recipe.cooldownHours })
            : format.fill(cooldownText.usesGroup, { group: recipe.cooldownGroup });
    };
    return (
    <div className='workshop-stack'>
        <p className='workshop-text'><VerdictChip verdict={recipe.verdict} /> {recipe.explanationNote ? note(recipe.explanationNote) : recipe.explanation}</p>
        <ObservationSummary recipe={recipe} />
        <p className='workshop-text workshop-text--secondary'>
            {format.fill(text.buyPrice, { basis: basisLabel(recipe.buyBasis, format.locale) })}
            {recipe.buyBasis === 'auction' ? format.fill(text.auctionDetail, { observed: observedLabel(recipe.buyObservedAt, format.locale).toLowerCase(), quantity: recipe.buyAvailableQuantity ?? text.unknownQuantity }) : ''}.
            {' '}{text.vendorFloorOutput} <Money copper={recipe.vendorSellCopper} />. {text.auctionReference} <Money copper={recipe.marketReferenceCopper} />.
            <VendorFloorEvidence quote={recipe.vendorFloor} />
            {cooldownNote()}
        </p>
        <PriceHistoryLabel depth={recipe.marketHistoryDepth} />
        <div className='workshop-table-scroll' role='region' tabIndex={0} aria-label={text.reagentsAria}>
            <table className='workshop-table' aria-label={text.reagentsAria}>
                <thead>
                    <tr>{text.reagentHeadings.map(heading => <th key={heading} scope='col'>{heading}</th>)}</tr>
                </thead>
                <tbody>
                    {recipe.reagents.map((reagent, index) => (
                        <tr key={`${reagent.itemId}:${index}`}>
                            <td>{reagentLabel(recipe, reagent)}</td>
                            <td>{reagent.quantity || text.unknown}</td>
                            <td><Money copper={reagent.unitCopper} /></td>
                            <td>{basisLabel(reagent.basis, format.locale)}</td>
                            <td>{reagent.ownedQuantity.toLocaleString(format.locale ?? 'en-US')}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
        {recipe.producers.length === 0
            ? <div role='alert'><Message severity='warn' text={format.fill(text.noProducers, { profession: recipe.professionKey })} live={false} /></div>
            : (
                <div className='workshop-table-scroll' role='region' tabIndex={0} aria-label={text.producersAria}>
                    <table className='workshop-table' aria-label={text.producersAria}>
                        <thead>
                            <tr>{text.producerHeadings.map(heading => <th key={heading} scope='col'>{heading}</th>)}</tr>
                        </thead>
                        <tbody>
                            {recipe.producers.map(producer => (
                                <tr key={producer.characterId.toString()}>
                                    <td>{producer.characterName}</td>
                                    <td>{producer.isSkillKnown ? producer.skill : text.unknown}</td>
                                    <td><div className='workshop-row'><Tag severity='secondary' value={producer.source === 'manual' ? text.manualEntry : text.imported} /><KnowledgeChip knowledge={producer.knowledge} /></div></td>
                                    <td>{producer.knowsRecipe ? text.yes : recipe.catalogSource === 'observed' ? text.notObserved : text.notKnown}</td>
                                    <td>{producer.meetsSkill ? text.yes : recipe.catalogSource === 'observed' ? text.unknown : text.no}</td>
                                    <td>{producer.hasAllMaterials ? text.yes : text.no}</td>
                                    <td>
                                        {producer.cooldownStatus === 'none' ? '—' : cooldownLabels[producer.cooldownStatus] ?? producer.cooldownStatus}
                                        {producer.cooldownStatus === 'waiting' && producer.cooldownReadyAt ? format.fill(cooldownText.until, { time: format.dateTime(producer.cooldownReadyAt) }) : ''}
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
    </div>
    );
};

const CooldownChoices = ({ groups }: { groups: CooldownChoice[] }) => {
    const { cooldownGroups: text, cooldown: cooldownText, detail } = useTranslation(workshopText);
    const note = useAdviceNoteAsWritten();
    const format = useMessageFormat();
    const saleBasisLabel = useSaleBasisLabel();
    return (
    <div className='workshop-stack workshop-stack--tight'>
        {groups.map(group => (
            <Surface key={group.cooldownGroup} as='div' className='workshop-surface workshop-surface--padded'>
                <p className='workshop-subheading workshop-text--capitalize'>{group.cooldownGroup}{group.cooldownHours ? format.fill(cooldownText.groupHours, { hours: group.cooldownHours }) : ''}</p>
                <p className='workshop-text'>{format.fill(text.sharedBy, { recipes: group.recipes.join(', ') })}</p>
                <p className='workshop-text'>
                    {text.bestUse}{group.bestRecipeName
                        ? format.parts(text.bestUseDetail, { recipe: group.bestRecipeName, margin: <Money copper={group.bestMarginCopper} />, basis: saleBasisLabel(group.marginBasis) })
                        : detail.unknown}
                    <VendorFloorEvidence quote={group.vendorFloor} />
                </p>
                <span className='workshop-text workshop-text--caption workshop-text--secondary'>{group.noteEvidence ? note(group.noteEvidence) : group.note}</span>
            </Surface>
        ))}
    </div>
    );
};

const firstDisposals = 5;

const DisposalTable = ({ disposals }: { disposals: DisposalComparison[] }) => {
    const { disposal: text, detail } = useTranslation(workshopText);
    const note = useAdviceNoteAsWritten();
    const format = useMessageFormat();
    const saleBasisLabel = useSaleBasisLabel();
    const [showsAll, setShowsAll] = useState(false);
    return <>
    <NativeCardTable layout='brief' aria-label={text.ariaLabel} className='workshop-table workshop-disposals' regionClassName='workshop-table-region'>
        <thead>
            <tr>
                {text.headings.map(heading => <th key={heading} scope='col'>{heading}</th>)}
            </tr>
        </thead>
        <tbody>
            {(showsAll ? disposals : disposals.slice(0, firstDisposals)).map(disposal => (
                <tr key={disposal.itemId}>
                    <th scope='row'>{disposal.name}</th>
                    <td>{disposal.ownedQuantity.toLocaleString(format.locale ?? 'en-US')}</td>
                    <td><Money copper={disposal.vendorCopper} /><VendorFloorEvidence quote={disposal.vendorFloor} /></td>
                    <td><Money copper={disposal.auctionReferenceCopper} />{disposal.auctionObservedAt ? ` · ${observedLabel(disposal.auctionObservedAt, format.locale).toLowerCase()}` : ''}<PriceHistoryLabel depth={disposal.marketHistoryDepth} /></td>
                    <td><Money copper={disposal.disenchantExpectedCopper} /></td>
                    <td>{text.status[disposal.disenchantStatus] ?? disposal.disenchantStatus}</td>
                    <td>
                        {disposal.bestKnown === 'unknown' ? detail.unknown : saleBasisLabel(disposal.bestKnown)}
                        {disposal.bestKnown !== 'unknown' && !disposal.isRanked && <span className='workshop-text workshop-text--caption workshop-text--secondary workshop-text--block'>{text.onlyKnown}</span>}
                    </td>
                    <td>{disposal.evidenceNotes.length > 0 && <details>
                        <summary>{text.showEvidence}</summary>
                        {disposal.evidenceNotes.map(line => <span key={line.text} className='workshop-text workshop-text--caption workshop-text--block'>{note(line)}</span>)}
                    </details>}</td>
                </tr>
            ))}
        </tbody>
    </NativeCardTable>
    {disposals.length > firstDisposals && <div><Button variant='outline' aria-expanded={showsAll} onClick={() => setShowsAll(!showsAll)}
        label={format.fill(showsAll ? text.showFewer : text.showAll, { count: format.number(showsAll ? firstDisposals : disposals.length) })} /></div>}
    </>;
};

const WorkshopListingMarket = ({ markets, selected, select, isDemo }: SelectedMarket & { isDemo: boolean }) => {
    const text = useTranslation(listingValueText);
    if (isDemo) return null;
    return <>
        {markets.length > 0 && <MarketSelector markets={markets} selected={selected} onSelect={select} />}
        <span className='workshop-text workshop-text--caption workshop-text--secondary workshop-text--block'>{text.workshopNote}</span>
    </>;
};

const useWorkshopComparison = (workspaceId: Guid) => {
    const listingMarket = useSelectedMarket();
    const market = listingMarket.selected;
    const request = { workspaceId, marketKey, listingMarketKey: market?.isFixture ? undefined : market?.key };
    const [comparison, refresh] = CompareWithListingValuesForWorkspace.use(request);
    return { listingMarket, comparison, refresh: () => { refresh(request); } };
};

const WorkshopView = ({ workspaceId }: { workspaceId: Guid }) => {
    const { view: text } = useTranslation(workshopText);
    const planNote = useProductionPlanNote();
    const note = useAdviceNoteAsWritten();
    const filterId = useId();
    const format = useMessageFormat();
    const { comparison, listingMarket, refresh } = useWorkshopComparison(workspaceId);
    const [floors] = VendorFloorsInWorkspace.use({ workspaceId });
    const { revision: accountRevision, hasNoCharacters } = useAccountRevision(workspaceId);
    const recipeRevision = useRecipeRevision(workspaceId);
    const revision = `${accountRevision}|${recipeRevision}`;
    const [params, setParams] = useSearchParams();
    const linkedRecipe = params.get('recipe');
    const [pickedId, setPickedId] = useState<number>();
    const select = (id: number) => {
        setPickedId(id);
        if (!linkedRecipe) return;
        setParams(previous => {
            const next = new URLSearchParams(previous);
            next.delete('recipe');
            next.delete('crafter');
            return next;
        }, { replace: true });
    };

    const vendorRevision = floors.data.map(({ quote }) => `${quote.itemId}:${quote.observedAt}:${quote.unitCopper}`).join('|');
    const valuationRevision = `${revision}|${vendorRevision}`;
    useRefreshOn(valuationRevision, refresh);

    const data = comparison.isReady && comparison.hasData ? comparison.data : undefined;
    const selected = data?.recipes.find(recipe => linkedRecipe ? String(recipe.recipeId) === linkedRecipe : recipe.recipeId === pickedId);
    const [recipeSearch, setRecipeSearch] = useState('');
    const craftingLabels = useTranslation(craftersText);
    const search = recipeSearch.trim().toLocaleLowerCase();
    const itemNames = useItemNames(workspaceId);
    const matching = data?.recipes.filter(recipe => [recipe.recipeName, itemNames.get(recipe.outputItemId)?.name ?? recipe.outputName]
        .some(name => name.toLocaleLowerCase().includes(search))) ?? [];
    const initialCrafter = linkedRecipe ? params.get('crafter') ?? undefined : undefined;

    return (
        <QueryState isReady={comparison.isReady} isPerforming={comparison.isPerforming} hasData={comparison.hasData} isAuthorized={comparison.isAuthorized} isSuccess={comparison.isSuccess}>
            {data && hasNoCharacters && <NoHoldingsYet what='is nothing to compare against owned stock' />}
            {data && !(hasNoCharacters) && (
                <>
                    <div className='workshop-row'>
                        {data.isDemo && <DemoChip />}
                        <EstimateChip label={text.estimates} />
                    </div>
                    <FixtureNotice version={data.catalogVersion} notice={data.catalogNotice && planNote(data.catalogNotice)} />
                    {!data.hasMarketPrices && (
                        <div role='alert'><Message severity='warn' text={text.noMarket} live={false} /></div>
                    )}
                    {data.statedDefaultNotes.map(sentence => (
                        <span key={sentence.key} className='workshop-text workshop-text--caption workshop-text--secondary'>{note(sentence)}</span>
                    ))}
                    <IdleCooldownPanel workspaceId={workspaceId} isDemo={data.isDemo} market={listingMarket.selected} revision={valuationRevision} />
                    <Panel title={text.craftOrBuy} aside={<Tag severity='secondary' value={format.fill(text.market, { market: data.marketKey })} />}>
                        <WorkshopListingMarket {...listingMarket} isDemo={data.isDemo} />
                        <div className='workshop-field'>
                            <label className='workshop-field__label' htmlFor={filterId}>{craftingLabels.filter}</label>
                            <TextInput id={filterId} value={recipeSearch} onChange={setRecipeSearch} />
                        </div>
                        <RecipesTable recipes={matching} selectedId={selected?.recipeId} onSelect={select} />
                        {search && matching.length === 0 && <p className='workshop-text'>{craftingLabels.noMatch}</p>}
                        <span className='workshop-text workshop-text--caption workshop-text--secondary'>{text.selectHint}</span>
                    </Panel>
                    {!selected && <RecipeVendorSightingsPanel workspaceId={workspaceId} search={search} />}
                    {selected && (
                        <Panel title={selected.recipeName} aside={<Tag severity='secondary' value={format.fill(text.makes, { quantity: selected.outputQuantity, output: selected.outputName })} />}>
                            <RecipeDetail recipe={selected} />
                            <WhoCanCraftPanel key={selected.recipeId} workspaceId={workspaceId} recipeId={selected.recipeId} revision={revision} />
                            <RecipeVendorSightingsPanel workspaceId={workspaceId} search={search} recipeName={selected.recipeName} />
                            <h3 className='workshop-heading'>{text.productionPlan}</h3>
                            <ProductionPlanner key={`${selected.recipeId}:${initialCrafter ?? ''}`} initialCrafter={initialCrafter} workspaceId={workspaceId} recipeId={selected.recipeId} recipeName={selected.recipeName} marketKey={marketKey} producers={selected.producers} revision={revision} />
                        </Panel>
                    )}
                    {data.cooldownGroups.length > 0 && (
                        <Panel title={text.sharedCooldowns}>
                            <CooldownChoices groups={data.cooldownGroups} />
                        </Panel>
                    )}
                    <Panel title={text.disposals}>
                        {data.disposals.length > 0
                            ? <DisposalTable disposals={data.disposals} />
                            : <p className='workshop-text workshop-text--secondary'>{text.noDisposals}</p>}
                        <span className='workshop-text workshop-text--caption workshop-text--secondary'>{text.disenchantNote}</span>
                    </Panel>
                    {!data.isDemo && <DisenchantYieldPanel workspaceId={workspaceId} />}
                    <NoteList title={text.assumptions} notes={data.assumptionNotes.map(note)} />
                </>
            )}
        </QueryState>
    );
};

export const WorkshopPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    const { page: text } = useTranslation(workshopText);
    return (
        <section className='workshop-stack workshop-stack--page'>
            <h1 className='workshop-title'>{text.title}</h1>
            {selected ? (
                <>
                    <SavedPlansPanel key={`saved:${selected.id}`} workspaceId={selected.id} />
                    <ProfessionSkillLinesPanel key={`professions:${selected.id}`} workspaceId={selected.id} includeCatalog />
                    <WorkshopView key={String(selected.id)} workspaceId={selected.id} />
                </>
            ) : isLoading ? <p className='workshop-text workshop-text--secondary'>{text.loading}</p> : <EmptyState reason='noImport' section='workshop' message={text.noWorkspace} />}
        </section>
    );
};
