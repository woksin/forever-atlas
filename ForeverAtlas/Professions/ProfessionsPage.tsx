// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, ButtonBase, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { professionsText } from './professionsText';
import { MatrixCharacter, MatrixForWorkspace, MatrixProfession, ProfessionMatrix } from './Matrix/Overview/Overview';
import { ManualProfessionForm } from './Matrix/ManualEntry/ManualProfessionForm';
import { SpecializationNote } from './Specializations/Recording/SpecializationNote';
import { UnlearnReview } from './Specializations/UnlearnReview/UnlearnReview';
import { RecipeTable } from './Recipes/MarkKnown/RecipeTable';
import { CooldownTable } from './Cooldowns/Record/CooldownTable';
import { SkillPathPlanner } from './SkillPath/Plan/SkillPathPlanner';
import { SecondarySkillsPanel } from './Secondary/Overview/SecondarySkillsPanel';
import { useRecipeRevision } from './Recipes/Observing/useRecipeRevision';
import { useAccountRevision } from '../Inventory/Holdings/useAccountRevision';
import { NoHoldingsYet } from '../Workshop/Demo/Load/NoHoldingsYet';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CompletenessChip } from '../Design/CompletenessChip';
import { DemoChip, FixtureNotice, KnowledgeChip, Panel, observedLabel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useRefreshOn } from '../Design/useRefreshOn';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { scrollTableSx } from '../Design/responsive';

// Offered in the manual form so a secondary profession no importer reported can still be recorded.
const secondaryProfessionKeys = ['cooking', 'first aid', 'fishing'];

interface Selection {
    characterId: string;
    professionKey: string;
}

