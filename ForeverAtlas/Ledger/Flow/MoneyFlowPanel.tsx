// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useRef, useState, type MouseEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DateOnly, type Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { chartText } from '../../Design/chartText';
import { coins } from '../../Design/coins';
import { designText } from '../../Design/designText';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { QueryState } from '../../Design/QueryState';
import { useBreakpointDown } from '../../Design/useMediaQuery';
import { RowPageControls } from '../../Design/RowWindow';
import { formatInstant, formatSignedCopper } from '../../Farming/money';
import { useCharacterNames, type CharacterNames } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatRaidDate } from '../Gdkp/Listing/GdkpLedgerPanel';
import { LedgerLineStatus } from '../LedgerLineStatus';
import { LedgerOrigin } from '../LedgerOrigin';
import { ledgerText } from '../ledgerText';
import type { LedgerLine } from '../Statement/Statement';
import { useLedgerLabels } from '../useLedgerLabels';
import { LedgerFlowForWorkspace, LedgerFlowStatementForEdge, type LedgerFlowEdge, type LedgerFlowForWorkspaceParameters, type LedgerFlowNode } from './Flow';
import { LedgerFlowNodeKind } from './LedgerFlowNodeKind';
import { flowWidth, layoutMoneyFlow, nodeWidth } from './moneyFlowLayout';
import { moneyFlowText } from './moneyFlowText';
import './MoneyFlowPanel.css';

const periods = [7, 30, 90] as const;
type Period = typeof periods[number];

