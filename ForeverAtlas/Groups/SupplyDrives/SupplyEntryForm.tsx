// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import { HandInSupply } from './HandIns/Recording/Recording';
import { PromiseSupply } from './Promises/Recording/Recording';
import { supplyDriveText } from './supplyDriveText';
import { isAmount, maxAmount } from './supplyInput';
import { useSubmissionId } from './useSubmissionId';
import { useSupplyCommand } from './useSupplyCommand';

interface SupplyEntryFormProps {
    workspaceId: Guid;
    driveId: Guid;
    needId: Guid;
    members: GroupMemberRow[];
    refresh: () => Promise<unknown>;
}

export const SupplyEntryForm = ({ workspaceId, driveId, needId, members, refresh }: SupplyEntryFormProps) => {
    const text = useTranslation(supplyDriveText);
    const [member, setMember] = useState('');
    const [amount, setAmount] = useState('');
    // A promise and a hand-in are different entries, so each keeps its own id.
    const promiseId = useSubmissionId();
    const handInId = useSubmissionId();
    const [promise, setPromise] = PromiseSupply.use();
    const [handIn, setHandIn] = HandInSupply.use();
    const { busy, error, run } = useSupplyCommand(refresh);
    const memberId = members.find(row => row.id.toString() === member)?.id;
    const ready = !busy && !!memberId && isAmount(amount);
    const edited = () => {
        promiseId.edited();
        handInId.edited();
    };
    const promiseSupply = async () => {
        if (!memberId) return;
        setPromise({ workspaceId, driveId, needId, memberId, entryId: promiseId.id, amount: Number(amount) });
        if (await run(() => promise.execute(), promiseId)) setAmount('');
    };
    const handInSupply = async () => {
        if (!memberId) return;
        setHandIn({ workspaceId, driveId, needId, memberId, entryId: handInId.id, amount: Number(amount) });
        if (await run(() => handIn.execute(), handInId)) setAmount('');
    };
    return <fieldset className='groups-fieldset' disabled={busy}>
        <div className='groups-actions'>
            <LabeledDropdown label={text.member} value={memberId ? member : ''} disabled={busy}
                onChange={value => { setMember(value); edited(); }}
                options={[{ value: '', label: text.choose }, ...members.map(row => ({ value: row.id.toString(), label: row.label }))]} />
            <LabeledTextInput label={text.amount} type='number' min={1} max={maxAmount} inputMode='numeric' width='8em'
                value={amount} onChange={value => { setAmount(value); edited(); }} />
            <Button variant='solid' disabled={!ready} onClick={() => void promiseSupply()}>{text.promise}</Button>
            <Button variant='outline' disabled={!ready} onClick={() => void handInSupply()}>{text.handIn}</Button>
        </div>
        {error && <p role='alert'>{error}</p>}
    </fieldset>;
};
