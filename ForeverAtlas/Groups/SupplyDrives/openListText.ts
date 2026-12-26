// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate.ts';
import type { GroupMemberRow } from '../Members/GroupMembersStore';
import type { SupplyDriveRow } from './Listing/Listing';
import { supplyDriveText } from './supplyDriveText.ts';

export interface OpenList {
    drive: Pick<SupplyDriveRow, 'name' | 'date' | 'lines'>;
    /** The current members. A forgotten member is not among them and is never named. */
    members: readonly Pick<GroupMemberRow, 'id' | 'label'>[];
    itemNames: ReadonlyMap<number, string>;
    language: 'en' | 'nb';
    withNames: boolean;
}

/** The text to copy to the group: only what is still missing, or nothing at all. It never holds own stock. */
export const openListText = ({ drive, members, itemNames, language, withNames }: OpenList): string => {
    const text = supplyDriveText.forLocale(language);
    const labels = new Map(members.map(member => [member.id.toString(), member.label]));
    const rows = drive.lines.filter(line => line.totals.open > 0).map(({ need, totals }) => {
        const names = withNames ? totals.members.flatMap(member => {
            const label = labels.get(member.memberId.toString());
            return member.promised > 0 && label !== undefined ? [`${label} ${member.promised}`] : [];
        }) : [];
        const row = fillTemplate(text.listRow, {
            item: itemNames.get(need.itemId) ?? fillTemplate(text.item, { item: need.itemId }), open: totals.open, amount: need.amount,
        });
        return names.length > 0 ? row + fillTemplate(text.listPromised, { names: names.join(', ') }) : row;
    });
    if (rows.length === 0) return '';
    const date = new Intl.DateTimeFormat(language, { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(drive.date));
    return [fillTemplate(text.listTitle, { name: drive.name, date }), ...rows].join('\n');
};
