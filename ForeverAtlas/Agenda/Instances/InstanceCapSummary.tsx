// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link, Typography } from '@mui/material';
import { type CapEstimate, useInstanceCapText } from './useInstanceCapText';

/** The same unverified next-slot estimate and provenance on every surface. */
export const InstanceCapSummary = ({ estimate }: { estimate?: CapEstimate | null }) => {
    const cap = useInstanceCapText();
    return <>
        <Typography variant='body2'>{cap.range(estimate)}</Typography>
        {estimate && <>
            <Typography variant='body2' color='text.secondary'>{cap.counts(estimate)}</Typography>
            {estimate.scenarios.map(scenario => {
                const { label, limits } = cap.scenario(scenario);
                return <Typography variant='caption' component='div' color='text.secondary' key={scenario.source}>
                    {scenario.sourceUrl ? <Link href={scenario.sourceUrl} target='_blank' rel='noopener noreferrer'>{label}</Link> : label}
                    {': '}{limits}
                </Typography>;
            })}
        </>}
    </>;
};
