// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { GoalItemPicker } from '../../Goals/Tree/GoalItemPicker';
import type { GoalItems } from '../../Goals/Tree/useGoalItems';
import type { ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import { CloseSupplyDrive } from './Closing/Closing';
import { CopyOpenList } from './CopyOpenList';
import type { SupplyDriveRow } from './Listing/Listing';
import { AddSupplyNeed } from './Needs/Adding/Adding';
import { SupplyLine } from './SupplyLine';
import { supplyDriveText } from './supplyDriveText';
import { isAmount, isItemId, maxAmount } from './supplyInput';
import { useSubmissionId } from './useSubmissionId';
import { useSupplyCommand } from './useSupplyCommand';
import '../../Goals/Goals.css';

interface SupplyDriveCardProps {
    workspaceId: Guid;
    drive: SupplyDriveRow;
    members: GroupMemberRow[];
    itemNames: ItemNames;
    catalog: GoalItems;
    refresh: () => Promise<unknown>;
}

const AddLineForm = ({ workspaceId, driveId, catalog, refresh }: {
    workspaceId: Guid; driveId: Guid; catalog: GoalItems; refresh: () => Promise<unknown>;
}) => {
    const text = useTranslation(supplyDriveText);
    const [itemId, setItemId] = useState('');
    const [amount, setAmount] = useState('');
    const needId = useSubmissionId();
    const [add, setAdd] = AddSupplyNeed.use();
    const { busy, error, run } = useSupplyCommand(refresh);
    const submit = async () => {
        setAdd({ workspaceId, driveId, needId: needId.id, itemId: Number(itemId), amount: Number(amount) });
        if (await run(() => add.execute(), needId)) {
            setItemId('');
            setAmount('');
        }
    };
    const pick = (value: string) => {
        setItemId(value);
        needId.edited();
    };
    return <fieldset className='groups-fieldset agenda-stack' disabled={busy}>
        <legend>{text.addLine}</legend>
        <GoalItemPicker catalog={catalog} itemId={itemId} onPick={pick} />
        <div className='groups-actions'>
            <LabeledTextInput label={text.itemId} type='number' min={1} inputMode='numeric' width='10em' value={itemId} onChange={pick} />
            <LabeledTextInput label={text.amount} type='number' min={1} max={maxAmount} inputMode='numeric' width='8em'
                value={amount} onChange={value => { setAmount(value); needId.edited(); }} />
            <Button variant='solid' disabled={busy || !isItemId(itemId) || !isAmount(amount)} onClick={() => void submit()}>{text.add}</Button>
        </div>
        {error && <p role='alert'>{error}</p>}
    </fieldset>;
};

export const SupplyDriveCard = ({ workspaceId, drive, members, itemNames, catalog, refresh }: SupplyDriveCardProps) => {
    const text = useTranslation(supplyDriveText);
    const format = useMessageFormat();
    const [confirm] = useConfirmationDialog();
    const [close, setClose] = CloseSupplyDrive.use();
    const { busy, error, run } = useSupplyCommand(refresh);
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(drive.date));
    const closeDrive = async () => {
        if (await confirm(text.confirmCloseTitle, text.confirmClose, DialogButtons.YesNo) !== DialogResult.Yes) return;
        setClose({ workspaceId, driveId: drive.id });
        await run(() => close.execute());
    };
    return <Surface className='agenda-panel supply-drive'>
        <h2 className='agenda-heading'>{drive.name}</h2>
        <p className='agenda-text agenda-secondary'>{date}{drive.closed && ` · ${text.closed}`}</p>
        {!drive.closed && drive.lines.length > 0 && <>
            <p className='agenda-text agenda-text--small agenda-secondary'>{text.ownScope}</p>
            {members.length === 0 && <p className='agenda-text'>{text.noMembers}{' '}
                <AtlasLink to={`/groups/members?workspace=${workspaceId}`}>{text.addMembers}</AtlasLink></p>}
        </>}
        <ul className='groups-list'>{drive.lines.map(line => <SupplyLine key={line.need.id.toString()} workspaceId={workspaceId}
            driveId={drive.id} closed={drive.closed} line={line} members={members} itemNames={itemNames} refresh={refresh} />)}</ul>
        {!drive.closed && <>
            <AddLineForm workspaceId={workspaceId} driveId={drive.id} catalog={catalog} refresh={refresh} />
            {drive.lines.length > 0 && <CopyOpenList drive={drive} members={members} itemNames={catalog.names} />}
            <div><Button variant='outline' disabled={busy} onClick={() => void closeDrive()}>{text.close}</Button></div>
            {error && <p role='alert'>{error}</p>}
        </>}
    </Surface>;
};
