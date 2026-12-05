import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Container, Stack, TextField, Typography } from '@mui/material';
import { LocaleSetting } from '../../Settings/Display/LocaleSetting';
import { exchangePairingCode } from './pairingApi';
import { pairingText } from './pairingText';

enum Failure { Refused, Locked, Unavailable }

export const PairDeviceScreen = () => {
    const text = useTranslation(pairingText);
    const [name, setName] = useState('');
    const [code, setCode] = useState('');
    const [busy, setBusy] = useState(false);
    const [failure, setFailure] = useState<Failure>();
    const messages = { [Failure.Refused]: text.refused, [Failure.Locked]: text.locked, [Failure.Unavailable]: text.unavailable };

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (busy) return;
        setBusy(true);
        setFailure(undefined);
        try {
            const status = await exchangePairingCode(name.trim(), code);
            if (status === 204) {
                window.location.reload();
                return;
            }
            setFailure(status === 429 ? Failure.Locked : status === 403 ? Failure.Refused : Failure.Unavailable);
        } catch { setFailure(Failure.Unavailable); }
        finally {
            setCode('');
            setBusy(false);
        }
    };

    return <Container component='main' maxWidth='sm' sx={{ py: 4 }}>
        <Stack spacing={2}>
            <Typography component='h1' variant='h4'>{text.pairHeading}</Typography>
            <LocaleSetting />
            <Typography>{text.pairHelp}</Typography>
            <Alert severity='warning'>{text.lanWarning}</Alert>
            <Stack component='form' spacing={2} onSubmit={submit} autoComplete='off'>
                <TextField required label={text.name} value={name} onChange={event => setName(event.target.value)}
                    slotProps={{ htmlInput: { maxLength: 64 } }} />
                <TextField required label={text.code} value={code} onChange={event => setCode(event.target.value)} autoComplete='off'
                    slotProps={{ htmlInput: { inputMode: 'numeric', pattern: '[0-9]{8}', maxLength: 8 } }} />
                <Button type='submit' variant='contained' disabled={busy}>{text.submit}</Button>
            </Stack>
            {failure !== undefined && <Alert severity='error'>{messages[failure]}</Alert>}
        </Stack>
    </Container>;
};
