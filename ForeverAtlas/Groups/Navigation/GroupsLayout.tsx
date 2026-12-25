// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Navigate, NavLink, Outlet, useLocation, useSearchParams } from 'react-router-dom';
import { useCurrentInView } from '../../Design/useCurrentInView';
import { useNavigation } from '../../Layout/navigation';
import { groupsNavigationText } from './groupsNavigationText';
import '../groups.css';

const groupsPath = '/groups';

/** Opens the first group page, keeping the query so a linked workspace stays selected. */
export const GroupsIndex = () => {
    const { search } = useLocation();
    return <Navigate to={{ pathname: `${groupsPath}/loot-rules`, search }} replace />;
};

/** Section bar shared by the group pages, with the routed page below it. */
export const GroupsLayout = () => {
    const text = useTranslation(groupsNavigationText);
    const { navigationItems } = useNavigation();
    const [params] = useSearchParams();
    const menu = useCurrentInView();
    const workspace = params.get('workspace');
    const search = workspace ? `?${new URLSearchParams({ workspace })}` : '';
    return (
        <div className='groups-layout'>
            <nav ref={menu} aria-label={text.label}>
                <ul className='groups-navigation atlas-scroll-menu'>
                    {navigationItems.filter(item => item.parent === groupsPath).map(item => (
                        <li key={item.path}>
                            <NavLink to={{ pathname: item.path, search }} className='groups-navigation__link'>{item.label}</NavLink>
                        </li>
                    ))}
                </ul>
            </nav>
            <Outlet />
        </div>
    );
};
