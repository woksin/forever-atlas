// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Paper, Typography } from '@mui/material';
import { useLocation } from 'react-router-dom';
import { glossaryTermKeys } from './glossaryTerms';
import { glossaryText } from './glossaryText';

/** Lists every evidence term with its meaning. */
export const GlossaryPage = () => {
    const text = useTranslation(glossaryText);
    const { hash } = useLocation();
    useEffect(() => {
        if (hash) document.getElementById(hash.slice(1))?.scrollIntoView();
    }, [hash]);
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <Box component='dl' sx={{ m: 0, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                {glossaryTermKeys.map(key => (
                    <Paper key={key} id={key} variant='outlined' sx={{ p: 2 }}>
                        <Typography component='dt' variant='h2' sx={{ fontSize: 16 }}>{text.terms[key].name}</Typography>
                        <Typography component='dd' sx={{ m: 0, mt: 0.5 }}>{text.terms[key].meaning}</Typography>
                    </Paper>
                ))}
            </Box>
        </Box>
    );
};
