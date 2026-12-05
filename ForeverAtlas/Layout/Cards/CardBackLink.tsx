// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Button } from '@mui/material';
import { MdArrowBack } from 'react-icons/md';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { entityCardText } from './entityCardText';
import { backTarget } from './entityDestinations';

/** Shown on a screen opened from a card's "Open in": goes back to the page, with its filters, that the card was opened on. */
export const CardBackLink = () => {
    const text = useTranslation(entityCardText);
    const { search } = useLocation();
    const to = backTarget(search);
    if (!to) return null;
    return (
        <Box className='atlas-no-print' sx={{ mb: 1 }}>
            <Button size='small' component={RouterLink} to={to} aria-label={text.backLabel} startIcon={<MdArrowBack aria-hidden />}>{text.back}</Button>
        </Box>
    );
};
