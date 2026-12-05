// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MouseEvent, ReactNode, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, IconButton, Link, Popover, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { GlossaryTermKey } from './glossaryTerms';
import { glossaryText } from './glossaryText';

/** A small "?" button that opens the glossary definition of an evidence label. */
export const GlossaryHint = ({ term }: { term: GlossaryTermKey }) => {
    const text = useTranslation(glossaryText);
    const [anchor, setAnchor] = useState<HTMLElement | null>(null);
    const id = useId();
    const entry = text.terms[term];
    const open = (event: MouseEvent<HTMLElement>) => { event.stopPropagation(); setAnchor(event.currentTarget); };
    return (
        <>
            <IconButton
                size='small'
                aria-label={text.helpLabel.replace('{term}', entry.name)}
                aria-haspopup='dialog'
                aria-expanded={anchor !== null}
                aria-controls={anchor ? id : undefined}
                onClick={open}
                sx={{ width: 20, height: 20, fontSize: 12, fontWeight: 700, ml: 0.25, border: '1px solid currentColor' }}
            >?</IconButton>
            <Popover
                id={id}
                open={anchor !== null}
                anchorEl={anchor}
                onClose={() => setAnchor(null)}
                transitionDuration={0}
                slotProps={{ paper: { sx: { p: 2, maxWidth: 320 } } }}
            >
                <Typography variant='subtitle2' component='h3'>{entry.name}</Typography>
                <Typography variant='body2' sx={{ my: 1 }}>{entry.meaning}</Typography>
                <Link component={RouterLink} to={`/glossary#${term}`} onClick={() => setAnchor(null)} variant='body2'>{text.openGlossary}</Link>
            </Popover>
        </>
    );
};

/** Places a glossary hint right after a chip without changing the chip itself. */
export const WithGlossary = ({ term, children }: { term: GlossaryTermKey; children: ReactNode }) => (
    <Box component='span' sx={{ display: 'inline-flex', alignItems: 'center' }}>
        {children}
        <GlossaryHint term={term} />
    </Box>
);
