// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, FormControl, FormControlLabel, FormLabel, Radio, RadioGroup, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { MatrixProfession, MatrixRecipe } from '../../Matrix/Overview/Overview';
import { RecipeBandsForCharacter } from '../../Recipes/Bands/Bands';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { specializationsText } from '../specializationsText';

type DropTarget = 'profession' | 'specialization';

const catalogKey = (key: string) => {
    const normalized = key.trim().toLowerCase();
    return /^legacy:(alchemy|enchanting|leatherworking|tailoring)$/.test(normalized) ? normalized.slice(7) : normalized;
};

const Review = ({ workspaceId, characterId, profession, recipes, onClose }: { workspaceId: Guid; characterId: Guid; profession: MatrixProfession; recipes: MatrixRecipe[]; onClose: () => void }) => {
    const { review: text } = useTranslation(specializationsText);
    const format = useMessageFormat();
    const [target, setTarget] = useState<DropTarget>('profession');
    const [acknowledged, setAcknowledged] = useState(false);
    const [confirm] = useConfirmationDialog();
    const [bands] = RecipeBandsForCharacter.use({ workspaceId, characterId });
    const scan = bands.hasData ? bands.data[0]?.scans.find(row => catalogKey(row.professionKey) === profession.professionKey) : undefined;
    const knownNames = [...new Set(recipes.filter(recipe => recipe.isKnown).map(recipe => recipe.recipeName))];
    const acknowledge = async () => {
        const answer = await confirm(text.title, `${text.caution} ${text.investment}`, DialogButtons.YesNo);
        if (answer === DialogResult.Yes) setAcknowledged(true);
    };

    return (
        <Stack spacing={1}>
            <Typography variant='h3'>{text.title}</Typography>
            <FormControl>
                <FormLabel>{text.scope}</FormLabel>
                <RadioGroup value={target} aria-label={text.scope} onChange={(_, value) => { setTarget(value === 'specialization' ? 'specialization' : 'profession'); setAcknowledged(false); }}>
                    <FormControlLabel value='profession' control={<Radio />} label={text.profession} />
                    <FormControlLabel value='specialization' control={<Radio />} label={text.specialization} />
                </RadioGroup>
            </FormControl>
            <Alert severity='warning'>{text.caution} {text.investment}</Alert>
            {profession.isSkillKnown && <Typography variant='body2'>{format.fill(text.skill, { skill: profession.skill })}</Typography>}
            <QueryState isPerforming={bands.isPerforming} hasData={bands.hasData} isAuthorized={bands.isAuthorized} isSuccess={bands.isSuccess}>
                <Typography variant='body2'>{scan ? format.fill(text.band, { date: format.dateTime(scan.observedAt), skill: scan.skill }) : text.unknownBand}</Typography>
            </QueryState>
            {knownNames.length > 0 ? (
                <Box component='details'>
                    <Typography component='summary' variant='body2'>{text.recipes}</Typography>
                    <Box component='ul' sx={{ maxHeight: 160, overflow: 'auto' }}>
                        {knownNames.map(name => <li key={name}>{name}</li>)}
                    </Box>
                </Box>
            ) : <Typography variant='body2'>{text.noRecipes}</Typography>}
            {acknowledged && <Alert severity='info'>{target === 'profession' ? text.professionAdvice : text.specializationAdvice} {text.nothingChanged}</Alert>}
            <Stack direction='row' spacing={1} sx={{ flexWrap: 'wrap' }}>
                {!acknowledged && <Button variant='outlined' onClick={() => { void acknowledge(); }}>{text.confirm}</Button>}
                <Button onClick={onClose}>{text.close}</Button>
            </Stack>
        </Stack>
    );
};

export const UnlearnReview = ({ workspaceId, characterId, profession, recipes }: { workspaceId: Guid; characterId: Guid; profession: MatrixProfession; recipes: MatrixRecipe[] }) => {
    const { review: text } = useTranslation(specializationsText);
    const [open, setOpen] = useState(false);
    return open ? <Review workspaceId={workspaceId} characterId={characterId} profession={profession} recipes={recipes} onClose={() => setOpen(false)} />
        : <Box><Button variant='outlined' onClick={() => setOpen(true)}>{text.open}</Button></Box>;
};
