// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box } from '@mui/material';
import type { CharacterDetail } from '../../Characters/Roster/Detail/Detail';

export const ClientBuildProbe = ({ build }: { build: CharacterDetail['clientBuild'] }) => {
    if (!build) return null;
    const observations = Object.entries({
        'Version': build.version,
        'Build': build.build,
        'Build date': build.date,
        'Interface': build.tocVersion,
        'Realm': build.realm,
        'Normalized realm': build.normalizedRealm,
        'Portal': build.portal,
        'Project ID': build.projectId,
        'Hardcore active': build.hardcoreActive,
        'Season active': build.seasonActive,
        'Active season ID': build.activeSeasonId,
    }).filter(([, value]) => value != null);
    if (observations.length === 0) return null;

    return (
        <Box component='details' sx={{ mt: 0.5 }}>
            <summary>Observed client facts</summary>
            <Box component='dl' sx={{ my: 0.5, overflowWrap: 'anywhere' }}>
                {observations.map(([label, value]) => (
                    <Box key={label} sx={{ mb: 0.5 }}>
                        <dt>{label}</dt>
                        <Box component='dd' sx={{ m: 0, color: 'text.secondary' }}>{String(value)}</Box>
                    </Box>
                ))}
            </Box>
        </Box>
    );
};
