// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, IconButton, MenuItem, TextField, Typography } from '@mui/material';
import { MdAdd, MdClose } from 'react-icons/md';
import { Guid } from '@cratis/fundamentals';
import { ProposeContentFact } from './Proposing';
import { ConfidenceClass } from '../../ConfidenceClass';
import { ContentFactKind } from '../../ContentFactKind';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { confidenceClassLabels, factKindLabels, parseUtcInput, subjectKindLabels } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { stackedFormSx } from '../../../Design/responsive';

export interface AnnouncementOption {
    id: string;
    label: string;
}

interface SubjectDraft {
    kind: ContentSubjectKind;
    key: string;
}

const enumOptions = <T extends number>(labels: Record<T, string>) =>
    (Object.entries(labels) as [string, string][]).map(([value, label]) => ({ value: Number(value) as T, label }));

/** Proposes a structured fact citing a recorded source link. The fact stays tentative until someone verifies it. */
export const ProposeFactForm = ({ announcements }: { announcements: AnnouncementOption[] }) => {
    const { common, labels, propose } = useTranslation(contentText);
    const [command] = ProposeContentFact.use();
    const [announcementId, setAnnouncementId] = useState('');
    const [kind, setKind] = useState<ContentFactKind>(ContentFactKind.hotfix);
    const [assertion, setAssertion] = useState('');
    const [effectiveAt, setEffectiveAt] = useState('');
    const [confidence, setConfidence] = useState<ConfidenceClass>(ConfidenceClass.medium);
    const [subjects, setSubjects] = useState<SubjectDraft[]>([{ kind: ContentSubjectKind.item, key: '' }]);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [saved, setSaved] = useState(false);

    const updateSubject = (index: number, change: Partial<SubjectDraft>) =>
        setSubjects(current => current.map((subject, i) => (i === index ? { ...subject, ...change } : subject)));

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!announcementId) return;
        setBusy(true);
        setSaved(false);
        command.announcementId = Guid.parse(announcementId);
        command.kind = kind;
        command.assertion = assertion;
        command.subjects = subjects.filter(subject => subject.key.trim()).map(subject => ({ kind: subject.kind, key: subject.key.trim() })) as never;
        command.proposedEffectiveAt = parseUtcInput(effectiveAt) as never;
        command.confidence = confidence;
        const failure = await runCommand(command, propose.failed);
        setError(failure);
        if (!failure) {
            setSaved(true);
            setAssertion('');
            setSubjects([{ kind: ContentSubjectKind.item, key: '' }]);
        }
        setBusy(false);
    };

    if (announcements.length === 0) {
        return <Typography color='text.secondary'>{propose.needSource}</Typography>;
    }

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640, ...stackedFormSx }}>
            <TextField select size='small' label={propose.source} required value={announcementId} onChange={e => setAnnouncementId(e.target.value)}>
                {announcements.map(option => <MenuItem key={option.id} value={option.id}>{option.label}</MenuItem>)}
            </TextField>
            <Box sx={{ display: 'flex', flexDirection: { xs: 'column', sm: 'row' }, gap: 1.5, ...stackedFormSx }}>
                <TextField select size='small' label={propose.kind} value={kind} onChange={e => setKind(Number(e.target.value))} sx={{ flex: 1 }}>
                    {enumOptions(factKindLabels(labels.factKind)).map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={propose.confidence} value={confidence} onChange={e => setConfidence(Number(e.target.value))} sx={{ flex: 1 }}>
                    {enumOptions(confidenceClassLabels(labels.confidenceClass)).map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
                </TextField>
            </Box>
            <TextField size='small' label={propose.assertion} required value={assertion} onChange={e => setAssertion(e.target.value)} slotProps={{ htmlInput: { maxLength: 200 } }} />
            <TextField size='small' label={propose.effectiveAt} type='datetime-local' value={effectiveAt} onChange={e => setEffectiveAt(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Typography variant='subtitle2' component='h3'>{propose.subjects}</Typography>
            {subjects.map((subject, index) => (
                <Box key={index} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <TextField select size='small' label={propose.type} value={subject.kind} onChange={e => updateSubject(index, { kind: Number(e.target.value) })} sx={{ width: { xs: '100%', sm: 150 } }}>
                        {enumOptions(subjectKindLabels(labels.subjectKind)).map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label={propose.identifier} required={index === 0} value={subject.key} onChange={e => updateSubject(index, { key: e.target.value })} sx={{ flex: 1 }} />
                    <IconButton aria-label={propose.removeSubject} size='small' disabled={subjects.length === 1} onClick={() => setSubjects(current => current.filter((_, i) => i !== index))}><MdClose /></IconButton>
                </Box>
            ))}
            <Box><Button size='small' startIcon={<MdAdd />} onClick={() => setSubjects(current => [...current, { kind: ContentSubjectKind.item, key: '' }])}>{propose.addSubject}</Button></Box>
            <Box><Button type='submit' variant='contained' disabled={busy || !announcementId}>{busy ? common.proposing : propose.submit}</Button></Box>
            {error && <Alert severity='error'>{error}</Alert>}
            {saved && <Alert severity='success' role='status'>{propose.saved}</Alert>}
        </Box>
    );
};
