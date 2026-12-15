// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { RuleHelp } from '../../../RuleHelp/RuleHelp';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useNow } from '../../../Agenda/useNow';
import { formatRange } from '../../../Design/evidence';
import { formatCopper, formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { type MarketOption } from '../../../Market/MarketOption';
import { ProfessionsTable } from '../../ProfessionsTable';
import { IdleCooldownRow, IdleCooldownsForWorkspace, IdleCraftValue } from './Idle';
import { idleCooldownText } from './idleCooldownText';

const useValueLabel = () => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    return ({ minimumCopper, maximumCopper }: IdleCraftValue): string => {
        const low = minimumCopper == null ? null : formatCopper(minimumCopper, format.locale);
        const high = maximumCopper == null ? null : formatCopper(maximumCopper, format.locale);
        if (low !== null && high !== null) return formatRange(low, high, format.locale);
        if (low !== null) return format.fill(text.minimum, { amount: low });
        if (high !== null) return format.fill(text.maximum, { amount: high });
        return text.unknown;
    };
};

const ValueEvidence = ({ value, now }: { value?: IdleCraftValue | null; now: Date }) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const valueLabel = useValueLabel();
    if (value == null) return text.unknown;

    return <>
        {valueLabel(value)}
        <span className='professions-text professions-text--caption professions-text--secondary professions-text--block'>
            {format.fill(text.source, {
                basis: value.isAuction ? text.reference : text.floor,
                source: value.source,
                age: formatRelative(value.observedAt, now, format.locale),
            })}
        </span>
        <PriceHistoryLabel depth={value.historyDepth} />
        {value.isAuction && !value.historyDepth && <span className='professions-text professions-text--caption professions-text--secondary professions-text--block'>
            {value.sampleCount == null ? text.samplesUnknown : format.fill(text.samples, { count: value.sampleCount })}
        </span>}
    </>;
};

const IdleCooldownTable = ({ rows, now }: { rows: IdleCooldownRow[]; now: Date }) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const headings = [text.character, text.recipe, text.readySince, text.estimatedMissed, text.value];
    return (
        <ProfessionsTable label={text.title}>
            <thead><tr>{headings.map(heading => <th key={heading} scope='col'>{heading}</th>)}</tr></thead>
            <tbody>
                {rows.map(row => <tr key={String(row.timerId)}>
                    <th scope='row'>{row.characterName}</th>
                    <td>{row.label}</td>
                    <td>
                        {formatRelative(row.readySince, now, format.locale)} · {row.isInferredReady ? text.inferred : text.confirmed}
                        <span className='professions-text professions-text--caption professions-text--secondary professions-text--block'>
                            {format.fill(text.observed, { age: formatRelative(row.recordedAt, now, format.locale) })}
                        </span>
                    </td>
                    <td>{text.durationUnknown}</td>
                    <td><ValueEvidence value={row.valuePerCraft} now={now} /></td>
                </tr>)}
            </tbody>
        </ProfessionsTable>
    );
};

interface IdleCooldownPanelProps {
    workspaceId: Guid;
    market?: MarketOption;
    revision: string;
}

const IdleCooldownView = ({ workspaceId, market, revision }: IdleCooldownPanelProps) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const now = useNow(60_000);
    const args = { workspaceId, marketKey: market?.key };
    const [result, refresh] = IdleCooldownsForWorkspace.use(args);
    useRefreshOn(`${now.getTime()}:${revision}`, () => { refresh(args); });
    const data = result.isReady && result.hasData ? result.data : undefined;
    return (
        <Panel title={text.title}>
            <QueryState {...result} hasData={result.hasData}>
                {data && <>
                    {data.rows.length === 0 ? <p className='professions-text professions-text--secondary'>{text.empty}</p> : <>
                        <p className='professions-text professions-text--body professions-text--secondary'>{text.explanation}<RuleHelp rule='cooldown-types' /></p>
                        <IdleCooldownTable rows={data.rows} now={now} />
                        <span className='professions-text professions-text--caption professions-text--secondary'>
                            {text.valueNote}{market && ` ${format.fill(text.marketNote, { market: market.label })}`}
                        </span>
                    </>}
                    <span className='professions-text professions-text--caption professions-text--secondary'>{format.fill(text.excluded, { count: data.charactersWithoutKnownTimers })}</span>
                </>}
            </QueryState>
        </Panel>
    );
};

export const IdleCooldownPanel = ({ isDemo, market, ...props }: IdleCooldownPanelProps & { isDemo: boolean }) => {
    if (isDemo) return null;
    const realMarket = market?.isFixture ? undefined : market;
    return <IdleCooldownView key={realMarket?.key ?? ''} market={realMarket} {...props} />;
};
