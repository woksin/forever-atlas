import { withViewModel } from '@cratis/arc.react.mvvm';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { SetLanAccess } from './Access/Access';
import { LocalPairingStatus, PairedDeviceSummary } from './Listing/Listing';
import { RevokeDevice } from './Revoking/Revoking';
import { DevicePairingSettingsViewModel } from './DevicePairingSettingsViewModel';
import { pairingText } from './pairingText';
import './DevicePairingSettings.css';

export const DevicePairingSettings = withViewModel<DevicePairingSettingsViewModel>(DevicePairingSettingsViewModel, ({ viewModel }) => {
    const text = useTranslation(pairingText);
    const format = useMessageFormat();
    const [result, refresh] = LocalPairingStatus.use();
    const [access] = SetLanAccess.use();
    const [revoke] = RevokeDevice.use();
    const [confirm] = useConfirmationDialog();
    const { busy, failure, code } = viewModel;
    const status = result.data;
    const messages = { failed: text.failed, restrictionNotSaved: text.restrictionNotSaved };

    const changeAccess = () => viewModel.changeAccess(status.enabled, access, refresh, messages);

    const remove = async (device: PairedDeviceSummary) => {
        const answer = await confirm(text.revoke, format.fill(text.confirmRevoke, { name: device.name }), DialogButtons.YesNo);
        if (answer === DialogResult.Yes) await viewModel.revoke(device.id, revoke, refresh, messages);
    };

    const issue = () => viewModel.issueCode(messages);

    return <QueryState {...result} hasData={result.hasData}>
        {status?.lanUrl ? <div className='device-pairing'>
            {status.allowInsecureLan && <Message severity='error' text={text.insecureLanWarning} />}
            <div role='alert'><Message severity='warn' text={text.lanWarning} live={false} /></div>
            <p className='device-pairing__url'>{text.lanUrl}: {status.lanUrl}</p>
            <Button variant='outline' disabled={busy} onClick={changeAccess}>{status.enabled ? text.disable : text.enable}</Button>
            {!status.enabled && <p className='device-pairing__text'>{text.disabled}</p>}
            {status.enabled && (status.canCreateCode
                ? <Button variant='outline' disabled={busy} onClick={issue}>{text.createCode}</Button>
                : <p className='device-pairing__text'>{text.limit}</p>)}
            {status.enabled && code && <Message severity='info'>
                <p className='device-pairing__text'>{text.codeHelp}</p>
                <code className='device-pairing__code'>{code}</code>
            </Message>}
            <Button variant='ghost' disabled={busy || result.isPerforming} onClick={() => viewModel.reload(refresh, messages)}>{text.refresh}</Button>
            {status.devices.length === 0 ? <p className='device-pairing__text'>{text.empty}</p> : <ul className='device-pairing__devices'>
                {status.devices.map(device => <li key={String(device.id)} className='device-pairing__device'>
                    <div className='device-pairing__device-details'>
                        <span className='device-pairing__device-name'>{device.name}</span>
                        <span className='device-pairing__device-meta'>
                            {format.fill(text.created, { when: format.instant(device.createdAt) })}<br />
                            {format.fill(text.lastSeen, { when: format.instant(device.lastSeenAt) })}<br />
                            {format.fill(text.expires, { when: format.instant(device.expiresAt) })}
                        </span>
                    </div>
                    <Button variant='ghost' tone='critical' aria-label={`${text.revoke}: ${device.name}`} disabled={busy} onClick={() => remove(device)}>{text.revoke}</Button>
                </li>)}
            </ul>}
            {failure && <Message severity='error' text={failure} />}
        </div> : <p className='device-pairing__text'>{text.notConfigured}</p>}
    </QueryState>;
});
