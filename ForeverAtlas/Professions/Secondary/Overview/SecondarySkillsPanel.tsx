// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SecondaryCharacter, SecondarySkill, SecondarySkillsForWorkspace } from './Overview';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, NoteList, Panel, observedLabel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { scrollTableSx } from '../../../Design/responsive';

const level = (skill: SecondarySkill) => `${skill.skill ?? 'Unknown'} / ${skill.maxSkill ?? 'unknown max'}`;

const WhoHasWhat = ({ characters, columns }: { characters: SecondaryCharacter[]; columns: { key: string; name: string; category: string }[] }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Secondary professions and class skills by character' sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>Character</TableCell>
                    <TableCell>Imported professions</TableCell>
                    {columns.map(column => <TableCell key={column.key}>{column.name}{column.category === 'class' ? ' (class skill)' : ''}</TableCell>)}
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
                                        : <Typography variant='body2' color='text.secondary'>Unknown</Typography>}
                                </TableCell>
                            );
                        })}
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const SkillRows = ({ skills }: { skills: SecondarySkill[] }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Secondary profession ranks and next training step' sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>Character</TableCell>
                    <TableCell>Skill</TableCell>
                    <TableCell>Level / maximum</TableCell>
                    <TableCell>Rank</TableCell>
                    <TableCell>Next training step</TableCell>
                    <TableCell>Evidence</TableCell>
                </TableRow>
            </TableHead>
            <TableBody>
                {skills.map(skill => (
                    <TableRow key={`${skill.characterId.toString()}:${skill.skillKey}`}>
                        <TableCell>{skill.characterName}</TableCell>
                        <TableCell>{skill.name}{skill.category === 'class' ? ' (class skill)' : ''}</TableCell>
                        <TableCell>{level(skill)}</TableCell>
                        <TableCell>{skill.rank ?? 'Unknown'}</TableCell>
                        <TableCell>
                            <Typography variant='body2'>{skill.nextStep}</Typography>
                            {skill.nearCap && <Chip size='small' color='warning' variant='outlined' label='Near rank cap' sx={{ mt: 0.5 }} />}
                            {skill.nextRank && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>Trainer, cost and requirements: unknown.</Typography>}
                        </TableCell>
                        <TableCell>
                            <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                <Chip size='small' variant='outlined' label={skill.source === 'manual' ? 'Manual entry' : 'Imported'} />
                                <KnowledgeChip knowledge={skill.knowledge} />
                            </Box>
                            <Typography variant='caption' color='text.secondary'>{observedLabel(skill.recordedAt)} · reported as “{skill.reportedKey}”</Typography>
                        </TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

/**
 * Secondary professions and reported class skills: an account-wide matrix of who has what, then rank and next step per character.
 * @param props.workspaceId The workspace.
 * @param props.revision Changes when imports or manual records change, so the computed view is asked for again.
 * @param props.characterId When set, the per-character rows show only this character. The matrix stays account-wide.
 */
export const SecondarySkillsPanel = ({ workspaceId, revision, characterId }: { workspaceId: Guid; revision: string; characterId?: string }) => {
    const [query, refresh] = SecondarySkillsForWorkspace.use({ workspaceId });
    useRefreshOn(revision, () => { refresh({ workspaceId }); });

    const data = query.hasData ? query.data : undefined;
    const characters = data?.characters ?? [];
    const rows = characters
        .filter(character => !characterId || character.characterId.toString() === characterId)
        .flatMap(character => character.skills);

    return (
        <Panel title='Secondary professions and class skills'>
            <QueryState isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
                {data && (
                    <>
                        <Alert severity='info' variant='outlined'>
                            Rank caps: {data.ranks.map(rank => `${rank.name} ${rank.cap}`).join(', ')}. {data.ruleLabel}.
                            {' '}A skill within {data.nearCapMargin} points of its cap is marked near the cap; that margin is this app's choice.
                        </Alert>
                        <Typography variant='body2' color='text.secondary'>
                            Who has what, across the account. A skill no source reported is unknown, not absent. A class skill is listed only when a source reported it.
                        </Typography>
                        <WhoHasWhat characters={characters} columns={data.columns} />
                        {rows.length > 0
                            ? <SkillRows skills={rows} />
                            : <Typography color='text.secondary'>No secondary profession or class skill was imported or recorded{characterId ? ' for this character' : ''}. Record one manually below, for example “fishing”.</Typography>}
                        <NoteList title='Not verified or not available' notes={data.blocked} severity='info' />
                    </>
                )}
            </QueryState>
        </Panel>
    );
};
