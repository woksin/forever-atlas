// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { IngestContentAnnouncement } from './Ingesting';
import { parseUtcInput } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { stackedFormSx } from '../../../Design/responsive';

/** Manual link entry. Nothing is fetched and no article text is stored: only the link, a short key, dates and scope. */
export const IngestAnnouncementForm = () => {
    const { common, ingest } = useTranslation(contentText);
    const [command] = IngestContentAnnouncement.use();
    const [sourceUrl, setSourceUrl] = useState('');
    const [headlineKey, setHeadlineKey] = useState('');
    const [publishedAt, setPublishedAt] = useState('');
    const [region, setRegion] = useState('');
    const [ruleset, setRuleset] = useState('');
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [saved, setSaved] = useState(false);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        setBusy(true);
        setSaved(false);
        command.sourceUrl = sourceUrl;
        command.headlineKey = headlineKey;
        command.publishedAt = parseUtcInput(publishedAt) as never;
        command.region = region.trim() || 'Unknown';
        command.ruleset = ruleset.trim() || 'Unknown';
        const failure = await runCommand(command, ingest.failed);
        setError(failure);
        if (!failure) {
            setSaved(true);
            setSourceUrl('');
            setHeadlineKey('');
            setPublishedAt('');
        }
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640, ...stackedFormSx }}>
            <Typography variant='body2' color='text.secondary'>
                {ingest.intro}
            </Typography>
            <TextField size='small' label={ingest.sourceLink} type='url' required value={sourceUrl} onChange={e => setSourceUrl(e.target.value)} />
            <TextField size='small' label={ingest.headlineKey} required value={headlineKey} onChange={e => setHeadlineKey(e.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label={ingest.publishedAt} type='datetime-local' value={publishedAt} onChange={e => setPublishedAt(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Box sx={{ display: 'flex', flexDirection: { xs: 'column', sm: 'row' }, gap: 1.5, ...stackedFormSx }}>
                <TextField size='small' label={ingest.region} placeholder={common.unknown} value={region} onChange={e => setRegion(e.target.value)} sx={{ flex: 1 }} />
                <TextField size='small' label={ingest.ruleset} placeholder={common.unknown} value={ruleset} onChange={e => setRuleset(e.target.value)} sx={{ flex: 1 }} />
            </Box>
            <Box><Button type='submit' variant='contained' disabled={busy}>{busy ? common.recording : ingest.submit}</Button></Box>
            {error && <Alert severity='error'>{error}</Alert>}
            {saved && <Alert severity='success' role='status'>{ingest.saved}</Alert>}
        </Box>
    );
};
