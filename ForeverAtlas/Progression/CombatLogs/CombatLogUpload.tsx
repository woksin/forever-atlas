import { FormEvent, useState } from 'react';
import { Box, Button, Checkbox, FormControlLabel, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { combatLogText } from './combatLogText';

const maxBytes = 1024 * 1024 * 1024;
const resultMessages: Record<number, 'queued' | 'duplicate' | 'tooLarge' | 'full'> = {
    202: 'queued', 204: 'duplicate', 413: 'tooLarge', 507: 'full',
};

export const CombatLogUpload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(combatLogText);
    const [file, setFile] = useState<File>();
    const [consent, setConsent] = useState(false);
    const [busy, setBusy] = useState(false);
    const [year, setYear] = useState(String(new Date().getFullYear()));
    const [offset, setOffset] = useState(String(-new Date().getTimezoneOffset()));
    const [rules, setRules] = useState('');
    const [message, setMessage] = useState<typeof resultMessages[number] | 'noRoster' | 'nothingRecognised' | 'contentLimit' | 'rejected'>();

    const upload = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!file || !consent || busy) return;
        setConsent(false);
        if (file.size > maxBytes) { setMessage('tooLarge'); return; }
        setBusy(true);
        setMessage(undefined);
        try {
            const response = await fetch(`/api/progression/combat-logs/${workspaceId}/upload`, {
                method: 'POST', mode: 'same-origin', cache: 'no-store', body: file,
                headers: {
                    'Content-Type': 'application/octet-stream',
                    'X-Combat-Log-Consent': 'yes',
                    'X-Combat-Log-Year': year,
                    'X-Combat-Log-Offset': offset,
                    'X-Combat-Log-Rules': rules.split(/\r?\n/).map(line => line.trim().replace(/\s+/g, ' ')).filter(Boolean).join(';'),
                },
            });
            if (response.status === 413) {
                const problem: unknown = await response.json().catch(() => null);
                const contentLimit = problem !== null && typeof problem === 'object' && 'limit' in problem && problem.limit === 'contents';
                setMessage(contentLimit ? 'contentLimit' : 'tooLarge');
            } else if (response.status === 422) {
                const problem = await response.json().catch(() => null);
                setMessage(problem?.reason === 'nothingRecognised' ? 'nothingRecognised' : 'noRoster');
            } else {
                setMessage(resultMessages[response.status] ?? 'rejected');
            }
        } catch {
            setMessage('rejected');
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box component='form' onSubmit={upload} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, alignItems: 'flex-start' }}>
            <Typography variant='body2'>{text.privacy}</Typography>
            <Button component='label' variant='outlined' disabled={busy}>
                {text.choose}
                <input type='file' hidden accept='.txt,text/plain' onChange={event => {
                    setFile(event.target.files?.[0]);
                    setConsent(false);
                    setMessage(undefined);
                }} />
            </Button>
            {file && <Typography variant='body2' sx={{ overflowWrap: 'anywhere' }}>{file.name}</Typography>}
            <TextField required size='small' type='number' label={text.year} value={year} onChange={event => setYear(event.target.value)} disabled={busy} />
            <TextField required size='small' type='number' label={text.offset} value={offset} helperText={text.offsetHelp} onChange={event => setOffset(event.target.value)} disabled={busy} />
            <TextField multiline maxRows={8} fullWidth size='small' label={text.rules} value={rules} helperText={text.rulesHelp} onChange={event => setRules(event.target.value)} disabled={busy} />
            <FormControlLabel control={<Checkbox checked={consent} onChange={event => setConsent(event.target.checked)} disabled={!file || busy} />} label={text.consent} />
            <Button type='submit' variant='contained' disabled={!file || !consent || busy}>{text.submit}</Button>
            {message && <Typography role='status' variant='body2'>{text[message]}</Typography>}
        </Box>
    );
};
