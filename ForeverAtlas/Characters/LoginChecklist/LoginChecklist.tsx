// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Box, Chip, Link, Paper, Typography } from '@mui/material';
import { useCharacterAgendaItems } from '../../Agenda/useAgendaItems';
import { useNow } from '../../Agenda/useNow';
import { formatRelative } from '../../Design/format';
import { DemoChip } from '../../Design/Planning';
import { StorageCapacityForCharacter } from '../../Inventory/Storage/Capacity/Capacity';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { Advice } from '../../Today/Advice/Current/adviceTypes';
import { useMailCollectionText } from '../../Today/Advice/Current/useMailCollectionText';
import { labelOf, todayText } from '../../Today/todayText';
import { agendaChecklistRows, bagChecklistRows, todayChecklistRows } from './loginChecklistRows';
import type { ChecklistRow } from './loginChecklistRows';
import { loginChecklistText } from './loginChecklistText';

interface EvidenceProps {
    characterId: string;
    workspaceId: Guid;
    advice?: Advice;
    adviceLoading?: boolean;
    adviceUnavailable?: boolean;
}

const ChecklistLine = ({ row, now }: { row: ChecklistRow; now: Date }) => {
    const text = useTranslation(loginChecklistText);
    const format = useMessageFormat();
    const age = row.evidenceAt
        ? format.fill(row.page === 'today' ? text.oldestEvidenceAge : text.evidenceAge, { age: formatRelative(row.evidenceAt, now, format.locale) })
        : text.unknownAge;
    return (
        <Box component='li' sx={{ display: 'flex', gap: 1, alignItems: 'baseline', flexWrap: 'wrap' }}>
            <Typography variant='body2' component='span'>{row.title}</Typography>
            <Typography variant='caption' color='text.secondary'>{age}</Typography>
            {row.someUndated && <Typography variant='caption' color='text.secondary'>{text.undatedEvidence}</Typography>}
            {row.stale && <Chip size='small' color='warning' label={text.stale} />}
            {row.usesFixture && <Chip size='small' variant='outlined' label={text.fixture} />}
            <Link component={RouterLink} to={row.to} variant='body2'>{text[row.page]}</Link>
        </Box>
    );
};

const useChecklistRows = ({ characterId, workspaceId, advice, adviceLoading, adviceUnavailable }: EvidenceProps) => {
    const text = useTranslation(loginChecklistText);
    const format = useMessageFormat();
    const mailText = useMailCollectionText();
    const { eligibility } = useTranslation(todayText);
    const now = useNow();
    const agenda = useCharacterAgendaItems(workspaceId, now);
    const [capacity] = StorageCapacityForCharacter.use({ workspaceId, characterId: Guid.parse(characterId) });
    const queries = [agenda.timers, agenda.reminders, agenda.mail, agenda.equipment, capacity];
    const loading = adviceLoading || queries.some(query => query.isPerforming && !query.hasData);
    const unavailable = adviceUnavailable || queries.some(query => !query.isAuthorized || (!query.isPerforming && !query.isSuccess));
    const presentation = { now, text, format };
    const rows = [
        ...agendaChecklistRows(agenda.items, characterId, presentation),
        ...(!capacity.isPerforming || capacity.hasData ? bagChecklistRows(capacity.data[0]?.bags ?? undefined, presentation) : []),
        ...todayChecklistRows(advice?.activities ?? [], characterId, now, (activity, stale) => format.fill(text.pick, {
            label: mailText.forActivity(activity).title,
            state: labelOf(eligibility, stale ? 'verify-first' : activity.eligibility),
        })),
    ];
    return { rows, now, loading, unavailable, text };
};

const ChecklistEvidence = (props: EvidenceProps) => {
    const { rows, now, loading, unavailable, text } = useChecklistRows(props);
    return (
        <Box sx={{ display: 'grid', gap: 1, overflowWrap: 'anywhere' }}>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            {props.advice?.isDemo && <Box><DemoChip /></Box>}
            {loading && <Typography variant='body2' role='status'>{text.loading}</Typography>}
            {unavailable && <Typography variant='body2' role='status'>{text.unavailable}</Typography>}
            {rows.length > 0
                ? <Box component='ul' sx={{ m: 0, p: 0, display: 'grid', gap: 0.75 }}>
                    {rows.map(row => <ChecklistLine key={row.key} row={row} now={now} />)}
                </Box>
                : !loading && !unavailable && <Typography variant='body2' color='text.secondary'>{text.empty}</Typography>}
        </Box>
    );
};

/** One checklist, expanded on the hub and on demand on the filtered Today page. */
export const LoginChecklist = ({ compact, characterName, ...evidence }: EvidenceProps & { compact?: boolean; characterName: string }) => {
    const text = useTranslation(loginChecklistText);
    const format = useMessageFormat();
    const id = useId();
    const title = compact ? format.fill(text.forCharacter, { character: characterName }) : text.title;
    if (compact) return (
        <Accordion variant='outlined' disableGutters slotProps={{ transition: { unmountOnExit: true } }}>
            <AccordionSummary id={id} aria-controls={`${id}-content`} expandIcon={<span aria-hidden='true'>▾</span>}>
                <Typography component='h3'>{title}</Typography>
            </AccordionSummary>
            <AccordionDetails><ChecklistEvidence {...evidence} /></AccordionDetails>
        </Accordion>
    );
    return (
        <Paper variant='outlined' component='section' aria-labelledby={id} sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1 }}>
            <Typography id={id} variant='h6' component='h2'>{title}</Typography>
            <ChecklistEvidence {...evidence} />
        </Paper>
    );
};
