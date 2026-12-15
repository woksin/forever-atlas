// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Tabs } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { professionsText } from './professionsText';
import { MatrixCharacter, MatrixForWorkspace, MatrixProfession, ProfessionMatrix } from './Matrix/Overview/Overview';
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
import { CompletenessChip } from '../Design/CompletenessChip';
import { DemoChip, FixtureNotice, KnowledgeChip, Panel, observedLabel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useRefreshOn } from '../Design/useRefreshOn';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { ProfessionsTable } from './ProfessionsTable';
import './professionsLayout.css';

// Offered in the manual form so a secondary profession no importer reported can still be recorded.
const secondaryProfessionKeys = ['cooking', 'first aid', 'fishing'];

interface Selection {
    characterId: string;
    professionKey: string;
}

const ProfessionCell = ({ profession, isSelected, onSelect }: { profession?: MatrixProfession; isSelected: boolean; onSelect: () => void }) => {
    const { common, page: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    if (!profession) return <td><p className='professions-text professions-text--body professions-text--secondary'>{common.unknown}</p></td>;
    return (
        <td className={isSelected ? 'professions-table-cell--selected' : undefined}>
            <button type='button' className='professions-cell-button' onClick={onSelect} aria-current={isSelected ? 'true' : undefined}>
                <span className='professions-text professions-text--body professions-text--block'>{format.fill(common.level, { skill: profession.isSkillKnown ? profession.skill : common.unknown, max: profession.maxSkill ?? common.unknownMax })}</span>
                <span className='professions-chips professions-chips--spaced'>
                    <Tag severity='secondary' value={profession.source === 'manual' ? common.manualEntry : common.imported} />
                    <KnowledgeChip knowledge={profession.knowledge} />
                </span>
                <span className='professions-text professions-text--caption professions-text--secondary professions-text--block'>{format.fill(text.catalogRecipesKnown, { known: profession.knownRecipeCount, total: profession.catalogRecipeCount, observed: observedLabel(profession.recordedAt, format.locale).toLowerCase() })}</span>
            </button>
        </td>
    );
};

const MatrixTable = ({ matrix, selection, onSelect }: { matrix: ProfessionMatrix; selection?: Selection; onSelect: (selection: Selection) => void }) => {
    const { common, page: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    return (
        <ProfessionsTable label={text.matrixLabel}>
            <thead>
                <tr>
                    <th scope='col'>{common.character}</th>
                    <th scope='col'>{common.importedProfessions}</th>
                    {matrix.professionKeys.map(key => <th key={key} scope='col' className='professions-table-cell--capitalize'>{key}</th>)}
                </tr>
            </thead>
            <tbody>
                {matrix.characters.map((character: MatrixCharacter) => (
                    <tr key={character.characterId.toString()}>
                        <th scope='row'>{character.characterName}</th>
                        <td>
                            <CompletenessChip completeness={character.importCompleteness} />
                            <span className='professions-text professions-text--caption professions-text--secondary professions-text--block'>{observedLabel(character.importObservedAt, format.locale)}</span>
                        </td>
                        {matrix.professionKeys.map(key => (
                            <ProfessionCell
                                key={key}
                                profession={character.professions.find(profession => profession.professionKey === key)}
                                isSelected={selection?.characterId === character.characterId.toString() && selection.professionKey === key}
                                onSelect={() => onSelect({ characterId: character.characterId.toString(), professionKey: key })}
                            />
                        ))}
                    </tr>
                ))}
            </tbody>
        </ProfessionsTable>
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
                <>
                    <div className='professions-row'>
                        {data.isDemo && <DemoChip />}
                        <p className='professions-text professions-text--body professions-text--secondary'>{text.unknownNote}</p>
                    </div>
                    <FixtureNotice version={data.catalogVersion} notice={data.catalogNotice} />
                    <CharacterFilterSelect characters={characters} filter={filter} />
                    <Panel title={text.matrixTitle}>
                        <MatrixTable matrix={{ ...data, characters: shownCharacters }} selection={selection} onSelect={setSelection} />
                        <span className='professions-text professions-text--caption professions-text--secondary'>{text.matrixHint}</span>
                    </Panel>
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
                </>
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
