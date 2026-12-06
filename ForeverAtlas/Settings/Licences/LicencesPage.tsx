// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Link, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { bundledLibraries, upstreamAddons, type LicenceEntry } from './licenceInventory';
import { licencesText } from './licencesText';

export const licencesPath = '/settings/licences';

const LicenceList = ({ entries }: { entries: readonly LicenceEntry[] }) => {
    const text = useTranslation(licencesText);
    return <Box component='ul' sx={{ m: 0, pl: 3 }}>
        {entries.map(({ name, licence, href }) => <Typography component='li' key={name}>
            <Link href={href} target='_blank' rel='noopener noreferrer'>{name}</Link>{' — '}{licence ?? text.unknown}
        </Typography>)}
    </Box>;
};

export const LicencesPage = () => {
    const text = useTranslation(licencesText);
    return <Stack spacing={3}>
        <Box>
            <Link component={RouterLink} to='/settings#versions-updates'>{text.back}</Link>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
        </Box>
        <Stack component='section' aria-labelledby='bundled-licences' spacing={1}>
            <Typography variant='h2' component='h2' id='bundled-licences'>{text.libraries}</Typography>
            <Typography color='text.secondary'>{text.libraryNote}</Typography>
            <LicenceList entries={bundledLibraries} />
        </Stack>
        <Stack component='section' aria-labelledby='upstream-licences' spacing={1}>
            <Typography variant='h2' component='h2' id='upstream-licences'>{text.upstream}</Typography>
            <Typography color='text.secondary'>{text.upstreamNote}</Typography>
            <LicenceList entries={upstreamAddons} />
        </Stack>
    </Stack>;
};
