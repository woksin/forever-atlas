// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { MarkRecipeKnown } from './MarkKnown';
import { RecipeTableViewModel } from './RecipeTableViewModel';
import { MatrixRecipe } from '../../Matrix/Overview/Overview';
import { Money, percent } from '../../../Design/Planning';
import { ProfessionsTable } from '../../ProfessionsTable';
import { RecipeSources } from '../../Specializations/Sources/RecipeSources';
import { specializationsText } from '../../Specializations/specializationsText';

const swatches: Record<string, string> = { orange: '#e8833a', yellow: '#d9b400', green: '#3f9b4b', grey: '#8a8f98' };

/** Skill-up colour as text with a swatch, so it does not rely on colour alone. */
export const SkillColorChip = ({ color }: { color: string }) => {
    const { recipes: text } = useTranslation(professionsText);
    const colorLabels: Record<string, string> = text.colors;
    return (
        <Tag
            severity='secondary'
            value={colorLabels[color] ?? color}
            icon={swatches[color] ? <span className='professions-swatch' style={{ backgroundColor: swatches[color] }} /> : undefined}
        />
    );
};

/** Catalog recipes of one character's profession: skill-up colour, assumed chance, thresholds and whether it is known. */
const RecipeRow = ({ workspaceId, recipe, busy, onMark, showSources, onToggleSources }: { workspaceId: Guid; recipe: MatrixRecipe; busy: boolean; onMark: () => void; showSources: boolean; onToggleSources: () => void }) => {
    const { aria, recipes: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const { sources } = useTranslation(specializationsText);
    const sourcesId = useId();
    const observed = recipe.catalogSource === 'observed';
    return (
        <>
            <tr>
                <td>
                    {recipe.recipeName} <Tag severity='secondary' value={observed ? text.observed : text.synthetic} />
                    <div>
                        <Button size='small' variant='ghost' aria-expanded={showSources} aria-controls={showSources ? sourcesId : undefined} onClick={onToggleSources}>
                            {showSources ? sources.hide : sources.show}
                        </Button>
                    </div>
                </td>
                <td>{recipe.isKnown ? <Tag severity='success' value={text.known} /> : <Tag severity='secondary' value={observed ? text.notObserved : text.notKnown} />}</td>
                <td>
                    <SkillColorChip color={recipe.color} />
                    {recipe.observedAt && <> · {format.dateTime(recipe.observedAt)}</>}
                </td>
                <td>{observed || recipe.color === 'unavailable' ? '—' : percent(recipe.skillUpChance, format.locale)}</td>
                <td>{observed ? '—' : recipe.requiredSkill}</td>
                <td>{observed ? '—' : `${recipe.yellowAt} / ${recipe.greenAt} / ${recipe.greyAt}`}</td>
                <td><Money copper={recipe.trainingCostCopper} /></td>
                <td>{observed && recipe.cooldownGroup ? text.perRecipe : recipe.cooldownGroup ?? '—'}</td>
                <td>{!recipe.isKnown && !observed && <Button size='small' variant='ghost' aria-label={format.fill(aria.markKnown, { recipe: recipe.recipeName })} onClick={onMark} disabled={busy}>{text.markAsKnown}</Button>}</td>
            </tr>
            {showSources && (
                <tr id={sourcesId}>
                    <td colSpan={9}>
                        <RecipeSources workspaceId={workspaceId} professionKey={recipe.professionKey} recipeId={recipe.recipeId} observed={observed} />
                    </td>
                </tr>
            )}
        </>
    );
};

export const RecipeTable = withViewModel<RecipeTableViewModel, { workspaceId: Guid; recipes: MatrixRecipe[] }>(RecipeTableViewModel, ({ viewModel: table, props: { workspaceId, recipes } }) => {
    const { recipes: text } = useTranslation(professionsText);
    const [command] = MarkRecipeKnown.use();
    const { busy, errors } = table.feedback;

    return (
        <div className='professions-stack'>
            <ProfessionsTable label={text.label}>
                <thead>
                    <tr>
                        {[text.headings.recipe, text.headings.status, text.headings.skillUp, text.headings.chance, text.headings.learnAt, text.headings.thresholds, text.headings.trainingCost, text.headings.cooldown, ''].map((heading, index) => <th key={index} scope='col'>{heading}</th>)}
                    </tr>
                </thead>
                <tbody>
                    {recipes.map(recipe => (
                        <RecipeRow key={recipe.recipeId} workspaceId={workspaceId} recipe={recipe} busy={busy} onMark={() => { table.mark(command, recipe, text.markFailed); }}
                            showSources={table.sourceRecipeId === recipe.recipeId} onToggleSources={() => table.toggleSources(recipe.recipeId)} />
                    ))}
                </tbody>
            </ProfessionsTable>
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </div>
    );
});
