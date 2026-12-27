// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { roadmapText } from '../../Goals/Tree/Roadmap/roadmapText';
import { whatIfText } from '../../Goals/WhatIf/whatIfText';
import { bagExplorerText } from '../../Inventory/Explore/bagExplorerText';
import { inventoryText } from '../../Inventory/inventoryText';
import { useMarketTabLabels } from '../../Market/Navigation/useMarketTabLabels';
import { professionsText } from '../../Professions/professionsText';
import { progressionText } from '../../Progression/progressionText';
import { type SearchableView, searchableViews } from './searchableViews';

export type NamedView = SearchableView & { label: string };

/** Every searchable view with the name its own page shows. */
export const useSearchableViews = (): NamedView[] => {
    const inventory = useTranslation(inventoryText);
    const explorer = useTranslation(bagExplorerText);
    const progression = useTranslation(progressionText);
    const roadmap = useTranslation(roadmapText);
    const whatIf = useTranslation(whatIfText);
    const professions = useTranslation(professionsText);
    const market = useMarketTabLabels();
    const labels: Record<string, Record<string, string>> = {
        '/inventory': { ...inventory.tabs, explore: explorer.tab },
        '/progression': progression.page.tabs,
        '/goals': { roadmap: roadmap.title, 'what-if': whatIf.title },
        '/market': market,
        '/professions': { coverage: professions.page.coverageTab },
    };
    return searchableViews.map(view => ({ ...view, label: labels[view.page][view.id] }));
};
