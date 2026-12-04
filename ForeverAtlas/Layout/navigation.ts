// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MdAccountBalance, MdArticle, MdAutoAwesome, MdBuild, MdEvent, MdGrass, MdGroups, MdHome, MdInventory2, MdScience, MdSettings, MdShowChart, MdTaskAlt } from 'react-icons/md';
import { NavGroup } from './NavGroup';
import { NavItem } from './NavItem';

/** Single source for routes, labels, groups, icons and milestones of the app shell. */
export const navigationItems: readonly NavItem[] = [
    { path: '/today', label: 'Today', group: NavGroup.Play, icon: MdHome },
    { path: '/characters', label: 'Characters', group: NavGroup.Play, icon: MdGroups },
    { path: '/inventory', label: 'Inventory', group: NavGroup.Play, icon: MdInventory2, milestone: 'M3', description: 'Item holdings across characters and banks, with reservation and transfer planning.' },
    { path: '/progression', label: 'Progression', group: NavGroup.Play, icon: MdTaskAlt, milestone: 'M7', description: 'Gear upgrades, quest and attunement chains, leveling and raid readiness per character.' },
    { path: '/agenda', label: 'Agenda', group: NavGroup.Play, icon: MdEvent, milestone: 'M4', description: 'Account-wide cooldowns, locks and recurring resets, shown as ready, unknown or stale.' },
    { path: '/market', label: 'Market', group: NavGroup.Economy, icon: MdShowChart, milestone: 'M2', description: 'Item prices, history and depth from a permitted market source, with data freshness.' },
    { path: '/workshop', label: 'Workshop', group: NavGroup.Economy, icon: MdBuild, milestone: 'M3', description: 'Craft, buy, vendor and disenchant comparisons with a shopping and transfer plan.' },
    { path: '/professions', label: 'Professions', group: NavGroup.Economy, icon: MdScience, milestone: 'M3', description: 'Profession matrix, known recipes, cooldowns and skill-path planning.' },
    { path: '/farming', label: 'Farming', group: NavGroup.Economy, icon: MdGrass, milestone: 'M4', description: 'Session journal and route ranking with expected versus realized gold.' },
    { path: '/ledger', label: 'Ledger', group: NavGroup.Economy, icon: MdAccountBalance, milestone: 'M4', description: 'Cash flows and realized outcomes, kept separate from estimates.' },
    { path: '/content', label: 'Content', group: NavGroup.Intelligence, icon: MdArticle, milestone: 'M8', description: 'Patch and release timeline with evidence and a content impact view.' },
    { path: '/advisor', label: 'AI advisor', group: NavGroup.Intelligence, icon: MdAutoAwesome, milestone: 'M9', description: 'Optional evidence-grounded assistant. The deterministic app works without it.', tag: 'OPT' },
    { path: '/settings', label: 'Settings', group: NavGroup.Intelligence, icon: MdSettings },
];

export const navigationGroups: readonly NavGroup[] = [NavGroup.Play, NavGroup.Economy, NavGroup.Intelligence];
