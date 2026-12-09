// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { ReactNode } from 'react';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { OpportunityReason } from '../OpportunityReason';
import { OpportunityStatus } from '../OpportunityStatus';
import { ScenarioKind } from '../ScenarioKind';
import { BookEvidenceView, OpportunityBookView, OpportunityScenario } from './Lab';
import { useLabFormat } from './useLabFormat';
import '../opportunities.css';

const Facts = ({ rows }: { rows: [string, ReactNode][] }) => <dl className='opportunities-facts'>
    {rows.map(([label, value]) => <div key={label}>
        <dt>{label}</dt>
        <dd>{value}</dd>
    </div>)}
</dl>;

export const Evidence = ({ book, evaluation, model }: { book: OpportunityBookView; evaluation?: BookEvidenceView; model?: string }) => {
    const { text, dateTime } = useLabFormat();
    const evidence = evaluation ?? book.evidence;
    return <Surface as='section' className='opportunities-card'>
        <div className='opportunities-stack'>
            <h2 className='opportunities-heading opportunities-heading--3'>{text.evidence}</h2>
            <Facts rows={[
                [text.market, `${book.marketKey} · ${book.sample}`], [text.source, `${evidence.source} · ${evidence.snapshotId}`],
                [text.build, evidence.gameBuild], [text.coverage, evidence.coverage === 'Complete' ? text.complete : evidence.coverage],
                [text.observed, dateTime(evidence.observedAt)], [text.retrieved, dateTime(evidence.retrievedAt)],
                [text.expires, dateTime(evidence.validUntil)], [text.asOf, dateTime(evidence.asOf)],
                [text.model, model ?? '—'],
            ]} />
            <p className='opportunities-text'>{text.assumptions}</p>
            <p className='opportunities-text'>{text.feeNote}</p>
        </div>
    </Surface>;
};

const OutcomeTable = ({ result }: { result: OpportunityScenario }) => {
    const { text, copper, quantity } = useLabFormat();
    const labels = {
        [ScenarioKind.collapse]: text.collapse, [ScenarioKind.base]: text.base,
        [ScenarioKind.optimistic]: text.optimistic, [ScenarioKind.allAtTarget]: text.allAtTarget,
    };
    const headings = [text.targetUnits, text.unsold, text.netSales, text.fallbackSales, text.residual, text.cash, text.gain];
    return <div className='opportunities-stack'>
        <h2 className='opportunities-heading opportunities-heading--3'>{text.outcomes}</h2>
        <NativeCardTable aria-label={text.outcomes} layout='scroll'>
            <thead><tr><th scope='col'>{text.scenario}</th>{headings.map(heading =>
                <th key={heading} scope='col' className='opportunities-align-end'>{heading}</th>)}</tr></thead>
            <tbody>{result.outcomes.map(row => <tr key={row.kind}>
                <th scope='row'>{labels[row.kind]}</th>
                <td className='opportunities-align-end opportunities-number'>{quantity(row.targetUnits)}</td>
                <td className='opportunities-align-end opportunities-number'>{quantity(row.unsoldUnits)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.saleNetCopper)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.fallbackSaleNetCopper)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.residualCopper)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.cashDeltaCopper)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.economicGainCopper)}</td>
            </tr>)}</tbody>
        </NativeCardTable>
        <Facts rows={[
            [text.minTarget, result.minimumTargetUnits == null ? text.infeasible : quantity(result.minimumTargetUnits)],
            [text.breakEven, result.breakEvenUnitCopper == null ? text.infeasible : copper(result.breakEvenUnitCopper)],
        ]} />
    </div>;
};

export const ScenarioResult = ({ result, prefix }: { result: OpportunityScenario; prefix: boolean }) => {
    const { text, copper, quantity, ask, percent } = useLabFormat();
    const status = result.status === OpportunityStatus.stale ? text.stale :
        result.status === OpportunityStatus.blocked ? text.blocked : text.unknown;
    const reasons: Partial<Record<OpportunityReason, string>> = {
        [OpportunityReason.demoDisabled]: text.disabled, [OpportunityReason.bookUnavailable]: text.unavailableBook,
        [OpportunityReason.expiredEvidence]: text.expiredBook, [OpportunityReason.invalidInputs]: text.invalid,
        [OpportunityReason.depthUnavailable]: text.missingDepth, [OpportunityReason.ownershipUnverified]: text.unknownOwnership,
        [OpportunityReason.ownLotsInBook]: text.ownLots, [OpportunityReason.insufficientDepth]: text.insufficient,
        [OpportunityReason.cashCapExceeded]: text.exceedsCap, [OpportunityReason.exitAssumptionsRequired]: text.missingExit,
        [OpportunityReason.sellThroughExceedsFill]: text.exceedsFill, [OpportunityReason.outOfRange]: text.outOfRange,
    };
    const fill = result.acquisition;
    return <div className='opportunities-stack opportunities-stack--loose' aria-live='polite'>
        {result.status !== OpportunityStatus.available && <div role='alert'><Message severity='warn' live={false}>
            <strong>{status}</strong> · {reasons[result.reason] ?? text.unknown}
        </Message></div>}
        {fill && <Surface as='section' className='opportunities-card'>
            <h2 className='opportunities-heading opportunities-heading--3'>{text.acquisition}</h2>
            <Facts rows={[
                [text.acquired, quantity(fill.units)], [text.unfilled, quantity(fill.unfilledUnits)], [text.excess, quantity(fill.excessUnits)],
                [text.purchase, copper(fill.costCopper)], [text.required, copper(result.cashRequiredCopper)],
                [text.average, ask(fill.average)], [text.marginal, ask(fill.marginalAsk)],
                ...(prefix ? ([[text.next, fill.nextAsk ? ask(fill.nextAsk) : text.nextUnknown],
                    [text.gap, percent(fill.gapPercent)]] satisfies [string, ReactNode][]) : []),
                ...(fill.lotIds.length ? ([[text.chosenLots, fill.lotIds.join(', ')]] satisfies [string, ReactNode][]) : []),
            ]} />
        </Surface>}
        {result.outcomes.length > 0 && <OutcomeTable result={result} />}
    </div>;
};
