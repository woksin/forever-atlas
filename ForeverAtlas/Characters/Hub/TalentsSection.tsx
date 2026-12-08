// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useSpecSnapshot } from '../Talents/SpecSnapshot/useSpecSnapshot';
import { TalentsForCharacter } from '../Talents/Observing/Observing';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

export const TalentsSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub: { talents: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const [result] = TalentsForCharacter.use({ characterId: Guid.parse(characterId) });
    const spec = useSpecSnapshot(Guid.parse(workspaceId), Guid.parse(characterId));
    const snapshot = result.data?.[0];
    const tabs = (snapshot?.tabs ?? []).slice().sort((left, right) => left.index - right.index);
    const rankedTabs = tabs.map(tab => ({ ...tab, talents: (tab.talents ?? []).filter(talent => talent.rank > 0) }))
        .filter(tab => tab.talents.length > 0);
    const spent = tabs.map(tab => tab.pointsSpent ?? '?').join('/') || text.unknown;

    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(snapshot?.observedAt, snapshot?.completeness)}
            observedAt={snapshot?.observedAt}
            howToImport={text.howToImport}
            footer={<p className='hub-section__text'>{spec.line}</p>}>
            <p className='hub-section__text'>{format.fill(text.pointsPerTab, { points: spent })}</p>
            <p className='hub-section__text'>{format.fill(text.unspent, { points: snapshot?.unspentPoints ?? text.unknown })}</p>
            {rankedTabs.length > 0 ? (
                <details>
                    <summary className='hub-section__text'>{text.rankedTalents}</summary>
                    {rankedTabs.map(tab => (
                        <div key={tab.index} className='hub-section__tab'>
                            <h3 className='hub-section__subheading'>{tab.name ?? format.fill(text.tab, { index: tab.index })}</h3>
                            <HubRows label={tab.name ?? format.fill(text.tab, { index: tab.index })}>
                                {tab.talents.map(talent => <li key={talent.index}>{talent.name} ({talent.rank}/{talent.maxRank})</li>)}
                            </HubRows>
                        </div>
                    ))}
                </details>
            ) : <p className='hub-section__text hub-section__text--secondary'>{text.none}</p>}
        </HubSection>
    );
};
