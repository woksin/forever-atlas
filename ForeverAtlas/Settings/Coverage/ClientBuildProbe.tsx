// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box } from '@mui/material';
import type { CharacterDetail } from '../../Characters/Roster/Detail/Detail';
import { settingsText } from '../settingsText';

export const ClientBuildProbe = ({ build }: { build: CharacterDetail['clientBuild'] }) => {
    const { coverage: { clientFacts, facts } } = useTranslation(settingsText);
    if (!build) return null;
    const observations = Object.entries({
        [facts.version]: build.version,
        [facts.build]: build.build,
        [facts.buildDate]: build.date,
        [facts.interface]: build.tocVersion,
        [facts.realm]: build.realm,
        [facts.normalizedRealm]: build.normalizedRealm,
        [facts.portal]: build.portal,
        [facts.projectId]: build.projectId,
        [facts.hardcoreActive]: build.hardcoreActive,
        [facts.seasonActive]: build.seasonActive,
        [facts.activeSeasonId]: build.activeSeasonId,
    }).filter(([, value]) => value != null);
    if (observations.length === 0) return null;

    return (
        <Box component='details' sx={{ mt: 0.5 }}>
            <summary>{clientFacts}</summary>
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
