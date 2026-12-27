// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Outlet, useLocation, useSearchParams } from 'react-router-dom';
import { SectionNav } from '../Design/SectionNav';
import { groupsNavigationText } from '../Groups/Navigation/groupsNavigationText';
import { fillTemplate } from '../Localization/fillTemplate';
import { layoutText } from './layoutText';
import { pageAt, useNavigation } from './navigation';

/** Section bar shared by a sidebar row and the pages nested in it, with the routed page below it. */
export const SectionLayout = () => {
    const { shell } = useTranslation(layoutText);
    const { label: groupPages } = useTranslation(groupsNavigationText);
    const { navigationItems } = useNavigation();
    const { pathname } = useLocation();
    const [params] = useSearchParams();
    const workspace = params.get('workspace');
    const search = workspace ? `?${new URLSearchParams({ workspace })}` : '';
    const current = pageAt(pathname);
    const parentPath = current?.parent ?? current?.path;
    const parent = navigationItems.find(item => item.path === parentPath);
    // Groups has no page of its own: its address opens the first nested page.
    const nested = navigationItems.filter(item => item.parent === parentPath);
    const pages = !parent || parent.path === '/groups' ? nested : [parent, ...nested];
    return (
        <div className='section-layout'>
            {parent && <SectionNav label={parent.path === '/groups' ? groupPages : fillTemplate(shell.sectionPages, { page: parent.label })}
                active={current!.path}
                sections={pages.map(item => ({ key: item.path, label: item.label, to: { pathname: item.path, search } }))} />}
            <Outlet />
        </div>
    );
};
