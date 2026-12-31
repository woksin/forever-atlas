// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Tabs } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { professionsText } from './professionsText';
import { MatrixForWorkspace } from './Matrix/Overview/Overview';
import { ManualProfessionForm } from './Matrix/ManualEntry/ManualProfessionForm';
import { ProfessionCoverage } from './Matrix/Coverage';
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
import { DemoChip, FixtureNotice, Panel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useRefreshOn } from '../Design/useRefreshOn';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { MatrixTable, type Selection } from './Matrix/Overview/MatrixTable';
import { paceByCharacter, ProfessionSkillChart } from './Pace/ProfessionSkillChart';
import { SkillPaceForWorkspace } from './Pace/SkillPace';
import { useProductionPlanNote } from '../Workshop/Production/useProductionPlanNote';
import './professionsLayout.css';

// Offered in the manual form so a secondary profession no importer reported can still be recorded.
const secondaryProfessionKeys = ['cooking', 'first aid', 'fishing'];

const ProfessionsView = ({ workspaceId }: { workspaceId: Guid }) => {
    const { page: text } = useTranslation(professionsText);
    const planNote = useProductionPlanNote();
    const [matrix, refresh] = MatrixForWorkspace.use({ workspaceId });
    const [pace] = SkillPaceForWorkspace.use({ workspaceId });
    const paces = paceByCharacter(pace);
    const { revision } = useAccountRevision(workspaceId);
    const recipeRevision = useRecipeRevision(workspaceId);
    const format = useMessageFormat();
    const [selection, setSelection] = useState<Selection>();
    const characters = useCharacterNames(workspaceId.toString());
    const filter = useCharacterFilter(characters);

    // Manual records and imports arrive live; the matrix is computed, so it is asked for again when either changes.
    useRefreshOn(`${revision}|${recipeRevision}`, () => { refresh({ workspaceId }); });

    const data = matrix.isReady && matrix.hasData ? matrix.data : undefined;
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
        <QueryState isReady={matrix.isReady} isPerforming={matrix.isPerforming} hasData={matrix.hasData} isAuthorized={matrix.isAuthorized} isSuccess={matrix.isSuccess}>
            {data && data.characters.length === 0 && <NoHoldingsYet what='are no professions' />}
            {data && !(data.characters.length === 0) && (
                <div className='professions-section'>
                    <div className='professions-row'>
                        {data.isDemo && <DemoChip />}
                        <p className='professions-text professions-text--body professions-text--secondary'>{text.unknownNote}</p>
                    </div>
                    <FixtureNotice version={data.catalogVersion} notice={data.catalogNotice && planNote(data.catalogNotice)} />
                    <CharacterFilterSelect characters={characters} filter={filter} />
                    <Panel title={text.matrixTitle}>
                        <MatrixTable matrix={{ ...data, characters: shownCharacters }} paces={paces} selection={selection} onSelect={setSelection} />
                        <span className='professions-text professions-text--caption professions-text--secondary'>{text.matrixHint}</span>
                    </Panel>
                    <ProfessionSkillChart key={workspaceId.toString()} character={shownCharacters[0]} pace={pace} readings={paces} />
                    {selection && (
                        <Panel title={format.fill(text.recipesTitle, { character: selectedName ?? text.unknownCharacter, profession: selection.professionKey })}>
                            {selectedCharacter && selectedProfession && (
                                <div key={`${workspaceId}:${selection.characterId}:${selection.professionKey}`} className='professions-grid'>
                                    <SpecializationNote workspaceId={workspaceId} characterId={selectedCharacter.characterId} professionKey={selection.professionKey} />
                                    <UnlearnReview workspaceId={workspaceId} characterId={selectedCharacter.characterId} profession={selectedProfession} recipes={selectedRecipes} />
                                </div>
                            )}
                            <div role='alert'><Message severity='info' text={data.chanceModel} live={false} /></div>
                            {selectedRecipes.length > 0
                                ? <RecipeTable key={`${workspaceId}:${selection.characterId}:${selection.professionKey}`} workspaceId={workspaceId} recipes={selectedRecipes} />
                                : <p className='professions-text professions-text--secondary'>{text.noRecipes}</p>}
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
                        <p className='professions-text professions-text--body professions-text--secondary'>{text.manualHint}</p>
                        <ManualProfessionForm characters={data.characters} professionKeys={[...new Set([...data.professionKeys, ...secondaryProfessionKeys])]} />
                    </Panel>
                </div>
            )}
        </QueryState>
    );
};

export const ProfessionsPage = () => {
    const { page: text } = useTranslation(professionsText);
    const { selected, isLoading } = useSelectedWorkspace();
    const [params, setParams] = useSearchParams();
    const tab = params.get('tab') === 'coverage' ? 'coverage' : 'skills';
    const open = (value: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        next.set('tab', value);
        return next;
    });
    return (
        <section className='professions-section'>
            <h1 className='professions-title'>{text.title}</h1>
            {selected ? (
                <Tabs value={tab} onChange={open} aria-label={text.sections} tabs={[
                    { id: 'skills', label: text.skillsTab, content: tab === 'skills' ? <ProfessionsView key={selected.id.toString()} workspaceId={selected.id} /> : null },
                    { id: 'coverage', label: text.coverageTab, content: tab === 'coverage' ? <ProfessionCoverage key={selected.id.toString()} workspaceId={selected.id} /> : null },
                ]} />
            ) : <p className='professions-text professions-text--secondary'>{isLoading ? text.loading : text.noWorkspace}</p>}
        </section>
    );
};
