// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import { AllSourceHealth } from './Sources/Health/Health';
import { keptChoice } from '../Design/keptChoice';
import { MarketOption } from './MarketOption';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';

const storageKey = 'forever-atlas.market';

export interface SelectedMarket {
    markets: MarketOption[];
    selected?: MarketOption;
    /** Set when the chosen market is no longer in the data and `selected` is the fallback. */
    lost?: { name: string; fallback: string };
    select: (key: string) => void;
    isLoading: boolean;
    isFailed: boolean;
}

/**
 * The market scope every market screen reads: URL `?market=<key>` first, then localStorage, then the first market with data.
 * Only markets a source actually delivered are offered; one scope is shown at a time and scopes are never combined.
 * Markets delivered only by the synthetic fixture are offered only in a demo workspace: a real workspace never shows demo values.
 * Until the workspace is known no market is offered, so a fixture market is never selected or saved for a real workspace.
 */
export const useSelectedMarket = (): SelectedMarket => {
    const [result] = AllSourceHealth.use();
    const [params, setParams] = useSearchParams();
    const { selected: workspace, isLoading: workspaceLoading } = useSelectedWorkspace();

    const byKey = new Map<string, MarketOption>();
    for (const source of workspace ? result.data : []) {
        if (!source.marketKey || !source.lastSuccessAt) continue;
        const existing = byKey.get(source.marketKey);
        byKey.set(source.marketKey, {
            key: source.marketKey,
            label: [source.region, source.ruleset, source.house].filter(Boolean).join(' · ') || source.marketKey,
            // A market is labelled as fixture only while no real source delivered it.
            isFixture: (existing?.isFixture ?? true) && source.isFixture,
        });
    }
    const markets = [...byKey.values()].filter(market => workspace?.isDemo || !market.isFixture).sort((a, b) => a.label.localeCompare(b.label));

    const wanted = params.get('market') ?? localStorage.getItem(storageKey);
    const selected = markets.find(market => market.key === wanted) ?? markets[0];
    const selectedKey = selected?.key;
    const isLoading = (result.isPerforming && !result.hasData) || workspaceLoading;
    const lostKey = keptChoice(wanted, markets.map(market => market.key), selectedKey ?? '', !isLoading && markets.length > 0).lost;

    // A saved market that is missing for now is not overwritten by the fallback, so it returns when its data does.
    useEffect(() => {
        if (selectedKey && (!wanted || selectedKey === wanted)) localStorage.setItem(storageKey, selectedKey);
    }, [selectedKey, wanted]);

    const select = useCallback((key: string) => {
        localStorage.setItem(storageKey, key);
        setParams(previous => { const next = new URLSearchParams(previous); next.set('market', key); return next; });
    }, [setParams]);

    return {
        markets,
        selected,
        lost: lostKey ? { name: lostKey, fallback: selected?.label ?? '' } : undefined,
        select,
        isLoading,
        isFailed: !result.isSuccess && !result.isPerforming,
    };
};
