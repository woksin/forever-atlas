// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, Paper, Typography } from '@mui/material';
import { formatCopper, formatRelative, isStale } from '../../../Design/format';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { panelPadding } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CharactersText, charactersText } from '../../charactersText';
import { PinSectionSource, SourcesForCharacter } from './Sources';

type Comparison = ReturnType<typeof SourcesForCharacter.use>[0]['data'][number];
type Candidate = Comparison['candidates'][number];

// The order of the server's SourcedSection: gold, professions, bags, bank.
const sectionKeys = ['gold', 'professions', 'bags', 'bank'] as const;

type SourcesText = CharactersText['sources'];
type Format = ReturnType<typeof useMessageFormat>;

const sourceName = (text: SourcesText, source: string): string => (text.names as Record<string, string>)[source] ?? source;

/** The section's value as one source observed it. Only the fields of that section are set. */
const valueOf = (candidate: Candidate, text: SourcesText, format: Format): string => {
    if (candidate.copper != null) return formatCopper(candidate.copper, format.locale);
    if (!candidate.professions) return format.fill(text.items, { distinct: candidate.distinctItems ?? 0, quantity: candidate.itemQuantity ?? 0 });
    if (candidate.professions.length === 0) return text.noProfessions;
    return candidate.professions
        .map(profession => format.fill(profession.maxSkill ? text.skillOfMax : text.skill, { profession: profession.professionKey, skill: profession.skill, max: profession.maxSkill ?? 0 }))
        .join(', ');
};

interface PinProps { busy: boolean; onPin: (section: Comparison['section'], source: string | undefined) => void }

const CandidateRow = ({ candidate, section, title, busy, onPin }: PinProps & { candidate: Candidate; section: Comparison['section']; title: string }) => {
    const { sources: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const name = sourceName(text, candidate.source);
    const age = candidate.observedAt ? formatRelative(candidate.observedAt, undefined, format.locale) : text.undated;
    return (
        <li>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', overflowWrap: 'anywhere' }}>
                <Typography variant='body2'>{format.fill(text.row, { source: name, value: valueOf(candidate, text, format), age })}</Typography>
                <CompletenessChip completeness={candidate.completeness} />
                {candidate.observedAt && isStale(candidate.observedAt) && <Chip size='small' color='warning' label={text.stale} />}
                {candidate.isInUse && <Chip size='small' color='primary' label={text.inUse} />}
                {!candidate.isPinned && (
                    <Button size='small' variant='outlined' disabled={busy} onClick={() => onPin(section, candidate.source)}
                        aria-label={format.fill(text.pinLabel, { source: name, section: title })}>
                        {text.pin}
                    </Button>
                )}
            </Box>
        </li>
    );
};

const ComparisonRows = ({ row, busy, onPin }: PinProps & { row: Comparison }) => {
    const { sources: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const title = text.sections[sectionKeys[Number(row.section)] ?? 'gold'];
    const pinned = row.pinnedSource ? sourceName(text, row.pinnedSource) : undefined;
    const pinnedHere = row.candidates.some(candidate => candidate.isPinned);
    return (
        <Box component='section' aria-label={title} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                <Typography component='h3' variant='subtitle1' fontWeight={700}>{title}</Typography>
                <Chip size='small' color={row.disagrees ? 'warning' : 'default'} variant={row.disagrees ? 'filled' : 'outlined'} label={row.disagrees ? text.disagree : text.agree} />
                {pinned && <Chip size='small' variant='outlined' label={format.fill(text.pinnedTo, { source: pinned })} />}
                {pinned && <Button size='small' disabled={busy} onClick={() => onPin(row.section, undefined)}>{text.unpin}</Button>}
            </Box>
            {pinned && !pinnedHere && <Typography variant='body2' color='text.secondary'>{format.fill(text.pinnedWaiting, { source: pinned })}</Typography>}
            <Box component='ul' aria-label={format.fill(text.listLabel, { section: title })} sx={{ m: 0, pl: 2, display: 'grid', gap: 0.5 }}>
                {row.candidates.map(candidate => <CandidateRow key={candidate.source} candidate={candidate} section={row.section} title={title} busy={busy} onPin={onPin} />)}
            </Box>
        </Box>
    );
};

/**
 * Where import sources overlap on a section of this character: each source's value with its age, which one is in use,
 * and a pin per section (ADR 0151). Renders nothing when every section has one source.
 */
export const SectionSourcesPanel = ({ characterId, onChanged }: { characterId: Guid; onChanged?: () => void }) => {
    const { sources: text } = useTranslation(charactersText);
    const heading = useId();
    const { hash } = useLocation();
    const panel = useRef<HTMLElement>(null);
    const [result] = SourcesForCharacter.use({ characterId });
    const [command] = PinSectionSource.use();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const rows = result.hasData ? result.data ?? [] : [];
    const hasRows = rows.length > 0;
    useEffect(() => {
        if (hasRows && hash === '#section-sources') panel.current?.scrollIntoView();
    }, [hasRows, hash]);
    if (!hasRows) return null;

    const pin = async (section: Comparison['section'], source: string | undefined) => {
        setBusy(true);
        setFailed(false);
        command.characterId = characterId as never;
        command.section = section as never;
        command.source = source as never;
        try {
            const outcome = await command.execute();
            setFailed(!outcome.isSuccess);
            if (outcome.isSuccess) onChanged?.();
        } catch {
            setFailed(true);
        } finally {
            setBusy(false);
        }
    };

    return (
        <Paper component='section' ref={panel} id='section-sources' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding, minWidth: 0, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id={heading} component='h2' variant='h6'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            {failed && <Alert severity='error'>{text.failed}</Alert>}
            {rows.map(row => <ComparisonRows key={String(row.section)} row={row} busy={busy} onPin={pin} />)}
        </Paper>
    );
};
