// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { RuleHelp } from '../../RuleHelp/RuleHelp';
import { AtlasLink } from '../../Design/AtlasLink';
import { type CapEstimate, useInstanceCapText } from './useInstanceCapText';
import '../agenda.css';

/** The same unverified next-slot estimate and provenance on every surface. */
export const InstanceCapSummary = ({ estimate }: { estimate?: CapEstimate | null }) => {
    const cap = useInstanceCapText();
    return <>
        <p className='agenda-text agenda-text--small'>{cap.range(estimate)}<RuleHelp rule='instance-entry-cap' /></p>
        {estimate && <p className='agenda-text agenda-text--small agenda-secondary'>{cap.counts(estimate)}</p>}
    </>;
};

export const InstanceCapSources = ({ scenarios }: { scenarios: readonly CapEstimate['scenarios'][number][] }) => {
    const cap = useInstanceCapText();
    return scenarios.map(scenario => {
        const { label, limits } = cap.scenario(scenario);
        return <div className='agenda-caption agenda-secondary' key={JSON.stringify([scenario.source, scenario.sourceUrl, limits])}>
            {scenario.sourceUrl ? <AtlasLink href={scenario.sourceUrl} target='_blank' rel='noopener noreferrer'>{label}</AtlasLink> : label}
            {': '}{limits}
        </div>;
    });
};
