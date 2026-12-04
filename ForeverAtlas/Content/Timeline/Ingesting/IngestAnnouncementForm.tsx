// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { IngestContentAnnouncement } from './Ingesting';
import { parseUtcInput } from '../../labels';
import { runCommand } from '../../runCommand';

/** Manual link entry. Nothing is fetched and no article text is stored: only the link, a short key, dates and scope. */
export const IngestAnnouncementForm = () => {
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
        const failure = await runCommand(command, 'The source link could not be recorded.');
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
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640 }}>
            <Typography variant='body2' color='text.secondary'>
                Record a source link. The page is not fetched and its text is not stored; write a short key of your own for the headline.
            </Typography>
            <TextField size='small' label='Source link' type='url' required value={sourceUrl} onChange={e => setSourceUrl(e.target.value)} />
            <TextField size='small' label='Headline key (short, your own words)' required value={headlineKey} onChange={e => setHeadlineKey(e.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label='Published at (UTC), if known' type='datetime-local' value={publishedAt} onChange={e => setPublishedAt(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Box sx={{ display: 'flex', gap: 1.5 }}>
                <TextField size='small' label='Region' placeholder='Unknown' value={region} onChange={e => setRegion(e.target.value)} sx={{ flex: 1 }} />
                <TextField size='small' label='Ruleset' placeholder='Unknown' value={ruleset} onChange={e => setRuleset(e.target.value)} sx={{ flex: 1 }} />
            </Box>
            <Box><Button type='submit' variant='contained' disabled={busy}>{busy ? 'Recording…' : 'Record source link'}</Button></Box>
            {error && <Alert severity='error'>{error}</Alert>}
            {saved && <Alert severity='success'>Source link recorded. Propose a fact that cites it.</Alert>}
        </Box>
    );
};
