// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button as ActionButton } from '@cratis/components/Common';
import { useNavigate } from 'react-router-dom';
import { AtlasLinkButton } from '../Design/AtlasLink';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { tourStartParameter } from './tourState';
import { tourText } from './tourText';
import './TourSettings.css';

/** Settings content for replaying the tour and opening the glossary. */
export const TourSettings = () => {
    const { settings } = useTranslation(tourText);
    const { selected } = useSelectedWorkspace();
    const navigate = useNavigate();
    const isDemo = selected?.isDemo === true;
    return (
        <>
            <p className='tour-settings__text'>{settings.intro}</p>
            {!isDemo && <p className='tour-settings__text'>{settings.needsDemo}</p>}
            <div className='tour-settings__actions'>
                <ActionButton variant='outline' disabled={!isDemo} onClick={() => navigate(`/today?${tourStartParameter}=1`)} label={settings.replay} />
                <AtlasLinkButton variant='outline' to='/glossary'>{settings.openGlossary}</AtlasLinkButton>
            </div>
        </>
    );
};
