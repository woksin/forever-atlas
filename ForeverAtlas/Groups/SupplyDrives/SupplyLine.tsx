// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { formatRelative } from '../../Design/format';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { ItemLabel, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import { VoidSupplyHandIn } from './HandIns/Voiding/Voiding';
import type { SupplyEntryRow, SupplyLineRow } from './Listing/Listing';
import { SupplyEntryKind } from './Listing/SupplyEntryKind';
import { ChangeSupplyNeedAmount } from './Needs/ChangingAmount/ChangingAmount';
import { RemoveSupplyNeed } from './Needs/Removing/Removing';
import { WithdrawSupplyPromise } from './Promises/Withdrawing/Withdrawing';
import { SupplyEntryForm } from './SupplyEntryForm';
import { supplyDriveText } from './supplyDriveText';
import { isAmount } from './supplyInput';
import { supplySentence } from './supplySentence';
import { useSupplyCommand } from './useSupplyCommand';

interface SupplyLineProps {
    workspaceId: Guid;
    driveId: Guid;
    closed: boolean;
    line: SupplyLineRow;
    members: GroupMemberRow[];
    itemNames: ItemNames;
    refresh: () => Promise<unknown>;
}

/** Decorative: the sentence below the bar carries the meaning. Promised amounts are striped, not only coloured. */
const SupplyBar = ({ handedIn, promised, amount }: { handedIn: number; promised: number; amount: number }) => {
    const handed = Math.min(100, handedIn / amount * 100);
    return <div className='supply-bar' aria-hidden='true'>
        <span className='supply-bar__handed' style={{ inlineSize: `${handed}%` }} />
        <span className='supply-bar__promised' style={{ inlineSize: `${Math.min(100 - handed, promised / amount * 100)}%` }} />
    </div>;
};

const LineChanges = ({ workspaceId, driveId, closed, line, members, refresh }: Omit<SupplyLineProps, 'itemNames'>) => {
    const text = useTranslation(supplyDriveText);
    const format = useMessageFormat();
    const needId = line.need.id;
    const [amount, setAmount] = useState('');
    const [withdraw, setWithdraw] = WithdrawSupplyPromise.use();
    const [voidHandIn, setVoidHandIn] = VoidSupplyHandIn.use();
    const [change, setChange] = ChangeSupplyNeedAmount.use();
    const [remove, setRemove] = RemoveSupplyNeed.use();
    const { busy, error, run } = useSupplyCommand(refresh);
    const takeBack = ({ entry }: SupplyEntryRow) => {
        if (entry.kind === SupplyEntryKind.promise) {
            setWithdraw({ workspaceId, driveId, entryId: entry.id });
            void run(() => withdraw.execute());
        } else {
            setVoidHandIn({ workspaceId, driveId, entryId: entry.id });
            void run(() => voidHandIn.execute());
        }
    };
    const changeAmount = async () => {
        setChange({ workspaceId, driveId, needId, amount: Number(amount) });
        if (await run(() => change.execute())) setAmount('');
    };
    return <details className='agenda-details'>
        <summary>{format.fill(text.details, { count: line.entries.length })}</summary>
        <fieldset className='groups-fieldset agenda-stack' disabled={busy}>
            {line.entries.length === 0 ? <p className='agenda-text'>{text.noEntries}</p> : <ul className='groups-list'>{line.entries.map(row => {
                const promise = row.entry.kind === SupplyEntryKind.promise;
                const memberId = row.entry.memberId.toString();
                const label = members.some(member => member.id.toString() === memberId) ? row.label : text.forgotten;
                return <li key={row.entry.id.toString()} className='agenda-inline'>
                    <span>{label} · {promise ? text.promiseKind : text.handInKind} {row.entry.amount}</span>
                    {!closed && <Button variant='ghost' aria-label={`${promise ? text.withdraw : text.void}: ${label} ${row.entry.amount}`}
                        onClick={() => takeBack(row)}>{promise ? text.withdraw : text.void}</Button>}
                </li>;
            })}</ul>}
            {!closed && <>
                <div className='groups-actions'>
                    <LabeledTextInput label={text.newAmount} inputMode='numeric' width='8em'
                        value={amount} onChange={setAmount} />
                    <Button variant='outline' disabled={busy || !isAmount(amount)} onClick={() => void changeAmount()}>{text.changeAmount}</Button>
                    <Button variant='ghost' disabled={busy || line.entries.length > 0} onClick={() => {
                        setRemove({ workspaceId, driveId, needId });
                        void run(() => remove.execute());
                    }}>{text.remove}</Button>
                </div>
                {line.entries.length > 0 && <p className='agenda-text agenda-text--small agenda-secondary'>{text.removeBlocked}</p>}
            </>}
            {error && <p role='alert'>{error}</p>}
        </fieldset>
    </details>;
};

export const SupplyLine = (props: SupplyLineProps) => {
    const { line, closed, itemNames, members } = props;
    const text = useTranslation(supplyDriveText);
    const format = useMessageFormat();
    const stock = line.ownStock;
    const own = () => {
        if (stock?.quantity === undefined || stock.quantity === null || !stock.observedAt) return text.ownUnknown;
        return format.fill(stock.complete ? text.own : text.ownAtLeast,
            { n: stock.quantity, age: formatRelative(stock.observedAt, new Date(), format.locale) });
    };
    return <li className='supply-line'>
        <h3 className='agenda-heading agenda-heading--minor'><ItemLabel itemId={line.need.itemId} names={itemNames} /></h3>
        <SupplyBar handedIn={line.totals.handedIn} promised={line.totals.promised} amount={line.need.amount} />
        <p className='agenda-text'>{supplySentence(line.totals, line.need.amount, format.locale ?? 'en')}</p>
        {!closed && <p className='agenda-text agenda-text--small agenda-secondary'>{own()}</p>}
        {!closed && members.length > 0 && <SupplyEntryForm workspaceId={props.workspaceId} driveId={props.driveId}
            needId={line.need.id} members={members} refresh={props.refresh} />}
        <LineChanges {...props} />
    </li>;
};
