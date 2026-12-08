import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { hasDirectLoopbackSession } from '../../../Security/localSession';
import { issueConnectorCredential, revokeConnectorCredential } from './connectorCredentialApi';
import { connectorCredentialText } from './connectorCredentialText';
import './WorkspaceErasure.css';

export const ConnectorCredentialSettings = ({ workspace }: { workspace: string }) => {
    const text = useTranslation(connectorCredentialText);
    const [credential, setCredential] = useState<string | null>(null);
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [revoked, setRevoked] = useState(false);

    if (!hasDirectLoopbackSession()) return null;

    const change = async (revoke: boolean) => {
        setBusy(true);
        setFailed(false);
        setRevoked(false);
        setCredential(null);
        try {
            if (revoke) {
                const success = await revokeConnectorCredential(workspace);
                setRevoked(success);
                setFailed(!success);
            } else {
                const issued = await issueConnectorCredential(workspace);
                setCredential(issued);
                setFailed(issued === null);
            }
        } catch { setFailed(true); }
        finally { setBusy(false); }
    };

    return <div className='workspace-erasure'>
        <h4>{text.heading}</h4>
        <p>{text.help}</p>
        <div className='workspace-erasure__row'>
            <Button variant='outline' onClick={() => void change(false)} disabled={busy}>{text.create}</Button>
            <Button variant='ghost' onClick={() => void change(true)} disabled={busy}>{text.revoke}</Button>
        </div>
        {credential && <>
            <p>{text.keyHelp}</p>
            <LabeledTextInput label={text.key} value={credential} autoComplete='off' readOnly />
            <div><Button variant='ghost' onClick={() => setCredential(null)}>{text.hide}</Button></div>
        </>}
        {revoked && <div role='alert'><Message severity='success' text={text.revoked} live={false} /></div>}
        {failed && <Message severity='error' text={text.failed} />}
    </div>;
};
