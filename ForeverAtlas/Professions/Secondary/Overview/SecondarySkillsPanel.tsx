// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { useProfessionNote } from '../../useProfessionNote';
import { SecondaryCharacter, SecondarySkill, SecondarySkillsForWorkspace } from './Overview';
import { FoldedSection } from '../../../Design/FoldedSection';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, NoteList, Panel, observedLabel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { ProfessionsTable } from '../../ProfessionsTable';

const useLevel = () => {
    const { common } = useTranslation(professionsText);
    const format = useMessageFormat();
    return (skill: SecondarySkill) => format.fill(common.level, { skill: skill.skill ?? common.unknown, max: skill.maxSkill ?? common.unknownMax });
};

const WhoHasWhat = ({ characters, columns }: { characters: SecondaryCharacter[]; columns: { key: string; name: string; category: string }[] }) => {
    const { common, secondary: text } = useTranslation(professionsText);
    const level = useLevel();
    return (
        <ProfessionsTable label={text.whoHasWhatLabel} brief>
            <thead>
                <tr>
                    <th scope='col'>{common.character}</th>
                    <th scope='col'>{common.importedProfessions}</th>
                    {columns.map(column => <th key={column.key} scope='col'>{column.name}{column.category === 'class' ? common.classSkillSuffix : ''}</th>)}
                </tr>
            </thead>
            <tbody>
                {characters.map(character => (
                    <tr key={character.characterId.toString()}>
                        <th scope='row'>{character.characterName}</th>
                        <td><CompletenessChip completeness={character.importCompleteness} /></td>
                        {columns.map(column => {
                            const skill = character.skills.find(candidate => candidate.skillKey === column.key);
                            return (
                                <td key={column.key}>
                                    {skill
                                        ? <p className='professions-text professions-text--body'>{level(skill)}{skill.rank ? ` · ${skill.rank}` : ''}</p>
                                        : <p className='professions-text professions-text--body professions-text--secondary'>{common.unknown}</p>}
                                </td>
                            );
                        })}
                    </tr>
                ))}
            </tbody>
        </ProfessionsTable>
    );
};

const SkillRows = ({ skills }: { skills: SecondarySkill[] }) => {
    const { common, secondary: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const level = useLevel();
    const note = useProfessionNote();
    return (
        <ProfessionsTable label={text.ranksLabel} brief>
            <thead>
                <tr>
                    <th scope='col'>{text.headings.character}</th>
                    <th scope='col'>{text.headings.skill}</th>
                    <th scope='col'>{text.headings.levelMax}</th>
                    <th scope='col'>{text.headings.rank}</th>
                    <th scope='col'>{text.headings.nextStep}</th>
                    <th scope='col'>{text.headings.evidence}</th>
                </tr>
            </thead>
            <tbody>
                {skills.map(skill => (
                    <tr key={`${skill.characterId.toString()}:${skill.skillKey}`}>
                        <th scope='row'>{skill.characterName}</th>
                        <td>{skill.name}{skill.category === 'class' ? common.classSkillSuffix : ''}</td>
                        <td>{level(skill)}</td>
                        <td>{skill.rank ?? common.unknown}</td>
                        <td>
                            <p className='professions-text professions-text--body'>{note(skill.nextStep)}</p>
                            {skill.nearCap && <span className='professions-chips professions-chips--spaced'><Tag severity='warn' value={text.nearCap} /></span>}
                            {skill.nextRank && <span className='professions-text professions-text--caption professions-text--secondary professions-text--block'>{text.trainerUnknown}</span>}
                        </td>
                        <td>
                            <span className='professions-chips'>
                                <Tag severity='secondary' value={skill.source === 'manual' ? common.manualEntry : common.imported} />
                                <KnowledgeChip knowledge={skill.knowledge} />
                            </span>
                            <span className='professions-text professions-text--caption professions-text--secondary'>{format.fill(text.reportedAs, { observed: observedLabel(skill.recordedAt, format.locale), key: skill.reportedKey })}</span>
                        </td>
                    </tr>
                ))}
            </tbody>
        </ProfessionsTable>
    );
};

/**
 * Secondary professions and reported class skills: an account-wide matrix of who has what, then rank and next step per character.
 * @param props.workspaceId The workspace.
 * @param props.revision Changes when imports or manual records change, so the computed view is asked for again.
 * @param props.characterId When set, the per-character rows show only this character. The matrix stays account-wide.
 */
export const SecondarySkillsPanel = ({ workspaceId, revision, characterId }: { workspaceId: Guid; revision: string; characterId?: string }) => {
    const { secondary: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const note = useProfessionNote();
    const [choice, setChoice] = useState<boolean>();
    const [query, refresh] = SecondarySkillsForWorkspace.use({ workspaceId });
    useRefreshOn(revision, () => { refresh({ workspaceId }); });

    const data = query.isReady && query.hasData ? query.data : undefined;
    const characters = data?.characters ?? [];
    const rows = characters
        .filter(character => !characterId || character.characterId.toString() === characterId)
        .flatMap(character => character.skills);

    return (
        <Panel title={text.title}>
            <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
                {data && (
                    <>
                        <p className='professions-text professions-text--body professions-text--secondary'>{text.limitsUnverified}</p>
                        <p className='professions-text professions-text--body professions-text--secondary'>
                            {text.whoHasWhat}
                        </p>
                        <WhoHasWhat characters={characters} columns={data.columns} />
                        {rows.length > 0
                            ? <SkillRows skills={rows} />
                            : <p className='professions-text professions-text--secondary'>{characterId ? text.emptyForCharacter : text.empty}</p>}
                        <FoldedSection title={text.about} level='h3' choice={choice} onChoose={setChoice}>
                            <div role='alert'>
                                <Message severity='info' live={false}>
                                    {format.fill(text.rankCaps, { ranks: data.ranks.map(rank => `${rank.name} ${rank.cap}`).join(', '), rule: note(data.ruleLabel) })}
                                    {' '}{format.fill(text.nearCapMargin, { margin: data.nearCapMargin })}
                                </Message>
                            </div>
                            <NoteList title={text.blocked} notes={data.blocked.map(note)} severity='info' />
                        </FoldedSection>
                    </>
                )}
            </QueryState>
        </Panel>
    );
};
