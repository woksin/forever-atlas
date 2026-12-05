// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, evidenceAgeMarkers } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { characterRolesText } from '../../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../../Characters/Roster/Roles/roleOptions';
import { formatRelative } from '../../../Design/format';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { InstanceCapSummary, useInstanceCapText } from '../../Instances';
import { TimerKind } from '../../Timers/TimerKind';
import { WeeklyLockoutsInWorkspace, type WeeklyLockoutMatrix } from './Matrix';
import { MatrixLockoutEvidence } from './MatrixLockoutEvidence';
import { MatrixLockoutState } from './MatrixLockoutState';
import { matrixText } from './matrixText';

type MatrixLockoutCell = WeeklyLockoutMatrix['instances'][number]['cells'][number];

const LockoutStatus = ({ cell, now }: { cell?: MatrixLockoutCell; now: Date }) => {
    const text = useTranslation(matrixText);
    const format = useMessageFormat();
    const labels = {
        [MatrixLockoutState.unknown]: text.unknown,
        [MatrixLockoutState.saved]: text.saved,
        [MatrixLockoutState.unsaved]: text.unsaved,
        [MatrixLockoutState.resettingSoon]: text.soon,
    };
    const limits = useEvidenceAgeLimits();
    if (!cell) return <>{text.unknown}</>;
    const assessment = assessEvidenceAge(cell.evidenceAt, cell.unsavedEvidence ? 'unsavedLockout' : 'recordedTimer', limits, now);
    const age = formatRelative(cell.evidenceAt ?? undefined, now, format.locale);
    const evidence = {
        [MatrixLockoutEvidence.observed]: format.fill(text.observed, { age, source: cell.source?.toString() ?? text.unknown }),
        [MatrixLockoutEvidence.recorded]: format.fill(text.recorded, { age }),
        [MatrixLockoutEvidence.undatedImport]: text.undated,
    };
    return <>
        <Typography variant='body2' sx={{ fontWeight: 600 }}>{labels[cell.state]}</Typography>
        <Typography variant='caption' component='div' color='text.secondary'>{[evidence[cell.evidence], ...evidenceAgeMarkers(assessment, format.locale)].join(' · ')}</Typography>
        {cell.resetsAt && <Typography variant='caption' component='div' color='text.secondary'>
            {format.fill(text.reset, { time: format.instant(cell.resetsAt) })}
        </Typography>}
    </>;
};

const ObservedEntryCounts = ({ counts, now }: { counts: WeeklyLockoutMatrix['accountEntries']; now: Date }) => {
    const text = useTranslation(matrixText);
    const format = useMessageFormat();
    const comparison = useInstanceCapText();
    return <Box>
        <Typography variant='subtitle2' component='h3'>{text.cap}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.capNote}</Typography>
        {counts.length ? <ul>{counts.map(count => <li key={`${count.accountAlias}:${count.source}`}>
            {format.fill(text.entries, { alias: count.accountAlias.toString().slice(-8), source: comparison.source(count.source.toString()) })}
            {' · '}{count.observedAt ? format.fill(text.entryAge, { age: formatRelative(count.observedAt, now, format.locale) }) : text.unknownEntryAge}
            <InstanceCapSummary estimate={count.estimate} />
        </li>)}</ul> : <Typography variant='body2' color='text.secondary'>{text.noEntries}</Typography>}
    </Box>;
};

const LockoutGrid = ({ matrix, now, heading }: { matrix: WeeklyLockoutMatrix; now: Date; heading: string }) => {
    const text = useTranslation(matrixText);
    const roles = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const characterName = (character: WeeklyLockoutMatrix['characters'][number]) => character.isDemo ? `${character.name} · ${text.demo}` : character.name.toString();
    const names = new Map(matrix.characters.map(character => [character.id.toString(), characterName(character)]));
    return <>
        <Typography variant='body2' color='text.secondary'>{text.eligibility}</Typography>
        <TableContainer role='region' aria-labelledby={heading} tabIndex={0}>
            <CardTable size='small' aria-labelledby={heading} sx={{ '& tr > :first-child': { position: { sm: 'sticky' }, left: 0, zIndex: 1, bgcolor: 'background.paper' } }}>
                <TableHead><TableRow>
                    <TableCell scope='col'>{text.instance}</TableCell>
                    {matrix.characters.map(character => <TableCell key={character.id.toString()} scope='col' sx={{ minWidth: 150 }}>
                        {characterName(character)}
                        <Typography variant='caption' component='div' color='text.secondary'>
                            {roleOptions.filter(({ value }) => character.roles.includes(value)).map(({ label }) => roles[label]).join(', ')}
                        </Typography>
                    </TableCell>)}
                </TableRow></TableHead>
                <TableBody>{matrix.instances.map(instance => {
                    const cells = new Map(instance.cells.map(cell => [cell.characterId.toString(), cell]));
                    const unsaved = instance.cells.filter(cell => cell.state === MatrixLockoutState.unsaved)
                        .flatMap(cell => names.get(cell.characterId.toString()) ?? []);
                    const kind = instance.kind === TimerKind.raidLockout ? text.raid
                        : instance.kind === TimerKind.dungeonLockout ? text.dungeon : text.unknownKind;
                    const difficulty = instance.difficulty || (instance.difficultyId != null
                        ? format.fill(text.difficultyId, { id: instance.difficultyId }) : text.unknownDifficulty);
                    return <TableRow key={JSON.stringify([instance.name, instance.kind, instance.difficultyId ?? instance.difficulty])}>
                        <TableCell component='th' scope='row' sx={{ verticalAlign: 'top', minWidth: 165, overflowWrap: 'anywhere' }}>
                            {instance.name}
                            <Typography variant='caption' component='div' color='text.secondary'>{kind} · {difficulty}</Typography>
                            <Typography variant='caption' component='div'>{unsaved.length ? format.fill(text.alts, { characters: unsaved.join(', ') }) : text.noAlts}</Typography>
                        </TableCell>
                        {matrix.characters.map(character => <TableCell key={character.id.toString()} sx={{ verticalAlign: 'top' }}>
                            <LockoutStatus cell={cells.get(character.id.toString())} now={now} />
                        </TableCell>)}
                    </TableRow>;
                })}</TableBody>
            </CardTable>
        </TableContainer>
    </>;
};

export const LockoutMatrixPanel = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(matrixText);
    const heading = useId();
    const [query] = WeeklyLockoutsInWorkspace.use({ workspaceId });
    const matrix = query.hasData ? query.data : undefined;
    return <Paper component='section' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding, minWidth: 0, display: 'grid', gap: 1 }}>
        <Typography component='h2' variant='h2' id={heading}>{text.title}</Typography>
        <Typography color='text.secondary'>{text.note}</Typography>
        <QueryState {...query}>
            {matrix && <>
                <ObservedEntryCounts counts={matrix.accountEntries} now={now} />
                {matrix.instances.length ? <LockoutGrid matrix={matrix} now={now} heading={heading} />
                    : <Typography role='status' color='text.secondary'>{text.empty}</Typography>}
            </>}
        </QueryState>
    </Paper>;
};
