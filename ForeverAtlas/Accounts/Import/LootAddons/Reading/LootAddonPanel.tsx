// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Chip, Link, Paper, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../../Design/QueryState';
import { ItemLabel, ItemNames, useItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { lootAddonText } from '../lootAddonText';
import { LootAddonEntry, LootAddonHistoryForCharacter } from './Reading';

const adapterName = (source: string) => source === 'gargul' ? 'Gargul' : 'RCLootCouncil Classic';

export const LootHistoryLink = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(lootAddonText);
    return <Chip size='small' variant='outlined' component={RouterLink} clickable to={`/characters/${characterId}?workspace=${workspaceId}#loot-received`} label={text.historyLink} />;
};

export const LootAddonPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(lootAddonText);
    const names = useItemNames(workspaceId);
    const [result] = LootAddonHistoryForCharacter.use({ workspaceId, characterId });
    const entries = result.data.find(row => row.workspaceId.toString() === workspaceId.toString() && row.id.toString() === characterId.toString())?.entries ?? [];
    const reserves = entries.filter(entry => entry.isSoftReserve);
    const { hash } = useLocation();
    const panel = useRef<HTMLDivElement>(null);
    useEffect(() => { if (hash === '#loot-received') panel.current?.scrollIntoView(); }, [characterId, hash]);

    return <Paper ref={panel} component='section' id='loot-received' aria-labelledby='loot-received-title' variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1}>
            <Typography id='loot-received-title' component='h2' variant='h6'>{text.received}</Typography>
            <Typography color='text.secondary'>{text.evidenceOnly}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={entries.length === 0} emptyMessage={text.empty}>
                <LootEntries entries={entries.filter(entry => !entry.isSoftReserve)} names={names} />
                {reserves.length > 0 && <>
                    <Typography component='h3' variant='subtitle1'>{text.reserves}</Typography>
                    <LootEntries entries={reserves} names={names} />
                </>}
            </QueryState>
            <Link component={RouterLink} to={`/settings?workspace=${workspaceId}#import-raid-loot`}>{text.title}</Link>
        </Stack>
    </Paper>;
};

const LootEntries = ({ entries, names }: { entries: LootAddonEntry[]; names: ItemNames }) => {
    const { locale } = useMessageFormat();
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
    if (!entries.length) return null;
    return <Stack component='ul' spacing={0.5} sx={{ my: 0, ps: 2.5 }}>
        {entries.map(entry => <Typography key={entry.recordId} component='li' variant='body2'>
            <ItemLabel itemId={entry.itemId} names={names} />{' — '}
            {[entry.date && date.format(new Date(`${entry.date}T00:00:00Z`)), entry.instance, entry.response, adapterName(entry.source)].filter(Boolean).join(' · ')}
        </Typography>)}
    </Stack>;
};
