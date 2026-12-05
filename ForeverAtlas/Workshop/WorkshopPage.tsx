// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CompareWithVendorFloorsForWorkspace, CooldownChoice, DisposalComparison, RecipeComparison } from './Comparison/Compare/Compare';
import { ProductionPlanner } from './Production/Plan/ProductionPlanner';
import { SavedPlansPanel } from './Production/Listing/SavedPlansPanel';
import { NoHoldingsYet } from './Demo/Load/NoHoldingsYet';
import { useRecipeRevision } from '../Professions/Recipes/Observing/useRecipeRevision';
import { useAccountRevision } from '../Inventory/Holdings/useAccountRevision';
import { VendorFloorsInWorkspace } from '../Inventory/ItemCatalog/VendorFloor/VendorFloor';
import { VendorFloorEvidence } from '../Economy/Pricing/VendorFloorEvidence';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { DemoChip, EstimateChip, FixtureNotice, KnowledgeChip, Money, NoteList, Panel, basisLabel, observedLabel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useRefreshOn } from '../Design/useRefreshOn';

const marketKey = 'default';
const saleBasisLabel = (basis: string) => basis === 'vendor' ? 'Vendor floor' : basisLabel(basis);

const VerdictChip = ({ verdict }: { verdict: string }) => {
    switch (verdict) {
        case 'craft': return <Chip size='small' color='success' label='Crafting costs less' />;
        case 'buy': return <Chip size='small' color='info' label='Buying costs no more' />;
        default: return <Chip size='small' variant='outlined' label='Unknown' />;
    }
};

const cooldownLabels: Record<string, string> = { ready: 'cooldown ready', waiting: 'cooldown waiting', unknown: 'cooldown unknown' };

