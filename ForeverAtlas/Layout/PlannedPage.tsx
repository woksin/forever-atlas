// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { layoutText } from './layoutText';
import { useNavigation } from './navigation';
import './PlannedPage.css';
import '../Agenda/agenda.css';

export interface PlannedPageProps {
    title: string;
    milestone: string;
    description: string;
    path?: string;
}

/** Honest placeholder for a screen that is on the roadmap but not built: no numbers, no sample data. */
export const PlannedPage = ({ title, milestone, description, path }: PlannedPageProps) => {
    const { planned } = useTranslation(layoutText);
    const { plannedNavigationItems } = useNavigation();
    const item = plannedNavigationItems.find(item => item.path === path);
    const milestoneText = planned.milestone.replace('{milestone}', () => milestone);

    return (
        <Surface as='section' aria-labelledby='planned-title' className='planned-page agenda-panel agenda-panel--anchor'>
            <p className='planned-page__milestone'>{milestoneText}</p>
            <h1 id='planned-title' className='planned-page__title'>{item?.label ?? title}</h1>
            <p className='planned-page__description'>{item?.description ?? description}</p>
            <Tag severity='secondary' value={milestoneText} />
            <p className='planned-page__notice'>{planned.notice}</p>
        </Surface>
    );
};
