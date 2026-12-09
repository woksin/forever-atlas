// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Panel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemLabel, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { outgoingMailText } from '../outgoingMailText';
import { type InTransitMail, MailInTransitForWorkspace } from './Transit';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import '../../inventory.css';

const matchesCharacter = (mail: InTransitMail, characterId?: string) =>
    !characterId || mail.senderId.toString() === characterId || mail.recipientId?.toString() === characterId;

export const InTransitSection = ({ tab, workspaceId, names, characterId, search }: {
    tab: string; workspaceId: Guid; names: ItemNames; characterId?: string; search: string;
}) => {
    const visible = tab === 'all' || tab === 'mail';
    const [result] = MailInTransitForWorkspace.when(visible).use({ workspaceId });
    const text = useTranslation(outgoingMailText);
    const format = useMessageFormat();
    if (!visible) return null;

    const wanted = search.trim().toLocaleLowerCase(format.locale);
    const rows = result.data
        .filter(mail => matchesCharacter(mail, characterId))
        .flatMap(mail => {
            const recipient = mail.recipientRealm ? `${mail.recipientName}-${mail.recipientRealm}` : mail.recipientName;
            return mail.items
                .filter(item => [recipient, mail.senderName, item.itemId.toString(), names.get(item.itemId)?.name]
                    .some(value => value?.toLocaleLowerCase(format.locale).includes(wanted)))
                .map(item => ({ ...item, recipient, mail }));
        });
    if (rows.length === 0) return null;

    return (
        <Panel title={text.title}>
            <div role='alert'><Message severity='info' live={false} text={text.notice} /></div>
            <Surface as='div' className='inventory-surface inventory-surface--flush'>
                <NativeCardTable aria-label={text.title}>
                    <thead>
                        <tr>
                            {[text.item, text.quantity, text.sender, text.status, text.sentAt].map(heading => <th scope='col' key={heading}>{heading}</th>)}
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map(({ itemId, quantity, recipient, mail }) => (
                            <tr key={`${mail.senderId}:${mail.recordId}:${itemId}`}>
                                <th scope='row'>{names.has(itemId) ? <ItemLabel itemId={itemId} names={names} /> : format.fill(text.itemFallback, { id: itemId })}</th>
                                <td>{quantity.toLocaleString(format.locale)}</td>
                                <td>{mail.senderName}</td>
                                <td>{format.fill(text.inMailTo, { recipient })}</td>
                                <td>{format.instant(mail.sentAt)}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            </Surface>
        </Panel>
    );
};
