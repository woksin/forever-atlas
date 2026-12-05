// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useAccountRevision } from '../../Inventory/Holdings/useAccountRevision';
import { SavedPlansInWorkspace } from '../../Workshop/Production/Listing/Listing';
import { RaidPrepInWorkspace } from '../../Progression/RaidPrep/Readiness/Readiness';
import { SellPreferencesForWorkspace } from './Preferences/Preferences';
import { SellSettings } from './Preferences/SellSettings';
import { SellDownload } from './Export/SellDownload';
import { SellOrKeep } from './Advisor/Advisor';
import { SellResults } from './Advisor/SellResults';
import { SellDecision } from './Advisor/SellDecision';

export const SellAdvisorPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [selected, setSelected] = useState('');
    const [decision, setDecision] = useState('');
    const [location, setLocation] = useState('');
    const [item, setItem] = useState('');
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [settings] = SellPreferencesForWorkspace.use({ workspaceId });
    const [plans] = SavedPlansInWorkspace.use({ workspaceId });
    const [raid] = RaidPrepInWorkspace.use({ workspaceId });
    const account = useAccountRevision(workspaceId);
    const characterId = characters.data.find(character => character.id.toString() === selected)?.id;
    const request = { workspaceId, characterId };
    const [advice, refresh] = SellOrKeep.use(request);
    const preferences = settings.data[0];
    const holdings = advice.data;
    const marketKeys = [...new Set(holdings.map(row => row.market).filter((market): market is string => !!market))].sort();
    const revision = JSON.stringify([account.revision, preferences, plans.data.map(plan => [plan.id, plan.revision, plan.completedSteps, plan.isArchived]),
        raid.data.map(book => [book.templates, book.checklists.map(checklist => checklist.assignment)])]);
    useRefreshOn(revision, () => { refresh(request); });

    const term = item.trim().toLowerCase();
    const visible = holdings.filter(row => (!decision || String(row.decision) === decision) && (!location || row.location === location) &&
        (!term || row.itemName.toLowerCase().includes(term) || String(row.itemId).includes(term)));

    return <Box sx={{ display: 'grid', gap: 2 }}>
        <Typography variant='h2'>Sell or keep</Typography>
        <Alert severity='info'>Review bag, bank and counted mail snapshots for the selected workspace. A recommendation is not a sale. Verify the exact stack, tradeability and fees in game. Refresh after importing prices or to recheck freshness.</Alert>
        <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
            <TextField select label='Character' value={characterId?.toString() ?? ''} onChange={event => setSelected(event.target.value)} sx={{ minWidth: 200 }}>
                <MenuItem value=''>All characters</MenuItem>
                {characters.data.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>
                    {character.name} · {character.id.toString().slice(0, 8)}
                </MenuItem>)}
            </TextField>
            <TextField select label='Advice' value={decision} onChange={event => setDecision(event.target.value)} sx={{ minWidth: 150 }}>
                <MenuItem value=''>All advice</MenuItem>
                <MenuItem value={String(SellDecision.keep)}>Keep</MenuItem>
                <MenuItem value={String(SellDecision.post)}>Post</MenuItem>
                <MenuItem value={String(SellDecision.vendor)}>Vendor</MenuItem>
                <MenuItem value={String(SellDecision.unknown)}>Unknown</MenuItem>
            </TextField>
            <TextField select label='Stock location' value={location} onChange={event => setLocation(event.target.value)} sx={{ minWidth: 155 }}>
                <MenuItem value=''>All locations</MenuItem>
                <MenuItem value='bags'>Bags</MenuItem><MenuItem value='bank'>Bank</MenuItem><MenuItem value='mail'>Counted mail</MenuItem>
            </TextField>
            <TextField label='Item name or ID' value={item} onChange={event => setItem(event.target.value)} />
            <Button disabled={advice.isPerforming} onClick={() => refresh(request)}>Refresh advice</Button>
        </Box>
        <QueryState {...advice} isEmpty={advice.hasData && visible.length === 0} emptyMessage='No observed stacks match these filters.'>
            <SellResults rows={visible} />
        </QueryState>
        <QueryState {...settings}>
            {settings.isSuccess && <SellSettings workspaceId={workspaceId} preferences={preferences} marketKeys={marketKeys} />}
        </QueryState>
        <SellDownload workspaceId={workspaceId} />
    </Box>;
};
