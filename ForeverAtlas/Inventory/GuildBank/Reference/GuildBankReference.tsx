// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useState } from 'react';
import { formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemLabel, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { GuildBankInWorkspace, type CharacterGuildBank } from './Reference';
import { guildBankText } from './guildBankText';

export const GuildBankReference = ({ workspaceId, names, characters }: { workspaceId: Guid; names: ItemNames; characters: CharacterNames }) => {
    const text = useTranslation(guildBankText);
    const format = useMessageFormat();
    const [result] = GuildBankInWorkspace.use({ workspaceId });
    const tabs = result.data
        .filter(row => row.workspaceId.toString() === workspaceId.toString())
        .flatMap(({ id, reading }) => reading.tabs.map(tab => ({ id, tab, guild: reading.guildName, viewer: characters.nameOf(id) })))
        .sort((left, right) => left.guild.localeCompare(right.guild, format.locale) || left.viewer.localeCompare(right.viewer, format.locale)
            || left.id.toString().localeCompare(right.id.toString()) || left.tab.tabIndex - right.tab.tabIndex);
    const rows = useRowWindow(tabs);
    return <Panel title={text.title}>
        <p className='text-[length:var(--cratis-font-size-sm)] text-[color:var(--cratis-text-color-secondary)]'>{text.notice}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={tabs.length === 0} emptyMessage={text.noTabs}>
            <div className='grid gap-[4px] [overflow-wrap:anywhere]'>
                {rows.shown.map(({ id, tab, guild, viewer }) => <GuildBankTab key={`${id}:${guild}:${tab.tabIndex}`}
                    tab={tab} guild={guild} viewer={viewer} names={names} startsOpen={tabs.length === 1} />)}
            </div>
            <RowWindowFooter rows={rows} />
        </QueryState>
    </Panel>;
};

const GuildBankTab = ({ tab, guild, viewer, names, startsOpen }: { tab: CharacterGuildBank['reading']['tabs'][number]; guild: string; viewer: string; names: ItemNames; startsOpen: boolean }) => {
    const text = useTranslation(guildBankText);
    const format = useMessageFormat();
    const [open, setOpen] = useState(startsOpen);
    return <details open={open} onToggle={event => setOpen(event.currentTarget.open)}>
        <summary>{format.fill(text.tab, { guild, tab: tab.name, viewer, age: formatRelative(tab.observedAt, undefined, format.locale) })}</summary>
        {open && (tab.stacks.length === 0 ?
            <p className='text-[length:var(--cratis-font-size-sm)] text-[color:var(--cratis-text-color-secondary)]'>{text.emptyTab}</p> :
            <ul className='my-[4px]' role='list'>
                {tab.stacks.map(stack => <li key={stack.slot}>
                    {names.has(stack.itemId) ? <><ItemLabel itemId={stack.itemId} names={names} /> ({format.fill(text.itemId, { id: stack.itemId })})</>
                        : format.fill(text.itemId, { id: stack.itemId })} · {format.fill(text.quantity, { count: stack.quantity })}
                </li>)}
            </ul>)}
    </details>;
};
