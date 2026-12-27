// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { inventorySections } from '../../Inventory/Navigation/inventorySections.ts';
import { marketLocation, MarketTab } from '../../Market/Navigation/marketTabs.ts';
import { progressionTabs } from '../../Progression/Navigation/progressionSections.ts';

/** A view inside a page, with the address that opens it. */
export interface SearchableView {
    /** The path of the page the view belongs to, as in the navigation catalog. */
    page: string;
    id: string;
    path: string;
    params?: Record<string, string>;
}

const tabs = (page: string, ids: readonly string[]): SearchableView[] =>
    ids.map(id => ({ page, id, path: page, params: { tab: id } }));

/** Every view the search can open, except the one a page opens on: that one is found as the page. */
export const searchableViews: readonly SearchableView[] = [
    ...tabs('/inventory', inventorySections.flatMap(section => [...section.views]).slice(1)),
    ...tabs('/progression', progressionTabs.slice(1).map(tab => tab.key)),
    ...tabs('/goals', ['roadmap', 'what-if']),
    ...Object.values(MarketTab).filter(id => id !== MarketTab.Screener).map((id): SearchableView => {
        const { pathname, search } = marketLocation(id, '');
        return { page: '/market', id, path: pathname, ...(search && { params: Object.fromEntries(new URLSearchParams(search)) }) };
    }),
    ...tabs('/professions', ['coverage']),
];

/** The name used for a view in search words and result keys. */
export const viewKey = (view: SearchableView) => `${view.page}:${view.id}`;
