// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../Economy/Pricing/PriceHistoryLabel';
import { useItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../Design/useRevealLinkedRow';
import { useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { Alert, Box, ButtonBase, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { workshopText } from './workshopText';
import { CompareWithListingValuesForWorkspace, CooldownChoice, DisposalComparison, RecipeComparison } from './Comparison/Compare/Compare';
import { MarketSelector } from '../Market/MarketSelector';
import { type SelectedMarket, useSelectedMarket } from '../Market/useSelectedMarket';
import { byListingValue, ListingValueEvidence, ListingValueHeading } from '../Market/Selling/ListingValues/ListingValueEvidence';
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
import { scrollTableSx } from '../Design/responsive';
import { formatRange } from '../Design/evidence';

const marketKey = 'default';
const useSaleBasisLabel = () => {
    const { disposal } = useTranslation(workshopText);
    const locale = useMessageFormat().locale;
    return (basis: string) => basis === 'vendor' ? disposal.vendorFloor : basisLabel(basis, locale);
};

const VerdictChip = ({ verdict }: { verdict: string }) => {
    const { verdict: text } = useTranslation(workshopText);
    switch (verdict) {
        case 'craft': return <Chip size='small' color='success' label={text.craft} />;
        case 'buy': return <Chip size='small' color='info' label={text.buy} />;
        default: return <Chip size='small' variant='outlined' label={text.unknown} />;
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
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={text.ariaLabel} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    {text.headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                    <ListingValueHeading sorted={sortByValue} onToggle={() => setSortByValue(previous => !previous)} />
                </TableRow>
            </TableHead>
            <TableBody>
                {byListingValue(recipes, sortByValue).map(recipe => {
                    const linked = String(recipe.recipeId) === linkedRecipe;
                    const able = recipe.producers.filter(producer => producer.knowsRecipe && producer.meetsSkill);
                    return (
                        <TableRow key={recipe.recipeId} hover selected={recipe.recipeId === selectedId} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                            <TableCell>
                                <ButtonBase onClick={() => onSelect(recipe.recipeId)} aria-current={recipe.recipeId === selectedId ? 'true' : undefined}
                                    sx={{ font: 'inherit', textAlign: 'left', textDecoration: 'underline' }}>
                                    {recipe.recipeName}{recipe.outputQuantity > 1 ? format.fill(text.makes, { quantity: recipe.outputQuantity }) : ''}
                                </ButtonBase>
                                {' '}<Chip size='small' variant='outlined' label={recipe.catalogSource === 'observed' ? text.observed : text.synthetic} />
                            </TableCell>
                            <TableCell sx={{ textTransform: 'capitalize' }}>{recipe.professionKey} {recipe.catalogSource === 'synthetic' ? recipe.requiredSkill : ''}</TableCell>
                            <TableCell><Money copper={recipe.craftCostCopper} /></TableCell>
                            <TableCell><Money copper={recipe.buyCopper} /></TableCell>
                            <TableCell>{basisLabel(recipe.buyBasis, format.locale)}</TableCell>
                            <TableCell><VerdictChip verdict={recipe.verdict} /></TableCell>
                            <TableCell><Money copper={recipe.vendorMarginCopper} /><VendorFloorEvidence quote={recipe.vendorFloor} /></TableCell>
                            <TableCell><Money copper={recipe.marketMarginCopper} /></TableCell>
                            <TableCell>{recipe.maxCraftsFromOwned}</TableCell>
                            <TableCell>{able.length > 0 ? able.map(producer => producer.characterName).join(', ') : text.noOne}</TableCell>
                            <TableCell><ListingValueEvidence value={recipe.sellThroughValue} showPrice /></TableCell>
                        </TableRow>
                    );
                })}
            </TableBody>
        </Table>
    </TableContainer>
    );
};

const ObservationSummary = ({ recipe }: { recipe: RecipeComparison }) => {
    const { detail: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    if (recipe.observations.length === 0) return null;
    const variableOutput = recipe.maxOutputQuantity && recipe.maxOutputQuantity > recipe.outputQuantity && recipe.outputQuantity > 0;
    return (
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.observedBy, { observations: recipe.observations.map(row => `${row.characterName} (${format.dateTime(row.observedAt)})`).join(', ') })}
            {variableOutput ? format.fill(text.variableOutput, { range: formatRange(String(recipe.outputQuantity), String(recipe.maxOutputQuantity ?? 0), format.locale) }) : ''}
        </Typography>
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
    const cooldownLabels: Record<string, string> = { ready: cooldownText.ready, waiting: cooldownText.waiting, unknown: cooldownText.unknown };
    const cooldownNote = () => {
        if (!recipe.cooldownGroup) return recipe.catalogSource === 'observed' ? cooldownText.notObserved : '';
        if (recipe.catalogSource === 'observed') return cooldownText.observedPerCrafter;
        return recipe.cooldownHours
            ? format.fill(cooldownText.usesGroupHours, { group: recipe.cooldownGroup, hours: recipe.cooldownHours })
            : format.fill(cooldownText.usesGroup, { group: recipe.cooldownGroup });
    };
    return (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Typography variant='body2'><VerdictChip verdict={recipe.verdict} /> {recipe.explanation}</Typography>
        <ObservationSummary recipe={recipe} />
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.buyPrice, { basis: basisLabel(recipe.buyBasis, format.locale) })}
            {recipe.buyBasis === 'auction' ? format.fill(text.auctionDetail, { observed: observedLabel(recipe.buyObservedAt, format.locale).toLowerCase(), quantity: recipe.buyAvailableQuantity ?? text.unknownQuantity }) : ''}.
            {' '}{text.vendorFloorOutput} <Money copper={recipe.vendorSellCopper} />. {text.auctionReference} <Money copper={recipe.marketReferenceCopper} />.
            <VendorFloorEvidence quote={recipe.vendorFloor} />
            {cooldownNote()}
        </Typography>
        <PriceHistoryLabel depth={recipe.marketHistoryDepth} />
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label={text.reagentsAria} sx={scrollTableSx}>
                <TableHead>
                    <TableRow>{text.reagentHeadings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                </TableHead>
                <TableBody>
                    {recipe.reagents.map((reagent, index) => (
                        <TableRow key={`${reagent.itemId}:${index}`}>
                            <TableCell>{reagentLabel(recipe, reagent)}</TableCell>
                            <TableCell>{reagent.quantity || text.unknown}</TableCell>
                            <TableCell><Money copper={reagent.unitCopper} /></TableCell>
                            <TableCell>{basisLabel(reagent.basis, format.locale)}</TableCell>
                            <TableCell>{reagent.ownedQuantity.toLocaleString(format.locale ?? 'en-US')}</TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </TableContainer>
        {recipe.producers.length === 0
            ? <Alert severity='warning' variant='outlined'>{format.fill(text.noProducers, { profession: recipe.professionKey })}</Alert>
            : (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.producersAria} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>{text.producerHeadings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {recipe.producers.map(producer => (
                                <TableRow key={producer.characterId.toString()}>
                                    <TableCell>{producer.characterName}</TableCell>
                                    <TableCell>{producer.isSkillKnown ? producer.skill : text.unknown}</TableCell>
                                    <TableCell><Box sx={{ display: 'flex', gap: 0.5 }}><Chip size='small' variant='outlined' label={producer.source === 'manual' ? text.manualEntry : text.imported} /><KnowledgeChip knowledge={producer.knowledge} /></Box></TableCell>
                                    <TableCell>{producer.knowsRecipe ? text.yes : recipe.catalogSource === 'observed' ? text.notObserved : text.notKnown}</TableCell>
                                    <TableCell>{producer.meetsSkill ? text.yes : recipe.catalogSource === 'observed' ? text.unknown : text.no}</TableCell>
                                    <TableCell>{producer.hasAllMaterials ? text.yes : text.no}</TableCell>
                                    <TableCell>
                                        {producer.cooldownStatus === 'none' ? '—' : cooldownLabels[producer.cooldownStatus] ?? producer.cooldownStatus}
                                        {producer.cooldownStatus === 'waiting' && producer.cooldownReadyAt ? format.fill(cooldownText.until, { time: format.dateTime(producer.cooldownReadyAt) }) : ''}
                                    </TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
    </Box>
    );
};

const CooldownChoices = ({ groups }: { groups: CooldownChoice[] }) => {
    const { cooldownGroups: text, cooldown: cooldownText, detail } = useTranslation(workshopText);
    const format = useMessageFormat();
    const saleBasisLabel = useSaleBasisLabel();
    return (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
        {groups.map(group => (
            <Paper key={group.cooldownGroup} variant='outlined' sx={{ p: 1.5 }}>
                <Typography variant='subtitle2' sx={{ textTransform: 'capitalize' }}>{group.cooldownGroup}{group.cooldownHours ? format.fill(cooldownText.groupHours, { hours: group.cooldownHours }) : ''}</Typography>
                <Typography variant='body2'>{format.fill(text.sharedBy, { recipes: group.recipes.join(', ') })}</Typography>
                <Typography variant='body2'>
                    {text.bestUse}{group.bestRecipeName
                        ? format.parts(text.bestUseDetail, { recipe: group.bestRecipeName, margin: <Money copper={group.bestMarginCopper} />, basis: saleBasisLabel(group.marginBasis) })
                        : detail.unknown}
                    <VendorFloorEvidence quote={group.vendorFloor} />
                </Typography>
                <Typography variant='caption' color='text.secondary'>{group.note}</Typography>
            </Paper>
        ))}
    </Box>
    );
};

const DisposalTable = ({ disposals }: { disposals: DisposalComparison[] }) => {
    const { disposal: text, detail } = useTranslation(workshopText);
    const format = useMessageFormat();
    const saleBasisLabel = useSaleBasisLabel();
    return (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={text.ariaLabel} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    {text.headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {disposals.map(disposal => (
                    <TableRow key={disposal.itemId}>
                        <TableCell>{disposal.name}</TableCell>
                        <TableCell>{disposal.ownedQuantity.toLocaleString(format.locale ?? 'en-US')}</TableCell>
                        <TableCell><Money copper={disposal.vendorCopper} /><VendorFloorEvidence quote={disposal.vendorFloor} /></TableCell>
                        <TableCell><Money copper={disposal.auctionReferenceCopper} />{disposal.auctionObservedAt ? ` · ${observedLabel(disposal.auctionObservedAt, format.locale).toLowerCase()}` : ''}<PriceHistoryLabel depth={disposal.marketHistoryDepth} /></TableCell>
                        <TableCell><Money copper={disposal.disenchantExpectedCopper} /></TableCell>
                        <TableCell>{text.status[disposal.disenchantStatus] ?? disposal.disenchantStatus}</TableCell>
                        <TableCell>
                            {disposal.bestKnown === 'unknown' ? detail.unknown : saleBasisLabel(disposal.bestKnown)}
                            {disposal.bestKnown !== 'unknown' && !disposal.isRanked && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{text.onlyKnown}</Typography>}
                        </TableCell>
                        <TableCell>{disposal.evidence.map(line => <Typography key={line} variant='caption' sx={{ display: 'block' }}>{line}</Typography>)}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
    );
};

const WorkshopListingMarket = ({ markets, selected, select, isDemo }: SelectedMarket & { isDemo: boolean }) => {
    const text = useTranslation(listingValueText);
    if (isDemo) return null;
    return <>
        {markets.length > 0 && <MarketSelector markets={markets} selected={selected} onSelect={select} />}
        <Typography variant='caption' display='block' color='text.secondary'>{text.workshopNote}</Typography>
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

    const data = comparison.hasData ? comparison.data : undefined;
    const selected = data?.recipes.find(recipe => linkedRecipe ? String(recipe.recipeId) === linkedRecipe : recipe.recipeId === pickedId);
    const [recipeSearch, setRecipeSearch] = useState('');
    const craftingLabels = useTranslation(craftersText);
    const search = recipeSearch.trim().toLocaleLowerCase();
    const itemNames = useItemNames(workspaceId);
    const matching = data?.recipes.filter(recipe => [recipe.recipeName, itemNames.get(recipe.outputItemId)?.name ?? recipe.outputName]
        .some(name => name.toLocaleLowerCase().includes(search))) ?? [];
    const initialCrafter = linkedRecipe ? params.get('crafter') ?? undefined : undefined;

    return (
        <QueryState isPerforming={comparison.isPerforming} hasData={comparison.hasData} isAuthorized={comparison.isAuthorized} isSuccess={comparison.isSuccess}>
            {data && hasNoCharacters && <NoHoldingsYet what='is nothing to compare against owned stock' />}
            {data && !(hasNoCharacters) && (
                <>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        {data.isDemo && <DemoChip />}
                        <EstimateChip label={text.estimates} />
                    </Box>
                    <FixtureNotice version={data.catalogVersion} notice={data.catalogNotice} />
                    {!data.hasMarketPrices && (
                        <Alert severity='warning' variant='outlined'>
                            {text.noMarket}
                        </Alert>
                    )}
                    <IdleCooldownPanel workspaceId={workspaceId} isDemo={data.isDemo} market={listingMarket.selected} revision={valuationRevision} />
                    <Panel title={text.craftOrBuy} aside={<Chip size='small' variant='outlined' label={format.fill(text.market, { market: data.marketKey })} />}>
                        <WorkshopListingMarket {...listingMarket} isDemo={data.isDemo} />
                        <TextField size='small' label={craftingLabels.filter} value={recipeSearch} onChange={event => setRecipeSearch(event.target.value)} />
                        <RecipesTable recipes={matching} selectedId={selected?.recipeId} onSelect={select} />
                        {search && matching.length === 0 && <Typography variant='body2'>{craftingLabels.noMatch}</Typography>}
                        <Typography variant='caption' color='text.secondary'>{text.selectHint}</Typography>
                    </Panel>
                    {!selected && <RecipeVendorSightingsPanel workspaceId={workspaceId} search={search} />}
                    {selected && (
                        <Panel title={selected.recipeName} aside={<Chip size='small' variant='outlined' label={format.fill(text.makes, { quantity: selected.outputQuantity, output: selected.outputName })} />}>
                            <RecipeDetail recipe={selected} />
                            <WhoCanCraftPanel key={selected.recipeId} workspaceId={workspaceId} recipeId={selected.recipeId} revision={revision} />
                            <RecipeVendorSightingsPanel workspaceId={workspaceId} search={search} recipeName={selected.recipeName} />
                            <Typography variant='h3' component='h3' sx={{ fontSize: 16, mt: 1 }}>{text.productionPlan}</Typography>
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
                            : <Typography color='text.secondary'>{text.noDisposals}</Typography>}
                        <Typography variant='caption' color='text.secondary'>{text.disenchantNote}</Typography>
                    </Panel>
                    {!data.isDemo && <DisenchantYieldPanel workspaceId={workspaceId} />}
                    <NoteList title={text.assumptions} notes={data.assumptions} />
                </>
            )}
        </QueryState>
    );
};

export const WorkshopPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    const { page: text } = useTranslation(workshopText);
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            {selected ? (
                <>
                    <SavedPlansPanel key={`saved:${selected.id}`} workspaceId={selected.id} />
                    <ProfessionSkillLinesPanel key={`professions:${selected.id}`} workspaceId={selected.id} includeCatalog />
                    <WorkshopView key={String(selected.id)} workspaceId={selected.id} />
                </>
            ) : isLoading ? <Typography color='text.secondary'>{text.loading}</Typography> : <EmptyState reason='noImport' section='workshop' message={text.noWorkspace} />}
        </Box>
    );
};
