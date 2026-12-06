// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { MarkRecipeKnown } from './MarkKnown';
import { MatrixRecipe } from '../../Matrix/Overview/Overview';
import { Money, percent } from '../../../Design/Planning';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { scrollTableSx } from '../../../Design/responsive';
import { RecipeSources } from '../../Specializations/Sources/RecipeSources';
import { specializationsText } from '../../Specializations/specializationsText';

const swatches: Record<string, string> = { orange: '#e8833a', yellow: '#d9b400', green: '#3f9b4b', grey: '#8a8f98' };

/** Skill-up colour as text with a swatch, so it does not rely on colour alone. */
export const SkillColorChip = ({ color }: { color: string }) => {
    const { recipes: text } = useTranslation(professionsText);
    const colorLabels: Record<string, string> = text.colors;
    return (
        <Chip
            size='small'
            variant='outlined'
            label={colorLabels[color] ?? color}
            icon={swatches[color] ? <Box component='span' sx={{ width: 10, height: 10, borderRadius: '50%', bgcolor: swatches[color], ml: 1 }} /> : undefined}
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
            <TableRow>
                <TableCell>
                    {recipe.recipeName} <Chip size='small' variant='outlined' label={observed ? text.observed : text.synthetic} />
                    <Box>
                        <Button size='small' aria-expanded={showSources} aria-controls={showSources ? sourcesId : undefined} onClick={onToggleSources}>
                            {showSources ? sources.hide : sources.show}
                        </Button>
                    </Box>
                </TableCell>
                <TableCell>{recipe.isKnown ? <Chip size='small' color='success' label={text.known} /> : <Chip size='small' variant='outlined' label={observed ? text.notObserved : text.notKnown} />}</TableCell>
                <TableCell>
                    <SkillColorChip color={recipe.color} />
                    {recipe.observedAt && <> · {format.dateTime(recipe.observedAt)}</>}
                </TableCell>
                <TableCell>{observed || recipe.color === 'unavailable' ? '—' : percent(recipe.skillUpChance, format.locale)}</TableCell>
                <TableCell>{observed ? '—' : recipe.requiredSkill}</TableCell>
                <TableCell>{observed ? '—' : `${recipe.yellowAt} / ${recipe.greenAt} / ${recipe.greyAt}`}</TableCell>
                <TableCell><Money copper={recipe.trainingCostCopper} /></TableCell>
                <TableCell>{observed && recipe.cooldownGroup ? text.perRecipe : recipe.cooldownGroup ?? '—'}</TableCell>
                <TableCell>{!recipe.isKnown && !observed && <Button size='small' aria-label={format.fill(aria.markKnown, { recipe: recipe.recipeName })} onClick={onMark} disabled={busy}>{text.markAsKnown}</Button>}</TableCell>
            </TableRow>
            {showSources && (
                <TableRow id={sourcesId}>
                    <TableCell colSpan={9}>
                        <RecipeSources workspaceId={workspaceId} professionKey={recipe.professionKey} recipeId={recipe.recipeId} observed={observed} />
                    </TableCell>
                </TableRow>
            )}
        </>
    );
};

export const RecipeTable = ({ workspaceId, recipes }: { workspaceId: Guid; recipes: MatrixRecipe[] }) => {
    const { recipes: text } = useTranslation(professionsText);
    const [command] = MarkRecipeKnown.use();
    const [sourceRecipeId, setSourceRecipeId] = useState<number>();
    const { busy, errors, run } = useCommandRunner(text.markFailed);

    const mark = (recipe: MatrixRecipe) => run(() => {
        command.characterId = recipe.characterId;
        command.recipeId = recipe.recipeId;
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.label} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {[text.headings.recipe, text.headings.status, text.headings.skillUp, text.headings.chance, text.headings.learnAt, text.headings.thresholds, text.headings.trainingCost, text.headings.cooldown, ''].map((heading, index) => <TableCell key={index}>{heading}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {recipes.map(recipe => (
                            <RecipeRow key={recipe.recipeId} workspaceId={workspaceId} recipe={recipe} busy={busy} onMark={() => { mark(recipe); }}
                                showSources={sourceRecipeId === recipe.recipeId} onToggleSources={() => setSourceRecipeId(current => current === recipe.recipeId ? undefined : recipe.recipeId)} />
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
