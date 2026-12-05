// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { MarkRecipeKnown } from './MarkKnown';
import { MatrixRecipe } from '../../Matrix/Overview/Overview';
import { Money, percent } from '../../../Design/Planning';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { scrollTableSx } from '../../../Design/responsive';

const colorLabels: Record<string, string> = {
    orange: 'Orange',
    yellow: 'Yellow',
    green: 'Green',
    grey: 'Grey',
    unknown: 'Unknown',
    unavailable: 'Skill too low',
};

const swatches: Record<string, string> = { orange: '#e8833a', yellow: '#d9b400', green: '#3f9b4b', grey: '#8a8f98' };

/** Skill-up colour as text with a swatch, so it does not rely on colour alone. */
export const SkillColorChip = ({ color }: { color: string }) => (
    <Chip
        size='small'
        variant='outlined'
        label={colorLabels[color] ?? color}
        icon={swatches[color] ? <Box component='span' sx={{ width: 10, height: 10, borderRadius: '50%', bgcolor: swatches[color], ml: 1 }} /> : undefined}
    />
);

/** Catalog recipes of one character's profession: skill-up colour, assumed chance, thresholds and whether it is known. */
const RecipeRow = ({ recipe, busy, onMark }: { recipe: MatrixRecipe; busy: boolean; onMark: () => void }) => {
    const { aria } = useTranslation(professionsText);
    const format = useMessageFormat();
    const observed = recipe.catalogSource === 'observed';
    return (
        <TableRow>
            <TableCell>
                {recipe.recipeName} <Chip size='small' variant='outlined' label={observed ? 'Observed' : 'Synthetic'} />
            </TableCell>
            <TableCell>{recipe.isKnown ? <Chip size='small' color='success' label='Known' /> : <Chip size='small' variant='outlined' label={observed ? 'Not observed' : 'Not known'} />}</TableCell>
            <TableCell>
                <SkillColorChip color={recipe.color} />
                {recipe.observedAt && <> · {new Date(recipe.observedAt).toLocaleString()}</>}
            </TableCell>
            <TableCell>{observed || recipe.color === 'unavailable' ? '—' : percent(recipe.skillUpChance)}</TableCell>
            <TableCell>{observed ? '—' : recipe.requiredSkill}</TableCell>
            <TableCell>{observed ? '—' : `${recipe.yellowAt} / ${recipe.greenAt} / ${recipe.greyAt}`}</TableCell>
            <TableCell><Money copper={recipe.trainingCostCopper} /></TableCell>
            <TableCell>{observed && recipe.cooldownGroup ? 'Per recipe' : recipe.cooldownGroup ?? '—'}</TableCell>
            <TableCell>{!recipe.isKnown && !observed && <Button size='small' aria-label={format.fill(aria.markKnown, { recipe: recipe.recipeName })} onClick={onMark} disabled={busy}>Mark as known</Button>}</TableCell>
        </TableRow>
    );
};

export const RecipeTable = ({ recipes }: { recipes: MatrixRecipe[] }) => {
    const [command] = MarkRecipeKnown.use();
    const { busy, errors, run } = useCommandRunner('The recipe could not be marked as known.');

    const mark = (recipe: MatrixRecipe) => run(() => {
        command.characterId = recipe.characterId;
        command.recipeId = recipe.recipeId;
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Recipes' sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {['Recipe', 'Status', 'Skill-up', 'Assumed chance', 'Learn at', 'Yellow / green / grey at', 'Training cost', 'Cooldown', ''].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {recipes.map(recipe => <RecipeRow key={recipe.recipeId} recipe={recipe} busy={busy} onMark={() => { mark(recipe); }} />)}
                    </TableBody>
                </Table>
            </TableContainer>
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
