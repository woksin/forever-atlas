// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useNow } from '../../../Agenda/useNow';
import { AtlasLink } from '../../../Design/AtlasLink';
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
import '../../workshop.css';

const Crafter = ({ character, now }: { character: CraftingCharacter; now: Date }) => {
    const text = useTranslation(craftersText);
    const format = useMessageFormat();
    const age = (date: Date | string) => formatRelative(date, now, format.locale);
    const rank = character.skill == null ? text.skillUnknown : character.maxSkill == null
        ? format.fill(text.rank, { skill: character.skill }) : format.fill(text.maxRank, { skill: character.skill, max: character.maxSkill });
    const knowledge = text.recipe[character.knowledge as keyof typeof text.recipe] ?? text.recipe.notRead;
    const cooldown = character.readyAt && new Date(character.readyAt).getTime() <= now.getTime() ? 'ready' : character.cooldown;
    return <li className='workshop-text'>
        <strong>{character.name}</strong> · {knowledge} · {rank}
        {character.skillAt && ` (${format.fill(character.skillSource === 'manual' ? text.manual : text.observed, { age: age(character.skillAt) })})`}
        {character.recipeAt && ` · ${format.fill(text.lastRecipe, { age: age(character.recipeAt) })}`}
        {character.knowledge === 'known' && !character.canPlan && character.requiredSkill != null && ` · ${format.fill(text.required, { skill: character.requiredSkill })}`}
        {character.knowledge === 'known' && ` · ${cooldown === 'waiting' && character.readyAt
            ? format.fill(text.cooldown.waiting, { time: format.instant(character.readyAt) })
            : (text.cooldown[cooldown as keyof typeof text.cooldown] ?? text.cooldown.unknown)}`}
    </li>;
};

const RecipeAnswer = ({ recipe, names, now }: { recipe: CraftingRecipe; names: ReturnType<typeof useItemNames>; now: Date }) => {
    const text = useTranslation(craftersText);
    const stockLabels = useTranslation(stockText);
    const format = useMessageFormat();
    return <div>
        <h3 className='workshop-heading'>{recipe.name}</h3>
        <span className='workshop-text workshop-text--caption'>{recipe.professionKey} · {recipe.isObserved ? text.observedRecipe : text.fixture}</span>
        {recipe.characters.length === 0 ? <p className='workshop-text'>{text.noCharacters}</p> :
            <ul className='workshop-list workshop-list--bulleted'>
                {recipe.characters.map(character => <Crafter key={String(character.characterId)} character={character} now={now} />)}
            </ul>}
        <p className='workshop-subheading'>{text.reagents}</p>
        {!recipe.hasKnownReagents ? <p className='workshop-text'>{text.partial}</p> :
            recipe.reagents.length === 0 && <p className='workshop-text'>{text.none}</p>}
        {recipe.reagents.map(({ itemId, name, required, stock, mailRoutes }) => <div key={itemId} className='workshop-block'>
            <p className='workshop-text'><ItemLabel itemId={itemId} names={names} fallback={name ?? undefined} /> · {format.fill(text.needed, { quantity: required })}</p>
            <p className='workshop-text'>{format.fill(text.stock, {
                held: stock.position.observedHeld ?? text.unknown,
                claimed: stock.position.countedClaims, free: freeLabel(stock.position, stockLabels, format),
            })}</p>
            <details>
                <summary>{text.holdings}</summary>
                <HoldingList holdings={stock.holdings} />
                <ClaimList claims={stock.claims} />
                {mailRoutes.length === 0 ? <p className='workshop-text'>{text.noRoute}</p> :
                    mailRoutes.map((route, index) => <p className='workshop-text' key={index}>
                        {format.fill(text.route, { from: route.from, to: route.to, quantity: route.observedUnbound })}
                    </p>)}
            </details>
        </div>)}
    </div>;
};

type CraftingRequest = { workspaceId: Guid; revision?: string } & ({ itemId: number; recipeId?: never } | { recipeId: number; itemId?: never });

export const WhoCanCraftPanel = ({ workspaceId, itemId, recipeId, revision = '' }: CraftingRequest) => {
    const text = useTranslation(craftersText);
    const names = useItemNames(workspaceId);
    const now = useNow();
    const [result, refresh] = WhoCanCraft.use({ workspaceId, itemId, recipeId });
    useRefreshOn(revision, () => { refresh({ workspaceId, itemId, recipeId }); });
    const answer = result.isReady && result.hasData ? result.data : undefined;
    const mail = `/inventory?${new URLSearchParams({ workspace: String(workspaceId), tab: 'routing' })}`;
    return <Panel title={text.title}>
        <QueryState {...result} hasData={result.hasData}>
            {answer?.isDemo && <span className='workshop-text workshop-text--caption'>{text.sample}</span>}
            {answer?.recipes.length === 0 && <p className='workshop-text workshop-text--secondary'>{text.noRecipe}</p>}
            {answer?.recipes.map(recipe => <RecipeAnswer key={recipe.recipeId} recipe={recipe} names={names} now={now} />)}
            {answer?.recipes.some(recipe => recipe.reagents.length > 0) && <AtlasLink to={mail}>{text.mailPlanner}</AtlasLink>}
        </QueryState>
    </Panel>;
};

export const ItemCrafters = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const { revision } = useAccountRevision(workspaceId);
    const recipes = useRecipeRevision(workspaceId);
    return <WhoCanCraftPanel workspaceId={workspaceId} itemId={itemId} revision={`${revision}|${recipes}`} />;
};
