// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, IconButton, MenuItem, TextField, Typography } from '@mui/material';
import { MdAdd, MdClose } from 'react-icons/md';
import { ProposeKnowledgeCorrection } from './KnowledgeCorrections';
import { CorrectionEvidenceKind } from '../CorrectionEvidenceKind';
import { evidenceKindLabels } from '../labels';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { subjectKindLabels } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { stackedFormSx } from '../../../Design/responsive';

interface EvidenceDraft {
    kind: CorrectionEvidenceKind;
    value: string;
}

const emptyEvidence = (): EvidenceDraft => ({ kind: CorrectionEvidenceKind.link, value: '' });
const proposer = 'Local reviewer';

/** Proposes a corrected value for one field of a catalog row. It stays proposed until a reviewer decides. */
export const ProposeCorrectionForm = () => {
    const { common, labels, corrections: text } = useTranslation(contentText);
    const { selected } = useSelectedWorkspace();
    const [command] = ProposeKnowledgeCorrection.use();
    const [kind, setKind] = useState<ContentSubjectKind>(ContentSubjectKind.item);
    const [key, setKey] = useState('');
    const [fieldKey, setFieldKey] = useState('name');
    const [value, setValue] = useState('');
    const [evidence, setEvidence] = useState<EvidenceDraft[]>([emptyEvidence()]);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [saved, setSaved] = useState(false);

    const updateEvidence = (index: number, change: Partial<EvidenceDraft>) =>
        setEvidence(current => current.map((item, i) => (i === index ? { ...item, ...change } : item)));

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!selected) return;
        setBusy(true);
        setSaved(false);
        command.workspaceId = selected.id;
        command.target = { kind, key: key.trim() } as never;
        command.fieldKey = fieldKey;
        command.proposedValue = value;
        command.evidence = evidence.filter(item => item.value.trim()).map(item => ({ kind: item.kind, value: item.value.trim() })) as never;
        command.proposer = proposer;
        const failure = await runCommand(command, text.proposeFailed);
        setError(failure);
        if (!failure) {
            setSaved(true);
            setValue('');
            setEvidence([emptyEvidence()]);
        }
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640, ...stackedFormSx }}>
            <Typography variant='h6' component='h2'>{text.proposeTitle}</Typography>
            <Box sx={{ display: 'flex', flexDirection: { xs: 'column', sm: 'row' }, gap: 1.5, ...stackedFormSx }}>
                <TextField select size='small' label={text.rowType} value={kind} onChange={e => setKind(Number(e.target.value))} sx={{ width: { xs: '100%', sm: 170 } }}>
                    {(Object.entries(subjectKindLabels(labels.subjectKind)) as [string, string][]).map(([option, label]) => <MenuItem key={option} value={Number(option)}>{label}</MenuItem>)}
                </TextField>
                <TextField size='small' label={text.rowKey} required value={key} onChange={e => setKey(e.target.value)} helperText={text.rowKeyHelp} sx={{ flex: 1 }} />
            </Box>
            <Box sx={{ display: 'flex', flexDirection: { xs: 'column', sm: 'row' }, gap: 1.5, ...stackedFormSx }}>
                <TextField size='small' label={text.field} required value={fieldKey} onChange={e => setFieldKey(e.target.value)} slotProps={{ htmlInput: { maxLength: 40 } }} sx={{ width: { xs: '100%', sm: 170 } }} />
                <TextField size='small' label={text.proposedValue} required value={value} onChange={e => setValue(e.target.value)} slotProps={{ htmlInput: { maxLength: 200 } }} sx={{ flex: 1 }} />
            </Box>
            <Typography variant='subtitle2' component='h3'>{text.evidenceTitle}</Typography>
            {evidence.map((item, index) => (
                <Box key={index} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <TextField select size='small' label={text.type} value={item.kind} onChange={e => updateEvidence(index, { kind: Number(e.target.value) })} sx={{ width: { xs: '100%', sm: 210 } }}>
                        {(Object.entries(evidenceKindLabels(labels.evidenceKind)) as [string, string][]).map(([option, label]) => <MenuItem key={option} value={Number(option)}>{label}</MenuItem>)}
                    </TextField>
                    <TextField
                        size='small'
                        required={index === 0}
                        label={item.kind === CorrectionEvidenceKind.link ? text.linkLabel : text.observationLabel}
                        value={item.value}
                        onChange={e => updateEvidence(index, { value: e.target.value })}
                        slotProps={{ htmlInput: { maxLength: item.kind === CorrectionEvidenceKind.link ? 500 : 300 } }}
                        sx={{ flex: 1 }} />
                    <IconButton aria-label={text.removeEvidence} size='small' disabled={evidence.length === 1} onClick={() => setEvidence(current => current.filter((_, i) => i !== index))}><MdClose /></IconButton>
                </Box>
            ))}
            <Box><Button size='small' startIcon={<MdAdd />} disabled={evidence.length >= 5} onClick={() => setEvidence(current => [...current, emptyEvidence()])}>{text.addEvidence}</Button></Box>
            <Box><Button type='submit' variant='contained' disabled={busy || !selected}>{busy ? common.proposing : text.submit}</Button></Box>
            {error && <Alert severity='error'>{error}</Alert>}
            {saved && <Alert severity='success' role='status'>{text.saved}</Alert>}
        </Box>
    );
};