const ProfessionCell = ({ profession, isSelected, onSelect }: { profession?: MatrixProfession; isSelected: boolean; onSelect: () => void }) => {
    const { common, page: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    if (!profession) return <TableCell><Typography variant='body2' color='text.secondary'>{common.unknown}</Typography></TableCell>;
    return (
        <TableCell sx={{ bgcolor: isSelected ? 'action.selected' : undefined }}>
            <ButtonBase onClick={onSelect} aria-current={isSelected ? 'true' : undefined} sx={{ display: 'block', width: '100%', textAlign: 'left', font: 'inherit' }}>
                <Typography variant='body2' component='span' display='block'>{format.fill(common.level, { skill: profession.isSkillKnown ? profession.skill : common.unknown, max: profession.maxSkill ?? common.unknownMax })}</Typography>
                <Box component='span' sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', my: 0.5 }}>
                    <Chip size='small' variant='outlined' label={profession.source === 'manual' ? common.manualEntry : common.imported} />
                    <KnowledgeChip knowledge={profession.knowledge} />
                </Box>
                <Typography variant='caption' component='span' display='block' color='text.secondary'>{format.fill(text.catalogRecipesKnown, { known: profession.knownRecipeCount, total: profession.catalogRecipeCount, observed: observedLabel(profession.recordedAt, format.locale).toLowerCase() })}</Typography>
            </ButtonBase>
        </TableCell>
    );
};

const MatrixTable = ({ matrix, selection, onSelect }: { matrix: ProfessionMatrix; selection?: Selection; onSelect: (selection: Selection) => void }) => {
    const { common, page: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    return (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={text.matrixLabel} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>{common.character}</TableCell>
                    <TableCell>{common.importedProfessions}</TableCell>
                    {matrix.professionKeys.map(key => <TableCell key={key} sx={{ textTransform: 'capitalize' }}>{key}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {matrix.characters.map((character: MatrixCharacter) => (
                    <TableRow key={character.characterId.toString()}>
                        <TableCell component='th' scope='row'>{character.characterName}</TableCell>
                        <TableCell>
                            <CompletenessChip completeness={character.importCompleteness} />
                            <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{observedLabel(character.importObservedAt, format.locale)}</Typography>
                        </TableCell>
                        {matrix.professionKeys.map(key => (
                            <ProfessionCell
                                key={key}
                                profession={character.professions.find(profession => profession.professionKey === key)}
                                isSelected={selection?.characterId === character.characterId.toString() && selection.professionKey === key}
                                onSelect={() => onSelect({ characterId: character.characterId.toString(), professionKey: key })}
                            />
                        ))}
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
    );
};

const ProfessionsView = ({ workspaceId }: { workspaceId: Guid }) => {
    const { page: text } = useTranslation(professionsText);
    const [matrix, refresh] = MatrixForWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const recipeRevision = useRecipeRevision(workspaceId);
    const format = useMessageFormat();
    const [selection, setSelection] = useState<Selection>();
    const characters = useCharacterNames(workspaceId.toString());
    const filter = useCharacterFilter(characters);

    // Manual records and imports arrive live; the matrix is computed, so it is asked for again when either changes.
    useRefreshOn(`${revision}|${recipeRevision}`, () => { refresh({ workspaceId }); });

    const data = matrix.hasData ? matrix.data : undefined;
    const ofCharacter = (characterId: { toString(): string }) => !filter.characterId || characterId.toString() === filter.characterId;
    const shownCharacters = (data?.characters ?? []).filter(character => ofCharacter(character.characterId));
    const shownCooldowns = (data?.cooldowns ?? []).filter(cooldown => ofCharacter(cooldown.characterId));
    const known = shownCharacters.flatMap(character => character.professions.filter(profession => profession.isSkillKnown).map(profession => ({
        characterId: character.characterId,
        characterName: character.characterName,
        professionKey: profession.professionKey,
        skill: profession.skill,
        maxSkill: profession.maxSkill,
    })));
    const selectedRecipes = selection
        ? (data?.recipes ?? []).filter(recipe => recipe.characterId.toString() === selection.characterId && recipe.professionKey === selection.professionKey)
        : [];
    const selectedCharacter = shownCharacters.find(character => character.characterId.toString() === selection?.characterId);
    const selectedName = data?.characters.find(character => character.characterId.toString() === selection?.characterId)?.characterName;
    const selectedProfession = selectedCharacter?.professions.find(profession => profession.professionKey === selection?.professionKey);

    return (
        <QueryState isPerforming={matrix.isPerforming} hasData={matrix.hasData} isAuthorized={matrix.isAuthorized} isSuccess={matrix.isSuccess}>
            {data && data.characters.length === 0 && <NoHoldingsYet what='are no professions' />}
            {data && !(data.characters.length === 0) && (
                <>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        {data.isDemo && <DemoChip />}
                        <Typography variant='body2' color='text.secondary'>{text.unknownNote}</Typography>
                    </Box>
                    <FixtureNotice version={data.catalogVersion} notice={data.catalogNotice} />
                    <CharacterFilterSelect characters={characters} filter={filter} />
                    <Panel title={text.matrixTitle}>
                        <MatrixTable matrix={{ ...data, characters: shownCharacters }} selection={selection} onSelect={setSelection} />
                        <Typography variant='caption' color='text.secondary'>{text.matrixHint}</Typography>
                    </Panel>
                    {selection && (
                        <Panel title={format.fill(text.recipesTitle, { character: selectedName ?? text.unknownCharacter, profession: selection.professionKey })}>
                            {selectedCharacter && selectedProfession && (
                                <Box key={`${workspaceId}:${selection.characterId}:${selection.professionKey}`} sx={{ display: 'grid', gap: 2 }}>
                                    <SpecializationNote workspaceId={workspaceId} characterId={selectedCharacter.characterId} professionKey={selection.professionKey} />
                                    <UnlearnReview workspaceId={workspaceId} characterId={selectedCharacter.characterId} profession={selectedProfession} recipes={selectedRecipes} />
                                </Box>
                            )}
                            <Alert severity='info' variant='outlined'>{data.chanceModel}</Alert>
                            {selectedRecipes.length > 0
                                ? <RecipeTable key={`${workspaceId}:${selection.characterId}:${selection.professionKey}`} workspaceId={workspaceId} recipes={selectedRecipes} />
                                : <Typography color='text.secondary'>{text.noRecipes}</Typography>}
                        </Panel>
                    )}
                    <SecondarySkillsPanel workspaceId={workspaceId} revision={`${revision}|${recipeRevision}`} characterId={filter.characterId} />
                    <Panel title={text.cooldownsTitle}>
                        <CooldownTable cooldowns={shownCooldowns} />
                    </Panel>
                    <Panel title={text.skillPathTitle}>
                        <SkillPathPlanner workspaceId={workspaceId} options={known} revision={revision} />
                    </Panel>
                    <Panel title={text.manualTitle}>
                        <Typography variant='body2' color='text.secondary'>{text.manualHint}</Typography>
                        <ManualProfessionForm characters={data.characters} professionKeys={[...new Set([...data.professionKeys, ...secondaryProfessionKeys])]} />
                    </Panel>
                </>
            )}
        </QueryState>
    );
};

export const ProfessionsPage = () => {
    const { page: text } = useTranslation(professionsText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            {selected ? <ProfessionsView key={selected.id.toString()} workspaceId={selected.id} /> : <Typography color='text.secondary'>{isLoading ? text.loading : text.noWorkspace}</Typography>}
        </Box>
    );
};
