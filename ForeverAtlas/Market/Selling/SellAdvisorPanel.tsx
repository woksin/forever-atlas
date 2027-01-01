// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { FoldedSection } from '../../Design/FoldedSection';
import { QueryState } from '../../Design/QueryState';
import { useScrollToAnchor } from '../../Design/useScrollToAnchor';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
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
import { SellWalkthrough } from './Advisor/SellWalkthrough';
import { SellDecision } from './Advisor/SellDecision';
import { AuctionOutcomePanel } from './Outcomes/AuctionOutcomePanel';
import { AuctionOutcomesInWorkspace, type AuctionOutcomeHistory } from './Outcomes/Outcomes';
import { SaleMailTimingPanel } from './SaleTiming/SaleMailTimingPanel';
import { SaleTimingPanel } from './Timing/SaleTimingPanel';
import { activeSellFilters } from './activeSellFilters';
import './Selling.css';

const useObservedEvidence = (result: QueryResultWithState<AuctionOutcomeHistory>, isDemo: boolean) => {
    const { text, format, probability, outcomeSource } = useSellLabels();
    const { data } = result;
    const confirmed = !isDemo && result.isSuccess && result.isAuthorized && !result.isPerforming;
    const byItem = new Map((confirmed ? data?.rows ?? [] : []).flatMap(row => row.itemId == null ? [] : [[row.itemId, row] as const]));
    return (itemId: number) => {
        const outcome = byItem.get(itemId);
        if (!outcome || !data) return null;
        return <span className='sell-caption'>{format.fill(text.outcomes.adviceEvidence, {
            rate: probability(outcome.sellThrough), sample: outcome.sampleSize, days: data.windowDays, source: outcomeSource(outcome),
        })}</span>;
    };
};

export const SellAdvisorPanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const { text, format } = useSellLabels();
    const postingText = useTranslation(postingRuleText);
    useScrollToAnchor();
    const [introChoice, setIntroChoice] = useState<boolean>();
    const [filterChoice, setFilterChoice] = useState<boolean>();
    const [exportChoice, setExportChoice] = useState<boolean>();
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
    const filterCount = activeSellFilters(characterId?.toString() ?? '', decision, location, item);
    const noExportCharacters = characters.isReady && characters.isAuthorized && characters.isSuccess &&
        !characters.data.some(character => !character.isDemo);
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

    const decisionOptions = [
        { value: '', label: text.panel.allAdvice },
        { value: String(SellDecision.keep), label: text.decision.keep },
        { value: String(SellDecision.post), label: text.decision.post },
        { value: String(SellDecision.vendor), label: text.decision.vendor },
        { value: 'hold', label: postingText.holdFilter },
        { value: String(SellDecision.unknown), label: text.decision.unknown },
    ];
    const locationOptions = [
        { value: '', label: text.panel.allLocations },
        { value: 'bags', label: text.location.bags }, { value: 'bank', label: text.location.bank }, { value: 'mail', label: text.location.mail },
    ];

    const addonExports = <>
        <SellDownload workspaceId={workspaceId} />
        <SellHintsDownload workspaceId={workspaceId} />
    </>;

    return <div className='sell-section sell-section--loose'>
        <h2 className='sell-title'>{text.panel.title}</h2>
        <p className='sell-secondary'>{text.panel.note}</p>
        <FoldedSection level='h3' title={text.panel.about} choice={introChoice} onChoose={setIntroChoice}>
            <p className='sell-text'>{text.panel.noteDetails}</p>
        </FoldedSection>
        <FoldedSection level='h3' choice={filterChoice} onChoose={setFilterChoice} title={<>
            {text.panel.filters}{filterCount > 0 && <>{' '}<Tag severity='info'
                value={format.fill(text.panel.activeFilters, { count: format.number(filterCount) })} /></>}
        </>}>
            <div role='group' aria-label={text.panel.filters} className='sell-form sell-form--row'>
                <LabeledDropdown label={text.panel.character} value={characterId?.toString() ?? ''} onChange={setSelected} width='200px'
                    options={[{ value: '', label: text.panel.allCharacters }, ...characters.data.map(character => ({
                        value: character.id.toString(),
                        label: format.fill(text.panel.characterOption, { name: character.name, id: character.id.toString().slice(0, 8) }),
                    }))]} />
                <LabeledDropdown label={text.panel.advice} value={decision} onChange={setDecision} width='150px' options={decisionOptions} />
                <LabeledDropdown label={text.panel.location} value={location} onChange={setLocation} width='155px' options={locationOptions} />
                <LabeledTextInput label={text.panel.item} value={item} onChange={setItem} />
                <Button variant='outline' disabled={advice.isPerforming} onClick={() => refresh(request)}>{text.panel.refresh}</Button>
            </div>
        </FoldedSection>
        <QueryState {...advice} hasData={advice.hasData} isEmpty={advice.hasData && visible.length === 0} emptyMessage={text.panel.empty}>
            <SellWalkthrough rows={visible} workspaceId={workspaceId} />
            <SellResults workspaceId={workspaceId} rows={visible} observedEvidence={observedEvidence} />
        </QueryState>
        <AuctionOutcomePanel folded result={outcomes} isDemo={isDemo} term={term} />
        <SaleTimingPanel key={workspaceId.toString()} workspaceId={workspaceId} />
        <SaleMailTimingPanel workspaceId={workspaceId} />
        <QueryState {...settings} hasData={settings.hasData}>
            {settings.isSuccess && <PostingRulesEditor key={workspaceId.toString()} workspaceId={workspaceId} rules={preferences?.postingRules ?? []} />}
            {settings.isSuccess && <SellSettings workspaceId={workspaceId} preferences={preferences} marketKeys={marketKeys} />}
        </QueryState>
        {noExportCharacters ? <FoldedSection level='h3' title={text.panel.addonExports} choice={exportChoice} onChoose={setExportChoice}>
            {addonExports}
        </FoldedSection> : addonExports}
    </div>;
};
