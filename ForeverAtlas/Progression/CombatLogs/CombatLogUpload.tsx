import { FormEvent, useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, NumberInput, TextArea } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { combatLogText } from './combatLogText';
import './CombatLogs.css';

const maxBytes = 1024 * 1024 * 1024;
const resultMessages: Record<number, 'queued' | 'duplicate' | 'tooLarge' | 'full'> = {
    202: 'queued', 204: 'duplicate', 413: 'tooLarge', 507: 'full',
};

export const CombatLogUpload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(combatLogText);
    const rulesId = useId();
    const yearId = useId();
    const offsetId = useId();
    const fileInput = useRef<HTMLInputElement>(null);
    const [file, setFile] = useState<File>();
    const [consent, setConsent] = useState(false);
    const [busy, setBusy] = useState(false);
    const [year, setYear] = useState<number | null>(new Date().getFullYear());
    const [offset, setOffset] = useState<number | null>(-new Date().getTimezoneOffset());
    const [rules, setRules] = useState('');
    const [message, setMessage] = useState<typeof resultMessages[number] | 'noRoster' | 'nothingRecognised' | 'contentLimit' | 'rejected'>();

    const yearValid = year !== null && Number.isInteger(year);
    const offsetValid = offset !== null && Number.isInteger(offset);

    const upload = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!file || !consent || busy || !yearValid || !offsetValid) return;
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
                    'X-Combat-Log-Year': String(year),
                    'X-Combat-Log-Offset': String(offset),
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
        <form onSubmit={upload} className='combat-log-upload'>
            <p className='combat-log-upload__text'>{text.privacy}</p>
            <Button variant='outline' disabled={busy} onClick={() => fileInput.current?.click()}>{text.choose}</Button>
            <input ref={fileInput} type='file' hidden accept='.txt,text/plain' onChange={event => {
                setFile(event.target.files?.[0]);
                setConsent(false);
                setMessage(undefined);
            }} />
            {file && <p className='combat-log-upload__text combat-log-upload__file'>{file.name}</p>}
            <div className='combat-log-upload__field'>
                <label htmlFor={yearId}>{text.year}</label>
                <NumberInput id={yearId} required value={year} onChange={setYear} maximumFractionDigits={20} useGrouping={false} invalid={year !== null && !yearValid} disabled={busy} />
            </div>
            <div className='combat-log-upload__field'>
                <label htmlFor={offsetId}>{text.offset}</label>
                <NumberInput id={offsetId} required value={offset} onChange={setOffset} maximumFractionDigits={20} useGrouping={false} invalid={offset !== null && !offsetValid} description={text.offsetHelp} disabled={busy} />
            </div>
            <div className='combat-log-upload__field'>
                <label htmlFor={rulesId}>{text.rules}</label>
                <TextArea id={rulesId} rows={4} value={rules} aria-describedby={`${rulesId}-help`} disabled={busy} onChange={setRules} />
                <span id={`${rulesId}-help`} className='combat-log-upload__help'>{text.rulesHelp}</span>
            </div>
            <Checkbox checked={consent} onChange={setConsent} disabled={!file || busy} label={text.consent} />
            <Button type='submit' disabled={!file || !consent || busy || !yearValid || !offsetValid}>{text.submit}</Button>
            {message && <p role='status' className='combat-log-upload__text'>{text[message]}</p>}
        </form>
    );
};
