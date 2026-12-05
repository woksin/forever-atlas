// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { WatchedQuestsInWorkspace, type CharacterWatchedQuests, type QuestWatch } from './Watching';
import { watchedQuestText } from './watchedQuestText';

type Props = { workspaceId: Guid; characters: readonly CharacterDirectoryEntry[]; isDemo: boolean };

const groupsOf = (evidence: readonly CharacterWatchedQuests[]) => {
    const quests = new Map<number, QuestWatch>();
    const groups = new Map<string, QuestWatch[]>();
    // If installations disagree, display the newest authored label and group for each id.
    const byRevision = [...evidence].sort((left, right) =>
        new Date(right.evidence.configuredAt).getTime() - new Date(left.evidence.configuredAt).getTime() ||
        right.evidence.revision - left.evidence.revision || left.id.toString().localeCompare(right.id.toString()));
    for (const row of byRevision) {
        for (const watch of row.evidence.watches) if (!quests.has(watch.questId)) quests.set(watch.questId, watch);
    }
    for (const watch of [...quests.values()].sort((left, right) => left.questId - right.questId)) {
        const group = watch.group ?? '';
        const existing = groups.get(group);
        if (existing) existing.push(watch);
        else groups.set(group, [watch]);
    }
    return [...groups].sort(([a], [b]) => a.localeCompare(b));
};

type QuestProps = { watch: QuestWatch; characters: Props['characters']; byCharacter: ReadonlyMap<string, CharacterWatchedQuests> };

const Quest = ({ watch, characters, byCharacter }: QuestProps) => {
    const text = useTranslation(watchedQuestText);
    const { fill, locale } = useMessageFormat();
    const label = fill(text.quest, { id: watch.questId, label: watch.label });
    const flag = (value?: boolean | null) => value == null ? text.unknown : value ? text.yes : text.no;
    return <Accordion disableGutters elevation={0}>
        <AccordionSummary expandIcon={<span aria-hidden>⌄</span>}>
            <Typography variant='body2'>{label}</Typography>
        </AccordionSummary>
        <AccordionDetails>
            <TableContainer sx={scrollTableSx}>
                <Table size='small' aria-label={label}>
                    <TableHead><TableRow>
                        <TableCell>{text.character}</TableCell><TableCell>{text.inLog}</TableCell><TableCell>{text.ready}</TableCell>
                        <TableCell>{text.turnedIn}</TableCell><TableCell>{text.read}</TableCell>
                    </TableRow></TableHead>
                    <TableBody>{characters.map(character => {
                        const id = character.id.toString();
                        const reading = byCharacter.get(id)?.evidence.rows.find(row => row.questId === watch.questId);
                        return <TableRow key={id}>
                            <TableCell>
                                {character.name}<EntityCardTrigger entity={{ kind: 'character', id }} name={character.name} />
                                {reading?.name && <Typography display='block' variant='caption'>{fill(text.clientName, { name: reading.name })}</Typography>}
                            </TableCell>
                            <TableCell>{flag(reading?.inLog)}</TableCell><TableCell>{flag(reading?.ready)}</TableCell>
                            <TableCell>{reading?.turnedIn === false ? text.needs : flag(reading?.turnedIn)}</TableCell>
                            <TableCell>{reading ? formatRelative(reading.at, undefined, locale) : text.noRead}</TableCell>
                        </TableRow>;
                    })}</TableBody>
                </Table>
            </TableContainer>
        </AccordionDetails>
    </Accordion>;
};

export const WatchedQuestsPanel = ({ workspaceId, characters, isDemo }: Props) => {
    const text = useTranslation(watchedQuestText);
    const { fill } = useMessageFormat();
    const [result] = WatchedQuestsInWorkspace.use({ workspaceId });
    const active = new Set(characters.map(character => character.id.toString()));
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId.toString() && active.has(row.id.toString()));
    const groups = groupsOf(rows);
    const byCharacter = new Map(rows.map(row => [row.id.toString(), row]));
    return <Panel title={text.title}>
        <Stack spacing={1.5}>
            {isDemo && <Typography variant='caption'>{text.synthetic}</Typography>}
            <Typography variant='body2' color='text.secondary'>{text.how}</Typography>
            <Typography variant='caption' color='text.secondary'>{text.context} {text.history}</Typography>
            <QueryState {...result} hasData={rows.length > 0} isEmpty={groups.length === 0} emptyMessage={text.empty}>
                {groups.map(([group, watches]) => <section key={group}>
                    <Typography variant='subtitle1' component='h3'>{fill(text.group, { group: group || text.none, count: watches.length })}</Typography>
                    {watches.map(watch => <Quest key={watch.questId} watch={watch} characters={characters} byCharacter={byCharacter} />)}
                </section>)}
            </QueryState>
        </Stack>
    </Panel>;
};
