// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { NumberInput } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { Box, Chip, Paper, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { ExportAudience } from '../../../Exporting/ExportNotice';
import { fillTemplate } from '../../../Localization/fillTemplate';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { QuestTriageForCharacter } from './Triage';
import type { CharacterQuestTriage } from './Triage';
import { triageText } from './triageText';

const dayInMilliseconds = 86_400_000;
type Text = ReturnType<typeof triageText.forLocale>;
type Entry = CharacterQuestTriage['entries'][number];

const progress = (entry: Entry, observedAt: Date | null | undefined, thresholdMs: number, { date, text }: {
    date: Intl.DateTimeFormat; text: Text;
}) => {
    if (!entry.objectivesSince || !observedAt) return { label: text.unobserved, flagged: false };
    const span = new Date(observedAt).getTime() - new Date(entry.objectivesSince).getTime();
    const flagged = span >= thresholdMs;
    const template = flagged ? text.flaggedSince : span > 0 ? text.sameSince : text.singleRead;
    return { label: fillTemplate(template, { when: date.format(new Date(entry.objectivesSince)) }), flagged };
};

const readiness = (entry: Entry, date: Intl.DateTimeFormat, text: Text) =>
    entry.ready == null || !entry.readyObservedAt ? text.unobserved
        : fillTemplate(entry.ready ? text.ready : text.notReady, { when: date.format(new Date(entry.readyObservedAt)) });

const readTime = (template: string, value: Date | null | undefined, date: Intl.DateTimeFormat, text: Text) =>
    fillTemplate(template, { when: value ? date.format(new Date(value)) : text.unobserved });

const TriageZone = ({ rows, level, copyHeader, text }: {
    rows: { id: number; title: string; ready: string; isReady: boolean; progress: ReturnType<typeof progress> }[];
    level: string;
    copyHeader: string[];
    text: Text;
}) => {
    const heading = useId();
    const copyText = [...copyHeader, '', text.zoneHeading, text.turnInHint, ...rows.map(row => fillTemplate(text.copyEntry, {
        quest: row.title, level: text.level, levels: level, readiness: text.readiness, ready: row.ready,
        progressLabel: text.progress, progress: row.progress.label,
    }))].join('\n');
    return (
        <Box component='section' aria-labelledby={heading} sx={{ display: 'grid', gap: 1, minWidth: 0 }}>
            <Typography id={heading} variant='h3' component='h3'>{text.zoneHeading}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.turnInHint}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.readinessHelp}</Typography>
            <CardTable size='small' aria-labelledby={heading} observeRows>
                <TableHead>
                    <TableRow>
                        <TableCell scope='col'>{text.quest}</TableCell>
                        <TableCell scope='col'>{text.level}</TableCell>
                        <TableCell scope='col'>{text.readiness}</TableCell>
                        <TableCell scope='col'>{text.progress}</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {rows.map(row => (
                        <TableRow key={row.id}>
                            <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>{row.title}</TableCell>
                            <TableCell>{level}</TableCell>
                            <TableCell>{row.isReady ? <Chip size='small' color='success' label={row.ready} /> : row.ready}</TableCell>
                            <TableCell>{row.progress.flagged ? <Chip size='small' color='warning' label={row.progress.label} /> : row.progress.label}</TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </CardTable>
            <PrintActions audience={ExportAudience.Private} print={false} text={copyText} />
        </Box>
    );
};

type SelectedCharacter = Pick<CharacterDirectoryEntry, 'id' | 'name' | 'level' | 'isDemo' | 'retiredAt'>;

const TriageReadings = ({ view, character }: { view: CharacterQuestTriage; character: SelectedCharacter }) => {
    const text = useTranslation(triageText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [days, setDays] = useState<number | null>(7);
    const threshold = useId();
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    const level = fillTemplate(text.levelPair, {
        quest: text.unobserved,
        character: character.level == null ? text.unobserved : new Intl.NumberFormat(locale).format(character.level),
    });
    const slots = fillTemplate(text.slots, { used: text.unobserved, total: text.unobserved });
    const logRead = readTime(text.activeRead, view.activeObservedAt, date, text);
    const objectivesRead = readTime(text.objectiveRead, view.objectivesObservedAt, date, text);
    const thresholdMs = (days ?? Infinity) * dayInMilliseconds;
    const rows = view.entries.map(entry => ({
        id: entry.questId,
        title: entry.title || fillTemplate(text.questId, { id: entry.questId }),
        ready: readiness(entry, date, text),
        isReady: entry.ready === true,
        progress: progress(entry, view.objectivesObservedAt, thresholdMs, { date, text }),
    }));
    const copyTitle = fillTemplate(text.sectionTitle, { title: text.title, character: String(character.name), demo: character.isDemo ? ` (${text.demo})` : '' });

    return <>
        <Box>
            <Typography variant='body2'>{slots}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.slotHint}</Typography>
            <Typography variant='body2' color='text.secondary'>{logRead}</Typography>
            <Typography variant='body2' color='text.secondary'>{objectivesRead}</Typography>
        </Box>
        {rows.length > 0 ? <>
            <Box>
                <Typography component='label' htmlFor={threshold} variant='body2'>{text.ageThreshold}</Typography>
                <NumberInput id={threshold} formatLocale={locale} value={days} onChange={setDays} min={1} maximumFractionDigits={0} description={text.ageHelp} />
            </Box>
            <TriageZone rows={rows} level={level} copyHeader={[copyTitle, slots, text.slotHint, logRead, objectivesRead]} text={text} />
        </> : <Typography role='status' color='text.secondary'>{view.activeObservedAt ? text.empty : text.noEvidence}</Typography>}
    </>;
};

const ActiveCharacterTriage = ({ workspaceId, character }: { workspaceId: Guid; character: SelectedCharacter }) => {
    const text = useTranslation(triageText);
    const [result] = QuestTriageForCharacter.use({ workspaceId, characterId: character.id });
    const heading = useId();
    const view = result.data.find(row => String(row.id) === String(character.id));

    return (
        <Paper variant='outlined' component='section' aria-labelledby={heading} sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1.5, minWidth: 0 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <Typography id={heading} variant='h2' component='h2'>{text.title}</Typography>
                {character.isDemo && <Chip size='small' label={text.demo} />}
            </Box>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!view} emptyMessage={text.noCharacter}>
                {view && <TriageReadings view={view} character={character} />}
            </QueryState>
        </Paper>
    );
};

/** A read-only triage list for the character selected in Progression. */
export const QuestTriagePanel = ({ workspaceId, character }: { workspaceId: Guid; character?: SelectedCharacter }) =>
    character && character.retiredAt == null
        ? <ActiveCharacterTriage key={`${workspaceId}-${character.id}`} workspaceId={workspaceId} character={character} />
        : null;
