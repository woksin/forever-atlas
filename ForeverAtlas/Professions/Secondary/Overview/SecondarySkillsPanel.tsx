// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { SecondaryCharacter, SecondarySkill, SecondarySkillsForWorkspace } from './Overview';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, NoteList, Panel, observedLabel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { scrollTableSx } from '../../../Design/responsive';

const useLevel = () => {
    const { common } = useTranslation(professionsText);
    const format = useMessageFormat();
    return (skill: SecondarySkill) => format.fill(common.level, { skill: skill.skill ?? common.unknown, max: skill.maxSkill ?? common.unknownMax });
};

const WhoHasWhat = ({ characters, columns }: { characters: SecondaryCharacter[]; columns: { key: string; name: string; category: string }[] }) => {
    const { common, secondary: text } = useTranslation(professionsText);
    const level = useLevel();
    return (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={text.whoHasWhatLabel} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>{common.character}</TableCell>
                    <TableCell>{common.importedProfessions}</TableCell>
                    {columns.map(column => <TableCell key={column.key}>{column.name}{column.category === 'class' ? common.classSkillSuffix : ''}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {characters.map(character => (
                    <TableRow key={character.characterId.toString()}>
                        <TableCell>{character.characterName}</TableCell>
                        <TableCell><CompletenessChip completeness={character.importCompleteness} /></TableCell>
                        {columns.map(column => {
                            const skill = character.skills.find(candidate => candidate.skillKey === column.key);
                            return (
                                <TableCell key={column.key}>
                                    {skill
                                        ? <Typography variant='body2'>{level(skill)}{skill.rank ? ` · ${skill.rank}` : ''}</Typography>
                                        : <Typography variant='body2' color='text.secondary'>{common.unknown}</Typography>}
                                </TableCell>
                            );
                        })}
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
    );
};

const SkillRows = ({ skills }: { skills: SecondarySkill[] }) => {
    const { common, secondary: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const level = useLevel();
    return (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={text.ranksLabel} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>{text.headings.character}</TableCell>
                    <TableCell>{text.headings.skill}</TableCell>
                    <TableCell>{text.headings.levelMax}</TableCell>
                    <TableCell>{text.headings.rank}</TableCell>
                    <TableCell>{text.headings.nextStep}</TableCell>
                    <TableCell>{text.headings.evidence}</TableCell>
                </TableRow>
            </TableHead>
            <TableBody>
                {skills.map(skill => (
                    <TableRow key={`${skill.characterId.toString()}:${skill.skillKey}`}>
                        <TableCell>{skill.characterName}</TableCell>
                        <TableCell>{skill.name}{skill.category === 'class' ? common.classSkillSuffix : ''}</TableCell>
                        <TableCell>{level(skill)}</TableCell>
                        <TableCell>{skill.rank ?? common.unknown}</TableCell>
                        <TableCell>
                            <Typography variant='body2'>{skill.nextStep}</Typography>
                            {skill.nearCap && <Chip size='small' color='warning' variant='outlined' label={text.nearCap} sx={{ mt: 0.5 }} />}
                            {skill.nextRank && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{text.trainerUnknown}</Typography>}
                        </TableCell>
                        <TableCell>
                            <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                <Chip size='small' variant='outlined' label={skill.source === 'manual' ? common.manualEntry : common.imported} />
                                <KnowledgeChip knowledge={skill.knowledge} />
                            </Box>
                            <Typography variant='caption' color='text.secondary'>{format.fill(text.reportedAs, { observed: observedLabel(skill.recordedAt, format.locale), key: skill.reportedKey })}</Typography>
                        </TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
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
    const [query, refresh] = SecondarySkillsForWorkspace.use({ workspaceId });
    useRefreshOn(revision, () => { refresh({ workspaceId }); });

    const data = query.hasData ? query.data : undefined;
    const characters = data?.characters ?? [];
    const rows = characters
        .filter(character => !characterId || character.characterId.toString() === characterId)
        .flatMap(character => character.skills);

    return (
        <Panel title={text.title}>
            <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
                {data && (
                    <>
                        <Alert severity='info' variant='outlined'>
                            {format.fill(text.rankCaps, { ranks: data.ranks.map(rank => `${rank.name} ${rank.cap}`).join(', '), rule: data.ruleLabel })}
                            {' '}{format.fill(text.nearCapMargin, { margin: data.nearCapMargin })}
                        </Alert>
                        <Typography variant='body2' color='text.secondary'>
                            {text.whoHasWhat}
                        </Typography>
                        <WhoHasWhat characters={characters} columns={data.columns} />
                        {rows.length > 0
                            ? <SkillRows skills={rows} />
                            : <Typography color='text.secondary'>{characterId ? text.emptyForCharacter : text.empty}</Typography>}
                        <NoteList title={text.blocked} notes={data.blocked} severity='info' />
                    </>
                )}
            </QueryState>
        </Panel>
    );
};
