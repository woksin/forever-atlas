// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { BuildMarker } from './BuildMarkers';
import { markersInWindow, markerTime } from './buildMarkerWindow';
import { buildMarkerText } from './buildMarkerText';

interface Props {
    markers: readonly BuildMarker[];
    from: number;
    through: number;
}

/** Text equivalent for chart annotations, also used next to rate comparisons. */
export const BuildMarkerNotes = ({ markers, from, through }: Props) => {
    const text = useTranslation(buildMarkerText);
    const { fill, instant, locale } = useMessageFormat();
    const visible = markersInWindow(markers, from, through);
    if (visible.length === 0) return null;

    const changed = (field: string, didChange: boolean) => didChange ? fill(text.changed, { field }) : field;
    const describe = (marker: BuildMarker) => {
        const state = marker.seasonActive == null ? text.unknown : marker.seasonActive ? text.active : text.inactive;
        return [
            changed(fill(text.build, { value: marker.build ?? text.unknown }), marker.buildChanged),
            changed(fill(text.interface, { value: marker.interfaceVersion ?? text.unknown }), marker.interfaceChanged),
            changed(fill(text.season, { state, id: marker.activeSeasonId ?? text.unknown }), marker.seasonChanged),
        ].join(' · ');
    };
    return (
        <Box sx={{ color: 'text.secondary', overflowWrap: 'anywhere' }}>
            {visible.some(marker => markerTime(marker) > from) &&
                <Typography component='p' variant='caption' color='text.primary'>{text.spansChange}</Typography>}
            <Box component='details' sx={{ typography: 'caption' }}>
                <summary>{fill(text.summary, { count: visible.length })}</summary>
                <Typography component='p' variant='caption'>{text.source}</Typography>
                <Box component='ul' sx={{ my: 0.5, pl: 2 }}>
                    {visible.map(marker => {
                        const fields = describe(marker);
                        return <li key={`${markerTime(marker)}:${fields}`}>
                            {fill(text.observed, { when: instant(marker.observedAt), age: formatRelative(marker.observedAt, undefined, locale) })} · {fields}
                        </li>;
                    })}
                </Box>
            </Box>
        </Box>
    );
};
