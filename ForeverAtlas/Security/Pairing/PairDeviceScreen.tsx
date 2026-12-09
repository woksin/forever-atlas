import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { LocaleSetting } from '../../Settings/Display/LocaleSetting';
import { exchangePairingCode } from './pairingApi';
import { pairingText } from './pairingText';
import './PairDeviceScreen.css';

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

    return <main className='pair-device'>
        <h1 className='pair-device__title'>{text.pairHeading}</h1>
        <LocaleSetting />
        <p className='pair-device__text'>{text.pairHelp}</p>
        <div role='alert'><Message severity='warn' text={text.lanWarning} live={false} /></div>
        <form className='pair-device__form' onSubmit={submit} autoComplete='off'>
            <LabeledTextInput required label={text.name} value={name} onChange={value => setName(value)} maxLength={64} />
            <LabeledTextInput required label={text.code} value={code} onChange={value => setCode(value)} autoComplete='off'
                inputMode='numeric' pattern='[0-9]{8}' maxLength={8} />
            <Button type='submit' disabled={busy}>{text.submit}</Button>
        </form>
        {failure !== undefined && <Message severity='error' text={messages[failure]} />}
    </main>;
};