const RecipesTable = ({ recipes, selectedId, onSelect }: { recipes: RecipeComparison[]; selectedId?: number; onSelect: (recipeId: number) => void }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Craft or buy comparison'>
            <TableHead>
                <TableRow>
                    {['Recipe', 'Profession', 'Craft cost', 'Buy price', 'Buy source', 'Craft or buy', 'Margin at vendor floor', 'Margin at auction reference', 'Crafts from owned stock', 'Who can craft'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {recipes.map(recipe => {
                    const able = recipe.producers.filter(producer => producer.knowsRecipe && producer.meetsSkill);
                    return (
                        <TableRow key={recipe.recipeId} hover selected={recipe.recipeId === selectedId} tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => onSelect(recipe.recipeId)} onKeyDown={event => { if (event.key === 'Enter') onSelect(recipe.recipeId); }}>
                            <TableCell>
                                {recipe.recipeName}{recipe.outputQuantity > 1 ? ` (makes ${recipe.outputQuantity})` : ''}
                                {' '}<Chip size='small' variant='outlined' label={recipe.catalogSource === 'observed' ? 'Observed' : 'Synthetic'} />
                            </TableCell>
                            <TableCell sx={{ textTransform: 'capitalize' }}>{recipe.professionKey} {recipe.catalogSource === 'synthetic' ? recipe.requiredSkill : ''}</TableCell>
                            <TableCell><Money copper={recipe.craftCostCopper} /></TableCell>
                            <TableCell><Money copper={recipe.buyCopper} /></TableCell>
                            <TableCell>{basisLabel(recipe.buyBasis)}</TableCell>
                            <TableCell><VerdictChip verdict={recipe.verdict} /></TableCell>
                            <TableCell><Money copper={recipe.vendorMarginCopper} /><VendorFloorEvidence quote={recipe.vendorFloor} /></TableCell>
                            <TableCell><Money copper={recipe.marketMarginCopper} /></TableCell>
                            <TableCell>{recipe.maxCraftsFromOwned}</TableCell>
                            <TableCell>{able.length > 0 ? able.map(producer => producer.characterName).join(', ') : 'No one known'}</TableCell>
                        </TableRow>
                    );
                })}
            </TableBody>
        </Table>
    </TableContainer>
);

const ObservationSummary = ({ recipe }: { recipe: RecipeComparison }) => {
    if (recipe.observations.length === 0) return null;
    const variableOutput = recipe.maxOutputQuantity && recipe.maxOutputQuantity > recipe.outputQuantity && recipe.outputQuantity > 0;
    return (
        <Typography variant='body2' color='text.secondary'>
            Observed by {recipe.observations.map(row => `${row.characterName} (${new Date(row.observedAt).toLocaleString()})`).join(', ')}.
            {variableOutput ? ` Makes ${recipe.outputQuantity}–${recipe.maxOutputQuantity}; estimates use the minimum.` : ''}
        </Typography>
    );
};

const reagentLabel = (recipe: RecipeComparison, reagent: RecipeComparison['reagents'][number]) => {
    const idLabel = `Item #${reagent.itemId}`;
    return recipe.catalogSource === 'observed' && reagent.itemId > 0 && reagent.name !== idLabel
        ? `${reagent.name} (#${reagent.itemId})` : reagent.name;
};

const cooldownText = (recipe: RecipeComparison) => {
    if (!recipe.cooldownGroup) return recipe.catalogSource === 'observed' ? ' Cooldown not observed.' : '';
    return recipe.catalogSource === 'observed' ? ' Cooldown observed separately for each crafter.' :
        ` Uses the ${recipe.cooldownGroup} cooldown${recipe.cooldownHours ? ` (${recipe.cooldownHours} h, fixture)` : ''}.`;
};

const RecipeDetail = ({ recipe }: { recipe: RecipeComparison }) => (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Typography variant='body2'><VerdictChip verdict={recipe.verdict} /> {recipe.explanation}</Typography>
        <ObservationSummary recipe={recipe} />
        <Typography variant='body2' color='text.secondary'>
            Buy price: {basisLabel(recipe.buyBasis)}
            {recipe.buyBasis === 'auction' ? `, ${observedLabel(recipe.buyObservedAt).toLowerCase()}, ${recipe.buyAvailableQuantity ?? 'unknown quantity'} listed` : ''}.
            {' '}Vendor floor for the output: <Money copper={recipe.vendorSellCopper} />. Auction reference: <Money copper={recipe.marketReferenceCopper} />.
            <VendorFloorEvidence quote={recipe.vendorFloor} />
            {cooldownText(recipe)}
        </Typography>
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label='Reagents'>
                <TableHead>
                    <TableRow>{['Reagent', 'Per craft', 'Unit cost', 'Cheapest known route', 'Owned (transferable)'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                </TableHead>
                <TableBody>
                    {recipe.reagents.map((reagent, index) => (
                        <TableRow key={`${reagent.itemId}:${index}`}>
                            <TableCell>{reagentLabel(recipe, reagent)}</TableCell>
                            <TableCell>{reagent.quantity || 'Unknown'}</TableCell>
                            <TableCell><Money copper={reagent.unitCopper} /></TableCell>
                            <TableCell>{basisLabel(reagent.basis)}</TableCell>
                            <TableCell>{reagent.ownedQuantity.toLocaleString('en-US')}</TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </TableContainer>
        {recipe.producers.length === 0
            ? <Alert severity='warning' variant='outlined'>No character is known to have {recipe.professionKey}. A profession that was not imported is unknown; record it under Professions.</Alert>
            : (
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Characters with the profession'>
                        <TableHead>
                            <TableRow>{['Character', 'Skill', 'Skill source', 'Knows recipe', 'Meets skill', 'Holds all reagents', 'Cooldown'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {recipe.producers.map(producer => (
                                <TableRow key={producer.characterId.toString()}>
                                    <TableCell>{producer.characterName}</TableCell>
                                    <TableCell>{producer.isSkillKnown ? producer.skill : 'Unknown'}</TableCell>
                                    <TableCell><Box sx={{ display: 'flex', gap: 0.5 }}><Chip size='small' variant='outlined' label={producer.source === 'manual' ? 'Manual entry' : 'Imported'} /><KnowledgeChip knowledge={producer.knowledge} /></Box></TableCell>
                                    <TableCell>{producer.knowsRecipe ? 'Yes' : recipe.catalogSource === 'observed' ? 'Not observed' : 'Not known'}</TableCell>
                                    <TableCell>{producer.meetsSkill ? 'Yes' : recipe.catalogSource === 'observed' ? 'Unknown' : 'No'}</TableCell>
                                    <TableCell>{producer.hasAllMaterials ? 'Yes' : 'No'}</TableCell>
                                    <TableCell>
                                        {producer.cooldownStatus === 'none' ? '—' : cooldownLabels[producer.cooldownStatus] ?? producer.cooldownStatus}
                                        {producer.cooldownStatus === 'waiting' && producer.cooldownReadyAt ? ` until ${new Date(producer.cooldownReadyAt).toLocaleString()}` : ''}
                                    </TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
    </Box>
);

const CooldownChoices = ({ groups }: { groups: CooldownChoice[] }) => (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
        {groups.map(group => (
            <Paper key={group.cooldownGroup} variant='outlined' sx={{ p: 1.5 }}>
                <Typography variant='subtitle2' sx={{ textTransform: 'capitalize' }}>{group.cooldownGroup}{group.cooldownHours ? ` · ${group.cooldownHours} h (fixture)` : ''}</Typography>
                <Typography variant='body2'>Shared by: {group.recipes.join(', ')}</Typography>
                <Typography variant='body2'>
                    Best known use per cooldown: {group.bestRecipeName
                        ? <>{group.bestRecipeName}, margin <Money copper={group.bestMarginCopper} /> ({saleBasisLabel(group.marginBasis)} value, estimate)</>
                        : 'Unknown'}
                    <VendorFloorEvidence quote={group.vendorFloor} />
                </Typography>
                <Typography variant='caption' color='text.secondary'>{group.note}</Typography>
            </Paper>
        ))}
    </Box>
);

const disenchantLabels: Record<string, string> = {
    'valued': 'Expected value',
    'not-applicable': 'Cannot be disenchanted',
    'unknown-distribution': 'Outcome rates unknown',
    'unvalued': 'Outcome has no price',
    'no-eligible-character': 'No eligible enchanter known',
    'outputs-not-tradeable': 'Outcome cannot be traded',
};

const DisposalTable = ({ disposals }: { disposals: DisposalComparison[] }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Vendor, auction or disenchant'>
            <TableHead>
                <TableRow>
                    {['Item', 'Owned', 'Vendor floor', 'Auction reference', 'Disenchant, expected', 'Disenchant state', 'Highest known value', 'Evidence'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {disposals.map(disposal => (
                    <TableRow key={disposal.itemId}>
                        <TableCell>{disposal.name}</TableCell>
                        <TableCell>{disposal.ownedQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell><Money copper={disposal.vendorCopper} /><VendorFloorEvidence quote={disposal.vendorFloor} /></TableCell>
                        <TableCell><Money copper={disposal.auctionReferenceCopper} />{disposal.auctionObservedAt ? ` · ${observedLabel(disposal.auctionObservedAt).toLowerCase()}` : ''}</TableCell>
                        <TableCell><Money copper={disposal.disenchantExpectedCopper} /></TableCell>
                        <TableCell>{disenchantLabels[disposal.disenchantStatus] ?? disposal.disenchantStatus}</TableCell>
                        <TableCell>
                            {disposal.bestKnown === 'unknown' ? 'Unknown' : saleBasisLabel(disposal.bestKnown)}
                            {disposal.bestKnown !== 'unknown' && !disposal.isRanked && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>Only known value; not a ranking</Typography>}
                        </TableCell>
                        <TableCell>{disposal.evidence.map(line => <Typography key={line} variant='caption' sx={{ display: 'block' }}>{line}</Typography>)}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const WorkshopView = ({ workspaceId }: { workspaceId: Guid }) => {
    const [comparison, refresh] = CompareWithVendorFloorsForWorkspace.use({ workspaceId, marketKey });
    const [floors] = VendorFloorsInWorkspace.use({ workspaceId });
    const { revision: accountRevision, hasNoCharacters } = useAccountRevision(workspaceId);
    const recipeRevision = useRecipeRevision(workspaceId);
    const revision = `${accountRevision}|${recipeRevision}`;
    const [selectedId, setSelectedId] = useState<number>();

    const vendorRevision = floors.data.map(({ quote }) => `${quote.itemId}:${quote.observedAt}:${quote.unitCopper}`).join('|');
    useRefreshOn(`${revision}|${vendorRevision}`, () => { refresh({ workspaceId, marketKey }); });

    const data = comparison.hasData ? comparison.data : undefined;
    const selected = data?.recipes.find(recipe => recipe.recipeId === selectedId);

    return (
        <QueryState isPerforming={comparison.isPerforming} hasData={comparison.hasData} isAuthorized={comparison.isAuthorized} isSuccess={comparison.isSuccess}>
            {data && hasNoCharacters && <NoHoldingsYet what='is nothing to compare against owned stock' />}
            {data && !(hasNoCharacters) && (
                <>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        {data.isDemo && <DemoChip />}
                        <EstimateChip label='All costs and margins are estimates' />
                    </Box>
                    <FixtureNotice version={data.catalogVersion} notice={data.catalogNotice} />
                    {!data.hasMarketPrices && (
                        <Alert severity='warning' variant='outlined'>
                            No market source is registered, so auction prices are unknown. Costs can still use fixture-catalog vendor purchase prices and the synthetic opportunity cost of owned stock. Output vendor floors are shown separately.
                        </Alert>
                    )}
                    <Panel title='Craft or buy' aside={<Chip size='small' variant='outlined' label={`Market: ${data.marketKey}`} />}>
                        <RecipesTable recipes={data.recipes} selectedId={selectedId} onSelect={setSelectedId} />
                        <Typography variant='caption' color='text.secondary'>Select a recipe for its reagents, who can craft it and a production plan. Margins leave out auction fees and unsold items.</Typography>
                    </Panel>
                    {selected && (
                        <Panel title={selected.recipeName} aside={<Chip size='small' variant='outlined' label={`Makes ${selected.outputQuantity} × ${selected.outputName}`} />}>
                            <RecipeDetail recipe={selected} />
                            <Typography variant='h3' component='h3' sx={{ fontSize: 16, mt: 1 }}>Production plan</Typography>
                            <ProductionPlanner key={selected.recipeId} workspaceId={workspaceId} recipeId={selected.recipeId} recipeName={selected.recipeName} marketKey={marketKey} producers={selected.producers} revision={revision} />
                        </Panel>
                    )}
                    {data.cooldownGroups.length > 0 && (
                        <Panel title='Shared cooldowns'>
                            <CooldownChoices groups={data.cooldownGroups} />
                        </Panel>
                    )}
                    <Panel title='Vendor, auction or disenchant'>
                        {data.disposals.length > 0
                            ? <DisposalTable disposals={data.disposals} />
                            : <Typography color='text.secondary'>No owned item is in the fixture catalog as something to sell or disenchant.</Typography>}
                        <Typography variant='caption' color='text.secondary'>A disenchant value is an expectation over many items, from fixture rates. Where the rates or a price are unknown, no value is given.</Typography>
                    </Panel>
                    <NoteList title='Assumptions' notes={data.assumptions} />
                </>
            )}
        </QueryState>
    );
};

export const WorkshopPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Workshop</Typography>
            {selected ? (
                <>
                    <SavedPlansPanel key={`saved:${selected.id}`} workspaceId={selected.id} />
                    <WorkshopView key={String(selected.id)} workspaceId={selected.id} />
                </>
            ) : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace yet.'}</Typography>}
        </Box>
    );
};
