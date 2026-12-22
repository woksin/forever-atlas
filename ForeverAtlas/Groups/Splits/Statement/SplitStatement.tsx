import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { CloseGroupSplit, ReopenGroupSplit } from '../Closing/Closing';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MarkGroupSplitPayoutSent, UnmarkGroupSplitPayout } from '../Payouts/Payouts';
import { SplitWeighting } from '../Rules/SplitWeighting';
import { money, type SplitIdentity, type SplitSectionProps } from '../splitScreenTypes';
import { type GroupSplitStatement, StatementForSplit } from './Statement';
import { splitText } from '../splitText';
import '../../../Agenda/agenda.css';

/** The statement's words and money, so the screen and the copied text read the same. */
const useStatementText = () => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const amount = (value: number) => money(value, format.locale);

    const ruleText = (statement: GroupSplitStatement) => [
        statement.rule.weighting === SplitWeighting.equal ? text.equalShares : text.weightedShares,
        format.fill(text.bankerCutRule, { percent: statement.rule.bankerCutPercent }),
        statement.rule.deductAuctionCharges ? text.deducting : text.notDeducting,
        statement.rule.showUnsoldEstimate ? text.showingEstimates : text.realisedOnly,
    ].join(' · ');

    const totals = (statement: GroupSplitStatement): [string, number][] => [
        [text.gross, statement.grossCopper], [text.fees, statement.feesCopper], [text.returned, statement.returnedDepositsCopper],
        [text.lost, statement.lostDepositsCopper], [text.otherCosts, statement.costsCopper], [text.net, statement.netCopper],
        [text.bankerCut, statement.bankerCutCopper], [text.remainder, statement.remainderCopper],
        ...(statement.unsoldEstimateCopper == null ? [] : [[text.unsold, statement.unsoldEstimateCopper] satisfies [string, number]])
    ];

    const checksum = (statement: GroupSplitStatement) => {
        const shares = statement.seats.reduce((sum, seat) => sum + seat.shareCopper, 0);
        const total = shares + statement.bankerCutCopper + statement.deductionsCopper;
        const valid = statement.ready && statement.netCopper >= 0 && total === statement.grossCopper;
        return valid ? format.fill(text.checksum, {
            shares: amount(shares), cut: amount(statement.bankerCutCopper), deductions: amount(statement.deductionsCopper), total: amount(total),
        }) : text.notPayable;
    };

    const copyText = (statement: GroupSplitStatement) => [
        text.statementTitle, ruleText(statement), ...totals(statement).map(([label, value]) => `${label}: ${amount(value)}`), checksum(statement),
        ...statement.seats.map(seat => `${format.fill(text.seat, { seat: seat.seat })}${seat.label ? ` (${seat.label})` : ''}: ${amount(seat.shareCopper)}${seat.sent ? ` · ${text.markedSent}` : ''}`)
    ].join('\n');

    return { text, format, amount, ruleText, totals, checksum, copyText };
};

const CopyStatement = ({ ids }: { ids: SplitIdentity }) => {
    const { text, copyText } = useStatementText();
    const [labels, setLabels] = useState(false);
    const [preview, setPreview] = useState<string>();
    const [status, setStatus] = useState('');
    const [loading, setLoading] = useState(false);
    const review = async () => {
        setLoading(true); setStatus(''); setPreview(undefined);
        try {
            const outcome = await new StatementForSplit().perform({ ...ids, includeLabels: labels });
            if (!outcome.isSuccess || !outcome.hasData || !outcome.data.seats) { setStatus(text.prepareFailed); return; }
            setPreview(copyText(outcome.data));
        } catch { setStatus(text.prepareFailed); }
        finally { setLoading(false); }
    };
    const copy = async () => {
        if (!preview) return;
        try { await navigator.clipboard.writeText(preview); setStatus(text.copied); }
        catch { setStatus(text.copyFailed); }
        finally { setPreview(undefined); setLabels(false); }
    };
    return <div className='split-copy'>
        <h3 className='agenda-heading agenda-heading--sub'>{text.copyHeading}</h3>
        <label><input type='checkbox' checked={labels} disabled={loading} onChange={event => { setLabels(event.currentTarget.checked); setPreview(undefined); }} /> {text.includeLabels}</label>
        <Button variant='outline' disabled={loading} onClick={review}>{text.preview}</Button>
        {preview && <><pre>{preview}</pre><Button onClick={copy}>{text.copyPreview}</Button></>}
        <p role='status'>{status}</p>
    </div>;
};

export const SplitStatement = ({ details, ids, run, sample }: SplitSectionProps & { sample: boolean }) => {
    const { text, format, amount, ruleText, totals, checksum } = useStatementText();
    const [mark] = MarkGroupSplitPayoutSent.use();
    const [unmark] = UnmarkGroupSplitPayout.use();
    const [close] = CloseGroupSplit.use();
    const [reopen] = ReopenGroupSplit.use();
    const { split, statement } = details;
    const closed = Boolean(split.closedAt);
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.statement}</h2>
        <p>{ruleText(statement)}</p>
        {details.items.length > 0 && <ul>{details.items.map(row => <li key={row.itemId}>
            {format.fill(text.statementItem, { item: row.itemId, sold: row.sold, unsold: row.quantity - row.sold, vendored: row.vendorSold })}
        </li>)}</ul>}
        <dl className='split-totals'>{totals(statement).map(([label, value]) => <div key={label}><dt>{label}</dt><dd>{amount(value)}</dd></div>)}</dl>
        <p>{checksum(statement)}</p>
        <p><strong>{format.fill(text.owed, { amount: amount(statement.owedCopper) })}</strong> · {text.notWorth}</p>
        <Message severity='info' text={text.sentInfo} />
        <ul className='split-list'>{statement.seats.map(seat => <li key={seat.seat} className='split-payout'>
            <span>{format.fill(seat.seat === 1 ? text.bankerSeat : text.seat, { seat: seat.seat })}{seat.label ? ` · ${seat.label}` : ''} · {amount(seat.shareCopper)}
                {seat.seat === 1 ? ` ${format.fill(text.bankerKeeps, { amount: amount(statement.bankerCutCopper) })}` : ` · ${seat.sent ? text.markedSent : text.notSent}`}</span>
            {seat.seat !== 1 && !sample && <Button variant='outline' disabled={closed || seat.shareCopper <= 0}
                aria-label={format.fill(seat.sent ? text.unmarkSeat : text.markSentSeat, { seat: seat.seat })} onClick={() => run(() => {
                    if (seat.sent) { Object.assign(unmark, { ...ids, seat: seat.seat }); return unmark.execute(); }
                    Object.assign(mark, { ...ids, seat: seat.seat, expectedCopper: seat.shareCopper });
                    return mark.execute();
                })}>{seat.sent ? text.unmark : text.markSent}</Button>}
        </li>)}</ul>
        {!sample && <Button variant='outline' disabled={!closed && !statement.ready} onClick={() => run(() => {
            const command = closed ? reopen : close;
            Object.assign(command, ids);
            return command.execute();
        })}>{closed ? text.reopen : text.close}</Button>}
        <CopyStatement ids={ids} />
    </Surface>;
};
