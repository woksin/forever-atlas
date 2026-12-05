// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Link, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { useNow } from '../../../Agenda/useNow';
import { formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { useRecipeRevision } from '../../../Professions/Recipes/Observing/useRecipeRevision';
import { ItemLabel, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ClaimList, HoldingList, freeLabel } from '../../../Inventory/Stock/Claims/StockEvidence';
import { stockText } from '../../../Inventory/Stock/Claims/stockText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { WhoCanCraft, type CraftingCharacter, type CraftingRecipe } from './Crafters';
import { craftersText } from './craftersText';

const Crafter = ({ character, now }: { character: CraftingCharacter; now: Date }) => {
    const text = useTranslation(craftersText);
    const format = useMessageFormat();
    const age = (date: Date | string) => formatRelative(date, now, format.locale);
    const rank = character.skill == null ? text.skillUnknown : character.maxSkill == null
        ? format.fill(text.rank, { skill: character.skill }) : format.fill(text.maxRank, { skill: character.skill, max: character.maxSkill });
    const knowledge = text.recipe[character.knowledge as keyof typeof text.recipe] ?? text.recipe.notRead;
    const cooldown = character.readyAt && new Date(character.readyAt).getTime() <= now.getTime() ? 'ready' : character.cooldown;
    return <Typography component='li' variant='body2'>
        <strong>{character.name}</strong> · {knowledge} · {rank}
        {character.skillAt && ` (${format.fill(character.skillSource === 'manual' ? text.manual : text.observed, { age: age(character.skillAt) })})`}
        {character.recipeAt && ` · ${format.fill(text.lastRecipe, { age: age(character.recipeAt) })}`}
        {character.knowledge === 'known' && !character.canPlan && character.requiredSkill != null && ` · ${format.fill(text.required, { skill: character.requiredSkill })}`}
        {character.knowledge === 'known' && ` · ${cooldown === 'waiting' && character.readyAt
            ? format.fill(text.cooldown.waiting, { time: format.instant(character.readyAt) })
            : (text.cooldown[cooldown as keyof typeof text.cooldown] ?? text.cooldown.unknown)}`}
    </Typography>;
};

const RecipeAnswer = ({ recipe, names, now }: { recipe: CraftingRecipe; names: ReturnType<typeof useItemNames>; now: Date }) => {
    const text = useTranslation(craftersText);
    const stockLabels = useTranslation(stockText);
    const format = useMessageFormat();
    return <Box>
        <Typography variant='h6' component='h3'>{recipe.name}</Typography>
        <Typography variant='caption'>{recipe.professionKey} · {recipe.isObserved ? text.observedRecipe : text.fixture}</Typography>
        {recipe.characters.length === 0 ? <Typography variant='body2'>{text.noCharacters}</Typography> :
            <Box component='ul' sx={{ pl: 2.5, my: 1 }}>
                {recipe.characters.map(character => <Crafter key={String(character.characterId)} character={character} now={now} />)}
            </Box>}
        <Typography variant='subtitle2'>{text.reagents}</Typography>
        {!recipe.hasKnownReagents ? <Typography variant='body2'>{text.partial}</Typography> :
            recipe.reagents.length === 0 && <Typography variant='body2'>{text.none}</Typography>}
        {recipe.reagents.map(({ itemId, name, required, stock, mailRoutes }) => <Box key={itemId} sx={{ my: 1 }}>
            <Typography variant='body2'><ItemLabel itemId={itemId} names={names} fallback={name ?? undefined} /> · {format.fill(text.needed, { quantity: required })}</Typography>
            <Typography variant='body2'>{format.fill(text.stock, {
                held: stock.position.observedHeld ?? text.unknown,
                claimed: stock.position.countedClaims, free: freeLabel(stock.position, stockLabels, format),
            })}</Typography>
            <details>
                <summary>{text.holdings}</summary>
                <HoldingList holdings={stock.holdings} />
                <ClaimList claims={stock.claims} />
                {mailRoutes.length === 0 ? <Typography variant='body2'>{text.noRoute}</Typography> :
                    mailRoutes.map((route, index) => <Typography variant='body2' key={index}>
                        {format.fill(text.route, { from: route.from, to: route.to, quantity: route.observedUnbound })}
                    </Typography>)}
            </details>
        </Box>)}
    </Box>;
};

type CraftingRequest = { workspaceId: Guid; revision?: string } & ({ itemId: number; recipeId?: never } | { recipeId: number; itemId?: never });

export const WhoCanCraftPanel = ({ workspaceId, itemId, recipeId, revision = '' }: CraftingRequest) => {
    const text = useTranslation(craftersText);
    const names = useItemNames(workspaceId);
    const now = useNow();
    const [result, refresh] = WhoCanCraft.use({ workspaceId, itemId, recipeId });
    useRefreshOn(revision, () => { refresh({ workspaceId, itemId, recipeId }); });
    const answer = result.hasData ? result.data : undefined;
    const mail = `/inventory?${new URLSearchParams({ workspace: String(workspaceId), tab: 'routing' })}`;
    return <Panel title={text.title}>
        <QueryState {...result}>
            {answer?.isDemo && <Typography variant='caption'>{text.sample}</Typography>}
            {answer?.recipes.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noRecipe}</Typography>}
            {answer?.recipes.map(recipe => <RecipeAnswer key={recipe.recipeId} recipe={recipe} names={names} now={now} />)}
            {answer?.recipes.some(recipe => recipe.reagents.length > 0) && <Link component={RouterLink} to={mail}>{text.mailPlanner}</Link>}
        </QueryState>
    </Panel>;
};

export const ItemCrafters = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const { revision } = useAccountRevision(workspaceId);
    const recipes = useRecipeRevision(workspaceId);
    return <WhoCanCraftPanel workspaceId={workspaceId} itemId={itemId} revision={`${revision}|${recipes}`} />;
};
