// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { CollectionScorePanel } from '../Score/CollectionScorePanel';
import { WhoStillNeedsIt } from './WhoStillNeedsIt';
import { QueryState } from '../../../Design/QueryState';
import { FoldedSection, type FoldedSectionProps } from '../../../Design/FoldedSection';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import { CollectionProgressInWorkspace, type CollectionProgress, type CollectionSection } from './Progress';
import { collectionProgressText } from './collectionProgressText';
import './CollectionProgressPanel.css';

const Section = ({ section }: { section: CollectionSection }) => {
    const text = useTranslation(collectionProgressText);
    const { format } = useMarketFormat();
    const kind = text.kinds[section.kind as keyof typeof text.kinds];
    return <>
        <details>
            <summary>{kind} · {section.observed.length ? format.fill(text.observed, { count: format.number(section.observed.length) }) : text.noEvidence}
                {section.catalogCount != null && section.catalogObservedCount != null && ` · ${format.fill(text.covered, {
                    seen: format.number(section.catalogObservedCount), total: format.number(section.catalogCount),
                })}`}</summary>
            {section.observed.length > 0 && <p>{section.observed.join(' · ')}</p>}
        </details>
        {section.notObserved.length > 0 && <details>
            <summary>{kind} · {text.missing}</summary>
            <p className='collection-progress-panel__note'>{text.missingNotice}</p>
            <p>{section.notObserved.join(' · ')}</p>
        </details>}
    </>;
};

const Scope = ({ row, choice, onChoose }: { row: CollectionProgress } & Pick<FoldedSectionProps, 'choice' | 'onChoose'>) => {
    const text = useTranslation(collectionProgressText);
    const { dateTime, price, format } = useMarketFormat();
    const observed = row.sections.reduce((total, section) => total + section.observed.length, 0);
    const title = row.character ? format.fill(text.character, { name: row.character }) : text.workspace;
    return <FoldedSection title={`${title} · ${format.fill(text.observed, { count: format.number(observed) })}`} level='h3' choice={choice} onChoose={onChoose}
        className='collection-progress-panel__scope' titleClassName='collection-progress-panel__name' bodyClassName='collection-progress-panel__body'>
        {row.isDemo && <span className='collection-progress-panel__caption'>{text.demo}</span>}
        {row.character && <p className='collection-progress-panel__note'>{format.fill(text.context, {
            account: row.accountAlias ?? text.unknown, ruleset: row.ruleset && row.ruleset !== 'Unknown' ? row.ruleset : text.unknown,
        })}</p>}
        {row.sections.map(section => <Section key={section.kind} section={section} />)}
        {(row.reputations.length > 0 || row.vendors.length > 0) && <details>
            <summary>{text.next}</summary>
            {row.reputations.length > 0 && <ul role='list'>
                {row.reputations.map(row => <li key={row.label}>{format.fill(text.reputation, {
                    name: row.label, points: format.number(row.remaining),
                })}</li>)}
            </ul>}
            {row.vendors.length > 0 && <>
                <p className='collection-progress-panel__note'>{text.vendorNotice}</p>
                <ul role='list'>
                    {row.vendors.map(row => <li key={row.itemId}>{format.fill(text.vendor, {
                        name: row.name ?? `#${row.itemId}`, vendor: row.vendor, zone: row.zone, price: price(row.priceCopper), time: dateTime(row.observedAt),
                    })}</li>)}
                </ul>
            </>}
        </details>}
    </FoldedSection>;
};

export const CollectionProgressPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(collectionProgressText);
    const [result] = CollectionProgressInWorkspace.use({ workspaceId });
    // Held above QueryState, so new observations keep what the user opened or closed.
    const [choices, setChoices] = useState<Record<string, boolean>>({});
    return <section className='collection-progress-panel' aria-labelledby='collection-progress-title'>
        <h2 id='collection-progress-title'>{text.title}</h2>
        <p className='collection-progress-panel__secondary'>{text.notice}</p>
        <CollectionScorePanel key={`score-${workspaceId.toString()}`} workspaceId={workspaceId} />
        <QueryState {...result} hasData={result.hasData} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            {result.data.length > 0 && <WhoStillNeedsIt key={workspaceId.toString()} rows={result.data} />}
            {result.data.map(row => {
                const key = row.characterId?.toString() ?? 'alts';
                return <Scope key={key} row={row} choice={choices[key]} onChoose={open => setChoices(current => ({ ...current, [key]: open }))} />;
            })}
        </QueryState>
    </section>;
};
