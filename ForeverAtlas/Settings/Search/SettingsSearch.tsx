// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Stack, TextField, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsSearchText } from './settingsSearchText';
import { SettingsSectionLink } from './SettingsSectionLink';
import { useSettingsIndex } from './useSettingsIndex';

export const SettingsSearch = () => {
    const text = useTranslation(settingsSearchText);
    const { locale } = useMessageFormat();
    const headingId = useId();
    const [input, setInput] = useState('');
    const index = useSettingsIndex();
    const normalize = (value: string) => value.normalize('NFC').toLocaleLowerCase(locale);
    const terms = normalize(input).trim().split(/\s+/).filter(Boolean);
    const matches = terms.length ? index.filter(entry => {
        const searchable = normalize(`${entry.name} ${entry.description}`);
        return terms.every(term => searchable.includes(term));
    }) : [];

    return (
        <Stack component='section' aria-labelledby={headingId} spacing={1.5}>
            <Typography id={headingId} variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.title}</Typography>
            <TextField type='search' size='small' label={text.label} value={input} sx={{ maxWidth: 520 }}
                onChange={event => setInput(event.target.value)} />
            {!!terms.length && (matches.length === 0
                ? <Typography role='status' color='text.secondary'>{text.noMatches}</Typography>
                : <Box component='ul' sx={{ my: 0, pl: 3 }}>
                    {matches.map(match => <Box component='li' key={match.id} sx={{ mb: 1 }}>
                        <SettingsSectionLink path={match.path}>{match.name}</SettingsSectionLink>
                        <Typography variant='body2' color='text.secondary'>{match.description}</Typography>
                    </Box>)}
                </Box>)}
        </Stack>
    );
};
