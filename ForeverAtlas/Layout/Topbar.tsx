// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { MdDarkMode, MdLightMode, MdMenu } from 'react-icons/md';
import { RealmClockHeader } from '../Agenda/RealmClock/Reading/RealmClock';
import { ThemeMode } from '../Design/ThemeMode';
import { useThemeMode } from '../Design/useThemeMode';
import { CommandPalette } from './Search/CommandPalette';
import { layoutText } from './layoutText';
import './Topbar.css';

export interface TopbarProps {
    /** Shows the menu button that opens the navigation drawer (below the 1024px breakpoint). */
    showMenuButton: boolean;
    onMenuClick: () => void;
    /** Slot for the workspace selector (bound by the Workspaces slice). */
    workspaceSelector?: ReactNode;
    /** Slot for the selected workspace's region/ruleset summary. */
    workspaceContext?: ReactNode;
    /** Slot for the "Demo data" badge; render only for a demo workspace. */
    demoBadge?: ReactNode;
}

export const Topbar = ({ showMenuButton, onMenuClick, workspaceSelector, workspaceContext, demoBadge }: TopbarProps) => {
    const { shell } = useTranslation(layoutText);
    const { mode, toggle } = useThemeMode();
    const toDark = mode === ThemeMode.Light;

    return (
        <header className='topbar'>
            <div className='topbar__start'>
                {showMenuButton && (
                    <Button variant='ghost' className='topbar__menu' onClick={onMenuClick} aria-label={shell.openNavigation} icon={<MdMenu />} />
                )}
                <span className='topbar__workspace-label'>{shell.workspace}</span>
                {workspaceSelector ?? <span className='topbar__no-workspace'>{shell.noWorkspace}</span>}
                {workspaceContext && <span className='topbar__workspace-context'>{workspaceContext}</span>}
            </div>
            <div className='topbar__end'>
                {demoBadge}
                <RealmClockHeader />
                <CommandPalette />
                <Button variant='ghost' className='topbar__theme-toggle' onClick={toggle} aria-label={toDark ? shell.switchToDark : shell.switchToLight}
                    icon={toDark ? <MdDarkMode /> : <MdLightMode />} />
            </div>
        </header>
    );
};
