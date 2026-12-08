// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { MdMoreHoriz } from 'react-icons/md';
import { Link, useLocation } from 'react-router-dom';
import { useNavigation } from './navigation';
import { layoutText } from './layoutText';
import './BottomNavigation.css';

/** Routes pinned to the narrow-screen tab bar, in order; everything else (and saved views) lives behind More. */
export const bottomNavigationPaths: readonly string[] = ['/today', '/agenda', '/inventory', '/market'];

export interface BottomNavigationProps {
    /** Opens the sidebar drawer. */
    onMore: () => void;
    moreOpen: boolean;
}

/** Bottom tab bar shown below the `sm` breakpoint; the command palette stays in the topbar. */
export const BottomNavigation = ({ onMore, moreOpen }: BottomNavigationProps) => {
    const { shell } = useTranslation(layoutText);
    const { navigationItems } = useNavigation();
    const { pathname } = useLocation();
    const items = bottomNavigationPaths
        .map(path => navigationItems.find(item => item.path === path))
        .filter(item => item !== undefined);
    const active = moreOpen ? 'more' : items.find(item => pathname === item.path || pathname.startsWith(`${item.path}/`))?.path ?? 'more';

    return (
        <nav aria-label={shell.quickNavigation} className='bottom-navigation'>
            <ul className='bottom-navigation__list'>
                {items.map(item => (
                    <li key={item.path} className='bottom-navigation__entry'>
                        <Link
                            to={item.path}
                            className='bottom-navigation__action'
                            data-selected={active === item.path || undefined}
                            aria-current={active === item.path ? 'page' : undefined}>
                            <item.icon aria-hidden='true' />
                            <span className='bottom-navigation__label'>{item.label}</span>
                        </Link>
                    </li>
                ))}
                <li className='bottom-navigation__entry'>
                    <button
                        type='button'
                        className='bottom-navigation__action'
                        data-selected={active === 'more' || undefined}
                        aria-haspopup='dialog'
                        onClick={onMore}>
                        <MdMoreHoriz aria-hidden='true' />
                        <span className='bottom-navigation__label'>{shell.more}</span>
                    </button>
                </li>
            </ul>
        </nav>
    );
};
