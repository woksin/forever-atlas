// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MdAccountBalance, MdArticle, MdAutoAwesome, MdBuild, MdEvent, MdFlag, MdGrass, MdGroups, MdHome, MdInventory2, MdInbox, MdNotifications, MdScience, MdSettings, MdShowChart, MdTaskAlt } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { useMemo } from 'react';
import { dataQualityPath } from '../Settings/DataQuality/DataQualityContext.ts';
import { NavGroup } from './NavGroup.ts';
import type { NavItem } from './NavItem';
import { layoutText } from './layoutText.ts';

/** Single source for routes, labels, groups, icons and milestones of the app shell. Pages with a parent keep the order of its section bar. */
const entries: readonly (Omit<NavItem, 'label' | 'description' | 'tag'> & {
    label: keyof ReturnType<typeof layoutText.forLocale>['nav'];
    description?: keyof ReturnType<typeof layoutText.forLocale>['plannedDescription'];
    tag?: keyof ReturnType<typeof layoutText.forLocale>['navTag'];
})[] = [
    { path: '/today', label: 'today', group: NavGroup.Play, icon: MdHome, shortcutKey: 't' },
    { path: '/characters', label: 'characters', group: NavGroup.Play, icon: MdGroups, shortcutKey: 'c' },
    { path: '/inventory', label: 'inventory', group: NavGroup.Play, icon: MdInventory2, milestone: 'M3', description: 'inventory', shortcutKey: 'i' },
    { path: '/inventory/storage', label: 'storage', group: NavGroup.Play, icon: MdInventory2, parent: '/inventory' },
    { path: '/progression', label: 'progression', group: NavGroup.Play, icon: MdTaskAlt, shortcutKey: 'p' },
    { path: '/guide', label: 'guide', group: NavGroup.Play, icon: MdArticle, parent: '/goals' },
    { path: '/goals', label: 'goals', group: NavGroup.Play, icon: MdFlag },
    { path: '/agenda', label: 'agenda', group: NavGroup.Play, icon: MdEvent, shortcutKey: 'a' },
    { path: '/agenda/week', label: 'agendaWeek', group: NavGroup.Play, icon: MdEvent, parent: '/agenda' },
    { path: '/agenda/lockouts', label: 'agendaLockouts', group: NavGroup.Play, icon: MdEvent, parent: '/agenda' },
    { path: '/agenda/events', label: 'agendaEvents', group: NavGroup.Play, icon: MdEvent, parent: '/agenda' },
    { path: '/agenda/repeatables', label: 'agendaRepeatables', group: NavGroup.Play, icon: MdEvent, parent: '/agenda' },
    { path: '/agenda/be-ready', label: 'agendaBeReady', group: NavGroup.Play, icon: MdEvent, parent: '/agenda' },
    { path: '/agenda/one-more-run', label: 'agendaOneMoreRun', group: NavGroup.Play, icon: MdEvent, parent: '/agenda' },
    { path: '/raid-prep', label: 'raidPrep', group: NavGroup.Play, icon: MdTaskAlt, shortcutKey: 'r', parent: '/groups' },
    { path: '/groups', label: 'groups', group: NavGroup.Play, icon: MdGroups },
    { path: '/groups/loot-rules', label: 'lootRules', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/council', label: 'council', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/splits', label: 'splits', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/supply-drive', label: 'supplyDrive', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/pick-a-night', label: 'pickANight', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/members', label: 'groupMembers', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/tonights-dungeon', label: 'tonightsDungeon', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/fair-draw', label: 'fairDraw', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/keep-or-pass', label: 'keepOrPass', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/loot-rehearsal', label: 'lootRehearsal', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/raid-jobs', label: 'raidJobs', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/fair-bench', label: 'fairBench', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/settle-up', label: 'settleUp', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/groups/bingo', label: 'bingo', group: NavGroup.Play, icon: MdGroups, parent: '/groups' },
    { path: '/alerts', label: 'alerts', group: NavGroup.Play, icon: MdNotifications, parent: '/today' },
    { path: '/recap', label: 'recap', group: NavGroup.Play, icon: MdArticle },
    { path: '/market', label: 'market', group: NavGroup.Economy, icon: MdShowChart, shortcutKey: 'm' },
    { path: '/workshop', label: 'workshop', group: NavGroup.Economy, icon: MdBuild, milestone: 'M3', description: 'workshop', shortcutKey: 'w' },
    { path: '/professions', label: 'professions', group: NavGroup.Economy, icon: MdScience, milestone: 'M3', description: 'professions', shortcutKey: 'o', parent: '/workshop' },
    { path: '/workshop/craft-for-a-player', label: 'craftForPlayer', group: NavGroup.Economy, icon: MdBuild, parent: '/workshop' },
    { path: '/farming', label: 'farming', group: NavGroup.Economy, icon: MdGrass, shortcutKey: 'f' },
    { path: '/farming/farm-or-buy', label: 'farmOrBuy', group: NavGroup.Economy, icon: MdGrass, parent: '/farming' },
    { path: '/economy/coach', label: 'goldCoach', group: NavGroup.Economy, icon: MdShowChart, parent: '/ledger' },
    { path: '/ledger', label: 'ledger', group: NavGroup.Economy, icon: MdAccountBalance, shortcutKey: 'l' },
    { path: '/content', label: 'content', group: NavGroup.Intelligence, icon: MdArticle, shortcutKey: 'n' },
    { path: '/advisor', label: 'advisor', group: NavGroup.Intelligence, icon: MdAutoAwesome, tag: 'optional', shortcutKey: 'v' },
    { path: '/settings', label: 'settings', group: NavGroup.Intelligence, icon: MdSettings, shortcutKey: 's' },
    { path: dataQualityPath, label: 'dataQuality', group: NavGroup.Intelligence, icon: MdInbox, parent: '/settings' },
];

/** Shipped screens that still carry milestone descriptions in the sidebar catalog. */
const builtRoutes = ['/inventory', '/professions', '/workshop'];

const forText = (text: ReturnType<typeof layoutText.forLocale>) => {
    const navigationItems: readonly NavItem[] = entries.map(({ label, description, tag, ...item }) => ({
        ...item,
        label: text.nav[label],
        ...(description && { description: text.plannedDescription[description] }),
        ...(tag && { tag: text.navTag[tag] }),
    }));
    const topLevelNavigationItems = navigationItems.filter(item => !item.parent);
    const plannedNavigationItems = navigationItems.filter(item => item.milestone && item.description && !builtRoutes.includes(item.path));
    const shippedNavigationItems = navigationItems.filter(item => !plannedNavigationItems.includes(item));
    return { navigationItems, topLevelNavigationItems, plannedNavigationItems, shippedNavigationItems };
};

export const { navigationItems, topLevelNavigationItems, plannedNavigationItems, shippedNavigationItems } = forText(layoutText.forLocale('en'));

/** The page an address belongs to: the most specific catalog path that equals or contains it. */
export const pageAt = (pathname: string): NavItem | undefined => {
    const address = pathname.toLowerCase();
    return navigationItems
        .filter(item => address === item.path || address.startsWith(`${item.path}/`))
        .sort((first, second) => second.path.length - first.path.length)[0];
};

/** The sidebar row to highlight at an address: the page itself, or the parent of a nested page. */
export const rowPathAt = (pathname: string): string | undefined => {
    const page = pageAt(pathname);
    return page?.parent ?? page?.path;
};

export const useNavigation = () => {
    const text = useTranslation(layoutText);
    return useMemo(() => forText(text), [text]);
};

export const navigationGroups: readonly NavGroup[] = [NavGroup.Play, NavGroup.Economy, NavGroup.Intelligence];
