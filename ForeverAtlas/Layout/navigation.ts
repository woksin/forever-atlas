// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MdAccountBalance, MdArticle, MdAutoAwesome, MdBuild, MdEvent, MdGrass, MdGroups, MdHome, MdInventory2, MdNotifications, MdScience, MdSettings, MdShowChart, MdTaskAlt } from 'react-icons/md';
import { NavGroup } from './NavGroup';
import { NavItem } from './NavItem';

/** Single source for routes, labels, groups, icons and milestones of the app shell. */
export const navigationItems: readonly NavItem[] = [
    { path: '/today', label: 'Today', group: NavGroup.Play, icon: MdHome },
    { path: '/characters', label: 'Characters', group: NavGroup.Play, icon: MdGroups },
    { path: '/inventory', label: 'Inventory', group: NavGroup.Play, icon: MdInventory2, milestone: 'M3', description: 'Item holdings across characters and banks, with reservation and transfer planning.' },
    { path: '/progression', label: 'Progression', group: NavGroup.Play, icon: MdTaskAlt },
    { path: '/guide', label: 'Guide', group: NavGroup.Play, icon: MdArticle },
    { path: '/agenda', label: 'Agenda', group: NavGroup.Play, icon: MdEvent },
    { path: '/raid-prep', label: 'Raid prep', group: NavGroup.Play, icon: MdTaskAlt },
    { path: '/alerts', label: 'Alert history', group: NavGroup.Play, icon: MdNotifications },
    { path: '/recap', label: 'Recap', group: NavGroup.Play, icon: MdArticle },
    { path: '/market', label: 'Market', group: NavGroup.Economy, icon: MdShowChart },
    { path: '/workshop', label: 'Workshop', group: NavGroup.Economy, icon: MdBuild, milestone: 'M3', description: 'Craft, buy, vendor and disenchant comparisons with a shopping and transfer plan.' },
    { path: '/professions', label: 'Professions', group: NavGroup.Economy, icon: MdScience, milestone: 'M3', description: 'Profession matrix, known recipes, cooldowns and skill-path planning.' },
    { path: '/farming', label: 'Farming', group: NavGroup.Economy, icon: MdGrass },
    { path: '/ledger', label: 'Ledger', group: NavGroup.Economy, icon: MdAccountBalance },
    { path: '/content', label: 'Content', group: NavGroup.Intelligence, icon: MdArticle },
    { path: '/advisor', label: 'AI advisor', group: NavGroup.Intelligence, icon: MdAutoAwesome, tag: 'OPT' },
    { path: '/settings', label: 'Settings', group: NavGroup.Intelligence, icon: MdSettings },
];

/** Shipped screens that still carry milestone descriptions in the sidebar catalog. */
const builtRoutes = ['/inventory', '/professions', '/workshop'];

export const plannedNavigationItems = navigationItems.filter(item => item.milestone && item.description && !builtRoutes.includes(item.path));
export const shippedNavigationItems = navigationItems.filter(item => !plannedNavigationItems.includes(item));

export const navigationGroups: readonly NavGroup[] = [NavGroup.Play, NavGroup.Economy, NavGroup.Intelligence];