const browserPeriod = (days: Period) => {
    const today = new Date();
    const day = (offset: number) => DateOnly.fromDate(new Date(today.getFullYear(), today.getMonth(), today.getDate() + offset));
    return { from: day(1 - days), until: day(1), timeZoneId: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC' };
};

const useNodeLabel = (characters: CharacterNames) => {
    const text = useTranslation(moneyFlowText);
    const { categoryLabels } = useLedgerLabels();
    return (node: LedgerFlowNode): string => {
        if (node.kind === LedgerFlowNodeKind.unknown) return text.account;
        if (node.kind === LedgerFlowNodeKind.other) return text.other;
        if (node.category !== undefined && node.category !== null) return categoryLabels[node.category];
        return characters.nameOf(node.characterId);
    };
};

type BandLink = (event: MouseEvent<Element>, edge: LedgerFlowEdge) => void;
interface FlowMapProps {
    bands: readonly LedgerFlowEdge[];
    labelOf: (node: LedgerFlowNode) => string;
    statementId: string;
    open: BandLink;
}

const compact = (label: string) => label.length > 24 ? `${label.slice(0, 23)}…` : label;

const FlowMap = ({ bands, labelOf, statementId, open }: FlowMapProps) => {
    const text = useTranslation(moneyFlowText);
    const alternative = useTranslation(chartText);
    const format = useMessageFormat();
    const layout = useMemo(() => layoutMoneyFlow(bands), [bands]);
    const arrow = useId();
    const amount = (edge: LedgerFlowEdge) => coins(edge.copper, format.locale);
    const lines = (edge: LedgerFlowEdge) => edge.lineCount.toLocaleString(format.locale);
    const bandLabel = (edge: LedgerFlowEdge) => format.fill(text.band, {
        from: labelOf(edge.from), to: labelOf(edge.to), amount: amount(edge), lines: lines(edge),
    });
    const isNarrow = useBreakpointDown('sm');
    const map = (
        <div className='money-flow__scroll' role='region' aria-label={text.title} tabIndex={0}>
            <svg className='money-flow__plot' viewBox={`0 0 ${flowWidth} ${layout.height}`} role='group' aria-label={text.title}>
                <defs>
                    <marker id={arrow} viewBox='0 0 8 8' refX={8} refY={4} markerWidth={8} markerHeight={8} markerUnits='userSpaceOnUse' orient='auto'>
                        <path d='M 0 0 L 8 4 L 0 8 Z' fill='currentColor' />
                    </marker>
                </defs>
                <g className='money-flow__key' aria-hidden='true'>
                    <text x={174} y={19} textAnchor='end'>{text.income}</text>
                    <text x={454} y={19} textAnchor='middle'>{text.characters}</text>
                    <text x={747} y={19}>{text.expenses}</text>
                </g>
                {layout.bands.map(({ edge, path, stroke, transfer }) => (
                    <a key={edge.key} href={`#${statementId}`} onClick={event => open(event, edge)} aria-label={bandLabel(edge)}
                        data-flow={transfer ? 'transfer' : edge.from.kind === LedgerFlowNodeKind.income ? 'income' : 'expense'}>
                        <title>{bandLabel(edge)}</title>
                        <path d={path} fill='none' stroke='transparent' strokeWidth={Math.max(12, stroke)} aria-hidden='true' />
                        <path className='money-flow__band' d={path} fill='none' stroke='currentColor' strokeWidth={stroke}
                            markerEnd={transfer ? `url(#${arrow})` : undefined} />
                    </a>
                ))}
                {layout.nodes.map(({ node, column, x, y, height, copper }) => (
                    <g key={node.key} aria-hidden='true' pointerEvents='none'>
                        <title>{labelOf(node)}</title>
                        <rect x={x} y={y} width={nodeWidth} height={height} rx={2} />
                        <text x={column === 'income' ? x - 10 : column === 'expense' ? x + nodeWidth + 10 : x + nodeWidth / 2}
                            y={column === 'character' ? y - 5 : y + 4} textAnchor={column === 'income' ? 'end' : column === 'expense' ? 'start' : 'middle'}>
                            {compact(labelOf(node))}
                        </text>
                        {column !== 'character' && <text className='money-flow__amount' x={column === 'income' ? x - 10 : x + nodeWidth + 10} y={y + 21}
                            textAnchor={column === 'income' ? 'end' : 'start'}>{coins(copper, format.locale)}</text>}
                    </g>
                ))}
            </svg>
        </div>
    );
    const table = (
        <NativeCardTable layout='brief' aria-label={text.title} density='compact'>
            <thead><tr>{[text.from, text.to, text.amount, text.lines].map(label => <th key={label} scope='col'>{label}</th>)}</tr></thead>
            <tbody>{bands.map(edge => <tr key={edge.key}>
                <th scope='row'>{labelOf(edge.from)}</th>
                <td>{labelOf(edge.to)}</td><td>{amount(edge)}</td>
                <td><a href={`#${statementId}`} aria-label={bandLabel(edge)} onClick={event => open(event, edge)}>{lines(edge)}</a></td>
            </tr>)}</tbody>
        </NativeCardTable>
    );
    const [first, second, showSecond] = isNarrow ? [table, map, alternative.showChart] : [map, table, alternative.showTable];
    return <>
        {first}
        <details>
            <summary>{showSecond}</summary>
            {second}
        </details>
    </>;
};

const StatementRows = ({ rows, title, characters }: { rows: readonly LedgerLine[]; title: string; characters: CharacterNames }) => {
    const text = useTranslation(moneyFlowText);
    const { page } = useTranslation(ledgerText);
    const { evidence } = useTranslation(designText);
    const { categoryLabels, originLabels, statusLabels } = useLedgerLabels();
    const { locale } = useMessageFormat();
    return (
        <NativeCardTable layout='brief' aria-label={title} density='compact'>
            <thead><tr>{page.flowHeadings.slice(0, 6).map(label => <th key={label} scope='col'>{label}</th>)}</tr></thead>
            <tbody>{rows.map(line => <tr key={line.key}>
                <td>{line.origin === LedgerOrigin.gdkp ? formatRaidDate(line.at, locale) : formatInstant(line.at, evidence.unknown, locale)}</td>
                <td>{line.characterId ? characters.nameOf(line.characterId) : text.account}</td>
                <td className='native-card-table__title'>{categoryLabels[line.category]}</td>
                <td>{line.description}</td>
                <td>{originLabels[line.origin]}{line.status === LedgerLineStatus.internalTransfer && <div>{statusLabels[line.status]}</div>}</td>
                <td className='ledger-table__gold'>{formatSignedCopper(line.signedCopper, true, locale)}</td>
            </tr>)}</tbody>
        </NativeCardTable>
    );
};

const BandStatement = ({ args, edgeKey, title, characters }: {
    args: LedgerFlowForWorkspaceParameters; edgeKey: string; title: string; characters: CharacterNames;
}) => {
    const text = useTranslation(moneyFlowText);
    const [position, setPosition] = useState({ offset: 0, limit: 0 });
    const { offset } = position;
    const [result] = LedgerFlowStatementForEdge.use({ ...args, edgeKey, offset });
    const { lines, pageSize = position.limit, totalLines = 0 } = result.data ?? {};
    const count = lines?.length ?? 0;
    const hasNext = offset + count < totalLines;
    return (
        <>
            <h3 className='ledger-heading'>{title}</h3>
            <QueryState {...result} hasData={!!lines} isEmpty={totalLines === 0} emptyMessage={text.noLines}>
                {lines && <StatementRows rows={lines} title={title} characters={characters} />}
            </QueryState>
            {(offset > 0 || hasNext) && <RowPageControls offset={offset} limit={pageSize} count={count} total={totalLines}
                hasNext={hasNext} ready={!!lines} setOffset={next => setPosition({ offset: next, limit: pageSize })} />}
        </>
    );
};

export const MoneyFlowPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(moneyFlowText);
    const format = useMessageFormat();
    const characters = useCharacterNames(workspaceId.toString());
    const labelOf = useNodeLabel(characters);
    const [period, setPeriod] = useState<Period>(30);
    const [edgeKey, setEdgeKey] = useState<string>();
    const id = useId();
    const statement = useRef<HTMLDivElement>(null);
    const args = { workspaceId, ...browserPeriod(period) };
    const [result] = LedgerFlowForWorkspace.use(args);
    const { bands } = result.data ?? {};
    const selected = bands?.find(band => band.key === edgeKey);
    const title = selected ? format.fill(text.bandStatement, { from: labelOf(selected.from), to: labelOf(selected.to) }) : text.statement;
    const select: BandLink = (event, edge) => {
        event.preventDefault();
        setEdgeKey(edge.key);
        statement.current?.focus();
    };
    return (
        <Surface as='section' className='ledger-panel ledger-panel--roomy' aria-labelledby={`${id}-title`}>
            <h2 id={`${id}-title`} className='ledger-heading'>{text.title}</h2>
            <LabeledDropdown label={text.period} value={period} onChange={days => { setEdgeKey(undefined); setPeriod(days); }}
                options={periods.map(days => ({ value: days, label: format.fill(text.lastDays, { days }) }))} />
            <p className='ledger-text ledger-text--secondary'>{text.summary}</p>
            <QueryState {...result} hasData={!!bands} isEmpty={bands?.length === 0} emptyMessage={text.empty}>
                {bands && <FlowMap bands={bands} labelOf={labelOf} statementId={`${id}-statement`} open={select} />}
            </QueryState>
            <div id={`${id}-statement`} ref={statement} tabIndex={-1} role='region' aria-label={title}>
                {selected && <BandStatement key={`${args.from}:${args.until}:${selected.key}`}
                    args={args} edgeKey={selected.key} title={title} characters={characters} />}
            </div>
        </Surface>
    );
};
