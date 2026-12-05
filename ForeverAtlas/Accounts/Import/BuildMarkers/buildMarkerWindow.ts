// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { BuildMarker } from './BuildMarkers';

export const markerTime = (marker: BuildMarker): number => new Date(marker.observedAt).getTime();

export const markersInWindow = (markers: readonly BuildMarker[], from: number, through: number): BuildMarker[] =>
    markers.filter(marker => {
        const at = markerTime(marker);
        return from <= at && at <= through;
    });
