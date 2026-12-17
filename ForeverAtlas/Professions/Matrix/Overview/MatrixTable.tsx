// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, observedLabel } from '../../../Design/Planning';
import { professionsText } from '../../professionsText';
import { ProfessionsTable } from '../../ProfessionsTable';
import { type SkillPace, SkillPaceForWorkspace } from '../../Pace/SkillPace';
import { SkillPaceLine } from '../../Pace/SkillPaceLine';
import type { MatrixCharacter, MatrixProfession, ProfessionMatrix } from './Overview';

export interface Selection {
    characterId: string;
    professionKey: string;
}

const ProfessionCell = ({ profession, pace, isSelected, onSelect }: {
    profession?: MatrixProfession; pace?: SkillPace | null; isSelected: boolean; onSelect: () => void;
}) => {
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
            {pace !== undefined && <span className='professions-text professions-text--caption professions-text--secondary'>
                <SkillPaceLine character={pace ?? undefined} professionKey={profession.professionKey} />
            </span>}
        </td>
    );
};

export const MatrixTable = ({ matrix, workspaceId, selection, onSelect }: {
    matrix: ProfessionMatrix; workspaceId: Guid; selection?: Selection; onSelect: (selection: Selection) => void;
}) => {
    const [pace] = SkillPaceForWorkspace.use({ workspaceId });
    const paces = pace.isReady && pace.hasData ? new Map(pace.data.map(row => [row.characterId.toString(), row])) : undefined;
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
                                pace={paces ? paces.get(character.characterId.toString()) ?? null : undefined}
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
