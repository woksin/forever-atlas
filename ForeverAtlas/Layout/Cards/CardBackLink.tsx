// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { MdArrowBack } from 'react-icons/md';
import { useLocation } from 'react-router-dom';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { entityCardText } from './entityCardText';
import { backTarget } from './entityDestinations';
import './CardBackLink.css';

/** Shown on a screen opened from a card's "Open in": goes back to the page, with its filters, that the card was opened on. */
export const CardBackLink = () => {
    const text = useTranslation(entityCardText);
    const { search } = useLocation();
    const to = backTarget(search);
    if (!to) return null;
    return (
        <div className='atlas-no-print card-back-link'>
            <AtlasLinkButton variant='ghost' size='small' to={to} aria-label={text.backLabel} icon={<MdArrowBack aria-hidden />}>{text.back}</AtlasLinkButton>
        </div>
    );
};
