// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tag } from '@cratis/components/Display';
import { NavLink, useMatch } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { dataQualityPath, useDataQuality } from '../Settings/DataQuality/DataQualityContext';
import { dataQualityText } from '../Settings/DataQuality/dataQualityText';
import { AtlasMark } from './AtlasMark';
import { navigationGroups, useNavigation } from './navigation';
import { layoutText } from './layoutText';
import { SavedViewsNavigation } from './SavedViews/SavedViewsNavigation';
import './Sidebar.css';

export interface SidebarProps {
    /** Called after a navigation link is activated (closes the drawer on small screens). */
    onNavigate?: () => void;
}

export const Sidebar = ({ onNavigate }: SidebarProps) => {
    const { shell, navGroup } = useTranslation(layoutText);
    const { topLevelNavigationItems } = useNavigation();
    const dataQualityActive = !!useMatch(dataQualityPath);
    const { issues } = useDataQuality();
    const { title, countOne, countOther } = useTranslation(dataQualityText);
    const { fill, number } = useMessageFormat();
    const count = issues.length;
    const qualityLabel = count ? fill(count === 1 ? countOne : countOther, { name: title, count }) : undefined;

    return (
        <nav aria-label={shell.primaryNavigation} className='sidebar'>
            <div className='sidebar__brand'>
                <AtlasMark />
                <div>
                    <div className='sidebar__name'>{shell.brand}</div>
                    <div className='sidebar__tagline'>{shell.tagline}</div>
                </div>
            </div>
            <SavedViewsNavigation onNavigate={onNavigate} />
            {navigationGroups.map(group => (
                <div key={group} className='sidebar__group'>
                    <h2 className='sidebar__group-heading'>{navGroup[group]}</h2>
                    <ul className='sidebar__list'>
                        {topLevelNavigationItems.filter(item => item.group === group).map(item => (
                            <li key={item.path}>
                                <NavLink
                                    to={item.path}
                                    end={dataQualityActive && item.path === '/settings'}
                                    onClick={onNavigate}
                                    aria-label={item.path === dataQualityPath ? qualityLabel : undefined}
                                    className='sidebar__item'>
                                    <item.icon size={18} aria-hidden='true' />
                                    <span className='sidebar__item-label'>{item.label}</span>
                                    {item.path === dataQualityPath && count > 0 && <span aria-hidden='true'><Tag severity='warn' value={number(count)} /></span>}
                                    {item.tag && <span className='sidebar__item-tag'>{item.tag}</span>}
                                </NavLink>
                            </li>
                        ))}
                    </ul>
                </div>
            ))}
            <div className='sidebar__footer'>
                <div aria-hidden='true' className='sidebar__status-dot' />
                <div>
                    <div className='sidebar__status-title'>{shell.localWorkspace}</div>
                    <div className='sidebar__status-detail'>{shell.offline}</div>
                </div>
            </div>
        </nav>
    );
};
