// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemLabel, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { outgoingMailText } from '../outgoingMailText';
import { type InTransitMail, MailInTransitForWorkspace } from './Transit';
import { scrollTableSx } from '../../../Design/responsive';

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
            <Alert severity='info' variant='outlined'>{text.notice}</Alert>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.title} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {[text.item, text.quantity, text.sender, text.status, text.sentAt].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {rows.map(({ itemId, quantity, recipient, mail }) => (
                            <TableRow key={`${mail.senderId}:${mail.recordId}:${itemId}`}>
                                <TableCell component='th' scope='row'>{names.has(itemId) ? <ItemLabel itemId={itemId} names={names} /> : format.fill(text.itemFallback, { id: itemId })}</TableCell>
                                <TableCell>{quantity.toLocaleString(format.locale)}</TableCell>
                                <TableCell>{mail.senderName}</TableCell>
                                <TableCell>{format.fill(text.inMailTo, { recipient })}</TableCell>
                                <TableCell>{format.instant(mail.sentAt)}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </Panel>
    );
};
