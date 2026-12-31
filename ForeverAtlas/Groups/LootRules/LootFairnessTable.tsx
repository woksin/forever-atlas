import { useId, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { LootFairness, LootFairnessRow } from './Listing/Listing';
import type { LootDecision } from './Listing/LootRulesBook';
import type { LootClause } from './LootClause';
import { lootRulesText } from './lootRulesText';

/** Recorded wins per member. It states what the log holds and draws no conclusion from it. */
export const LootFairnessTable = ({ fairness, showCounter, clauseLabel, children }: {
    fairness?: LootFairness; showCounter: boolean; clauseLabel: (clause: LootClause) => string; children?: ReactNode;
}) => {
    const text = useTranslation(lootRulesText);
    const format = useMessageFormat();
    const headingId = useId();
    const orderId = useId();
    const localDay = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium' });
    // Imported awards only carry a civil date, stored at midnight UTC.
    const importedDay = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const day = ({ award, source }: LootDecision) => (source == null ? localDay : importedDay).format(new Date(award.date));
    const headings = [text.member, text.lastWin, text.wins4Weeks, text.wins12Weeks, text.winsByClause, text.steppedAside12Weeks, ...showCounter ? [text.counter] : []];
    const cells = (row: LootFairnessRow) => <>
        <td>{row.lastWin ? `${day(row.lastWin)} · #${row.lastWin.award.itemId}` : text.noneRecorded}</td>
        <td>{format.number(row.winsIn4Weeks)}</td>
        <td>{format.number(row.winsIn12Weeks)}</td>
        <td>{row.clauses.length ? <ul>{row.clauses.map(({ clause, wins }) =>
            <li key={clause}>{clauseLabel(clause)}: {format.number(wins)}</li>)}</ul> : text.noneRecorded}</td>
        <td>{format.number(row.steppedAsideIn12Weeks)}</td>
        {showCounter && <td>{format.number(row.plusOne)}</td>}
    </>;
    return <>
        <h2 id={headingId} className='agenda-heading'>{text.wins}</h2>
        {fairness ? <>
            {children}
            <p>{format.fill(text.logCoverage, { first: day(fairness.first), last: day(fairness.last) })}{' '}
                {format.fill(text.withoutClause, { count: fairness.withoutClause })}</p>
            <p id={orderId}>{text.winsOrder}{fairness.forgotten && ` ${text.winsForgotten}`}</p>
            <NativeCardTable layout='brief' observeRows className='groups-table' aria-labelledby={headingId} aria-describedby={orderId}>
                <thead><tr>{headings.map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr></thead>
                <tbody>
                    {fairness.members.map(row => <tr key={row.memberId?.toString()}><th scope='row'>{row.label}</th>{cells(row)}</tr>)}
                    {fairness.forgotten && <tr><th scope='row'>{text.forget}</th>{cells(fairness.forgotten)}</tr>}
                </tbody>
            </NativeCardTable>
        </> : <p>{text.noAwards}</p>}
    </>;
};
