// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MdAccountBalance, MdArticle, MdAutoAwesome, MdBuild, MdEvent, MdFlag, MdGrass, MdGroups, MdHome, MdInventory2, MdInbox, MdNotifications, MdScience, MdSettings, MdShowChart, MdTaskAlt } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { useMemo } from 'react';
import { dataQualityPath } from '../Settings/DataQuality/DataQualityContext';
import { NavGroup } from './NavGroup';
import { NavItem } from './NavItem';
import { layoutText } from './layoutText';

/** Single source for routes, labels, groups, icons and milestones of the app shell. */
const entries: readonly (Omit<NavItem, 'label' | 'description' | 'tag'> & {
    label: keyof ReturnType<typeof layoutText.forLocale>['nav'];
    description?: keyof ReturnType<typeof layoutText.forLocale>['plannedDescription'];
    tag?: keyof ReturnType<typeof layoutText.forLocale>['navTag'];
})[] = [
    { path: '/today', label: 'today', group: NavGroup.Play, icon: MdHome },
    { path: '/characters', label: 'characters', group: NavGroup.Play, icon: MdGroups },
    { path: '/inventory', label: 'inventory', group: NavGroup.Play, icon: MdInventory2, end: true, milestone: 'M3', description: 'inventory' },
    { path: '/inventory/storage', label: 'storage', group: NavGroup.Play, icon: MdInventory2 },
    { path: '/progression', label: 'progression', group: NavGroup.Play, icon: MdTaskAlt },
    { path: '/guide', label: 'guide', group: NavGroup.Play, icon: MdArticle },
    { path: '/goals', label: 'goals', group: NavGroup.Play, icon: MdFlag },
    { path: '/agenda', label: 'agenda', group: NavGroup.Play, icon: MdEvent },
    { path: '/raid-prep', label: 'raidPrep', group: NavGroup.Play, icon: MdTaskAlt },
    { path: '/alerts', label: 'alerts', group: NavGroup.Play, icon: MdNotifications },
    { path: '/recap', label: 'recap', group: NavGroup.Play, icon: MdArticle },
    { path: '/market', label: 'market', group: NavGroup.Economy, icon: MdShowChart },
    { path: '/workshop', label: 'workshop', group: NavGroup.Economy, icon: MdBuild, milestone: 'M3', description: 'workshop' },
    { path: '/professions', label: 'professions', group: NavGroup.Economy, icon: MdScience, milestone: 'M3', description: 'professions' },
    { path: '/farming', label: 'farming', group: NavGroup.Economy, icon: MdGrass },
    { path: '/ledger', label: 'ledger', group: NavGroup.Economy, icon: MdAccountBalance },
    { path: '/content', label: 'content', group: NavGroup.Intelligence, icon: MdArticle },
    { path: '/advisor', label: 'advisor', group: NavGroup.Intelligence, icon: MdAutoAwesome, tag: 'optional' },
    { path: '/settings', label: 'settings', group: NavGroup.Intelligence, icon: MdSettings },
    { path: dataQualityPath, label: 'dataQuality', group: NavGroup.Intelligence, icon: MdInbox },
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
    const plannedNavigationItems = navigationItems.filter(item => item.milestone && item.description && !builtRoutes.includes(item.path));
    const shippedNavigationItems = navigationItems.filter(item => !plannedNavigationItems.includes(item));
    return { navigationItems, plannedNavigationItems, shippedNavigationItems };
};

export const { navigationItems, plannedNavigationItems, shippedNavigationItems } = forText(layoutText.forLocale('en'));

export const useNavigation = () => {
    const text = useTranslation(layoutText);
    return useMemo(() => forText(text), [text]);
};

export const navigationGroups: readonly NavGroup[] = [NavGroup.Play, NavGroup.Economy, NavGroup.Intelligence];
