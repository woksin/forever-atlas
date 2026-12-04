// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, IconButton, MenuItem, TextField, Typography } from '@mui/material';
import { MdAdd, MdClose } from 'react-icons/md';
import { Guid } from '@cratis/fundamentals';
import { ProposeContentFact } from './Proposing';
import { ConfidenceClass } from '../../ConfidenceClass';
import { ContentFactKind } from '../../ContentFactKind';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { confidenceClassLabels, factKindLabels, parseUtcInput, subjectKindLabels } from '../../labels';
import { runCommand } from '../../runCommand';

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
        const failure = await runCommand(command, 'The fact could not be proposed.');
        setError(failure);
        if (!failure) {
            setSaved(true);
            setAssertion('');
            setSubjects([{ kind: ContentSubjectKind.item, key: '' }]);
        }
        setBusy(false);
    };

    if (announcements.length === 0) {
        return <Typography color='text.secondary'>Record a source link first; every fact cites one.</Typography>;
    }

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640 }}>
            <TextField select size='small' label='Source' required value={announcementId} onChange={e => setAnnouncementId(e.target.value)}>
                {announcements.map(option => <MenuItem key={option.id} value={option.id}>{option.label}</MenuItem>)}
            </TextField>
            <Box sx={{ display: 'flex', gap: 1.5 }}>
                <TextField select size='small' label='Kind' value={kind} onChange={e => setKind(Number(e.target.value))} sx={{ flex: 1 }}>
                    {enumOptions(factKindLabels).map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
                </TextField>
                <TextField select size='small' label='Your confidence' value={confidence} onChange={e => setConfidence(Number(e.target.value))} sx={{ flex: 1 }}>
                    {enumOptions(confidenceClassLabels).map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
                </TextField>
            </Box>
            <TextField size='small' label='Assertion (one short statement)' required value={assertion} onChange={e => setAssertion(e.target.value)} slotProps={{ htmlInput: { maxLength: 200 } }} />
            <TextField size='small' label='Effective at (UTC), if stated' type='datetime-local' value={effectiveAt} onChange={e => setEffectiveAt(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Typography variant='subtitle2' component='h3'>Affected subjects</Typography>
            {subjects.map((subject, index) => (
                <Box key={index} sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                    <TextField select size='small' label='Type' value={subject.kind} onChange={e => updateSubject(index, { kind: Number(e.target.value) })} sx={{ width: 150 }}>
                        {enumOptions(subjectKindLabels).map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label='Identifier' required={index === 0} value={subject.key} onChange={e => updateSubject(index, { key: e.target.value })} sx={{ flex: 1 }} />
                    <IconButton aria-label='Remove subject' size='small' disabled={subjects.length === 1} onClick={() => setSubjects(current => current.filter((_, i) => i !== index))}><MdClose /></IconButton>
                </Box>
            ))}
            <Box><Button size='small' startIcon={<MdAdd />} onClick={() => setSubjects(current => [...current, { kind: ContentSubjectKind.item, key: '' }])}>Add subject</Button></Box>
            <Box><Button type='submit' variant='contained' disabled={busy || !announcementId}>{busy ? 'Proposing…' : 'Propose fact'}</Button></Box>
            {error && <Alert severity='error'>{error}</Alert>}
            {saved && <Alert severity='success'>Fact proposed as tentative. It drives nothing until it is verified.</Alert>}
        </Box>
    );
};
