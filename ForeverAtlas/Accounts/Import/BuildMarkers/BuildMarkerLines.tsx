// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { BuildMarker } from './BuildMarkers';
import { markersInWindow, markerTime } from './buildMarkerWindow';
import './BuildMarkers.css';

interface Props {
    markers: readonly BuildMarker[];
    from: number;
    through: number;
    x: (time: number) => number;
    top: number;
    bottom: number;
}

export const BuildMarkerLines = ({ markers, from, through, x, top, bottom }: Props) => {
    const dates = new Set(markersInWindow(markers, from, through).map(markerTime));
    return <g aria-hidden='true'>
        {[...dates].map(at => <line key={at} className='build-marker-line' x1={x(at)} x2={x(at)} y1={top} y2={bottom}
            strokeDasharray='2 3' strokeWidth={1.5} />)}
    </g>;
};
