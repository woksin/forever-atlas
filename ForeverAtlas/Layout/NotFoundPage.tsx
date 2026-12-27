// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { useLocation } from 'react-router-dom';
import { AtlasLinkButton } from '../Design/AtlasLink';
import { layoutText } from './layoutText';
import './PlannedPage.css';
import '../Agenda/agenda.css';

/** Shown inside the shell for an address no route matches, so the navigation stays available. */
export const NotFoundPage = () => {
    const { notFound } = useTranslation(layoutText);
    const { pathname } = useLocation();

    return (
        <Surface as='section' aria-labelledby='not-found-title' className='planned-page agenda-panel agenda-panel--anchor'>
            <h1 id='not-found-title' className='planned-page__title'>{notFound.title}</h1>
            <p className='planned-page__description'>{notFound.description.replace('{path}', () => pathname)}</p>
            <AtlasLinkButton to='/today'>{notFound.backToToday}</AtlasLinkButton>
        </Surface>
    );
};
