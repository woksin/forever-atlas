// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { QueryState } from '../../Design/QueryState';
import { stackedFormSx } from '../../Design/responsive';
import { useSellLabels } from './useSellLabels';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useAccountRevision } from '../../Inventory/Holdings/useAccountRevision';
import { SavedPlansInWorkspace } from '../../Workshop/Production/Listing/Listing';
import { RaidPrepInWorkspace } from '../../Progression/RaidPrep/Readiness/Readiness';
import { SellPreferencesForWorkspace } from './Preferences/Preferences';
import { useTranslation } from '@cratis/arc.react';
import { postingRuleText } from './PostingRules/postingRuleText';
import { PostingRulesEditor } from './PostingRules/PostingRulesEditor';
import { SellSettings } from './Preferences/SellSettings';
import { SellDownload } from './Export/SellDownload';
import { SellHintsDownload } from './SellHints/SellHintsDownload';
import { SellOrKeep } from './Advisor/Advisor';
import { SellResults } from './Advisor/SellResults';
import { SellDecision } from './Advisor/SellDecision';
import { AuctionOutcomePanel } from './Outcomes/AuctionOutcomePanel';
import { AuctionOutcomesInWorkspace, type AuctionOutcomeHistory } from './Outcomes/Outcomes';

const useObservedEvidence = (result: QueryResultWithState<AuctionOutcomeHistory>, isDemo: boolean) => {
    const { text, format, probability, outcomeSource } = useSellLabels();
    const { data } = result;
    const confirmed = !isDemo && result.isSuccess && result.isAuthorized && !result.isPerforming;
    const byItem = new Map((confirmed ? data?.rows ?? [] : []).flatMap(row => row.itemId == null ? [] : [[row.itemId, row] as const]));
    return (itemId: number) => {
        const outcome = byItem.get(itemId);
        if (!outcome || !data) return null;
        return <Typography variant='caption' display='block'>{format.fill(text.outcomes.adviceEvidence, {
            rate: probability(outcome.sellThrough), sample: outcome.sampleSize, days: data.windowDays, source: outcomeSource(outcome),
        })}</Typography>;
    };
};

export const SellAdvisorPanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const { text, format } = useSellLabels();
    const postingText = useTranslation(postingRuleText);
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
    const [outcomes] = AuctionOutcomesInWorkspace.when(!isDemo).use(request);
    const observedEvidence = useObservedEvidence(outcomes, isDemo);
    const preferences = settings.data[0];
    const holdings = advice.data;
    const marketKeys = [...new Set(holdings.map(row => row.market).filter((market): market is string => !!market))].sort();
    const revision = JSON.stringify([account.revision, preferences, plans.data.map(plan => [plan.id, plan.revision, plan.completedSteps, plan.isArchived]),
        raid.data.map(book => [book.templates, book.checklists.map(checklist => checklist.assignment)])]);
    useRefreshOn(revision, () => { refresh(request); });

    const term = item.trim().toLowerCase();
    const visible = holdings.filter(row => {
        const outcome = row.posting && row.decision !== SellDecision.keep
            ? row.posting.unitCopper == null ? 'hold' : String(SellDecision.post)
            : String(row.decision);
        return (!decision || outcome === decision) && (!location || row.location === location) &&
            (!term || row.itemName.toLowerCase().includes(term) || String(row.itemId).includes(term));
    });

    return <Box sx={{ display: 'grid', gap: 2 }}>
        <Typography variant='h2'>{text.panel.title}</Typography>
        <Alert severity='info'>{text.panel.note}</Alert>
        <Box role='group' aria-label={text.panel.filters} sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', ...stackedFormSx }}>
            <TextField select label={text.panel.character} value={characterId?.toString() ?? ''} onChange={event => setSelected(event.target.value)} sx={{ minWidth: { sm: 200 } }}>
                <MenuItem value=''>{text.panel.allCharacters}</MenuItem>
                {characters.data.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>
                    {format.fill(text.panel.characterOption, { name: character.name, id: character.id.toString().slice(0, 8) })}
                </MenuItem>)}
            </TextField>
            <TextField select label={text.panel.advice} value={decision} onChange={event => setDecision(event.target.value)} sx={{ minWidth: { sm: 150 } }}>
                <MenuItem value=''>{text.panel.allAdvice}</MenuItem>
                <MenuItem value={String(SellDecision.keep)}>{text.decision.keep}</MenuItem>
                <MenuItem value={String(SellDecision.post)}>{text.decision.post}</MenuItem>
                <MenuItem value={String(SellDecision.vendor)}>{text.decision.vendor}</MenuItem>
                <MenuItem value='hold'>{postingText.holdFilter}</MenuItem>
                <MenuItem value={String(SellDecision.unknown)}>{text.decision.unknown}</MenuItem>
            </TextField>
            <TextField select label={text.panel.location} value={location} onChange={event => setLocation(event.target.value)} sx={{ minWidth: { sm: 155 } }}>
                <MenuItem value=''>{text.panel.allLocations}</MenuItem>
                <MenuItem value='bags'>{text.location.bags}</MenuItem><MenuItem value='bank'>{text.location.bank}</MenuItem><MenuItem value='mail'>{text.location.mail}</MenuItem>
            </TextField>
            <TextField label={text.panel.item} value={item} onChange={event => setItem(event.target.value)} />
            <Button disabled={advice.isPerforming} onClick={() => refresh(request)}>{text.panel.refresh}</Button>
        </Box>
        <QueryState {...advice} isEmpty={advice.hasData && visible.length === 0} emptyMessage={text.panel.empty}>
            <SellResults workspaceId={workspaceId} rows={visible} observedEvidence={observedEvidence} />
        </QueryState>
        <AuctionOutcomePanel result={outcomes} isDemo={isDemo} term={term} />
        <QueryState {...settings}>
            {settings.isSuccess && <PostingRulesEditor key={workspaceId.toString()} workspaceId={workspaceId} rules={preferences?.postingRules ?? []} />}
            {settings.isSuccess && <SellSettings workspaceId={workspaceId} preferences={preferences} marketKeys={marketKeys} />}
        </QueryState>
        <SellDownload workspaceId={workspaceId} />
        <SellHintsDownload workspaceId={workspaceId} />
    </Box>;
};
