import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { CloseGroupSplit, ReopenGroupSplit } from '../Closing/Closing';
import { MarkGroupSplitPayoutSent, UnmarkGroupSplitPayout } from '../Payouts/Payouts';
import { SplitWeighting } from '../Rules/SplitWeighting';
import { copper, type SplitIdentity, type SplitSectionProps } from '../splitScreenTypes';
import { type GroupSplitStatement, StatementForSplit } from './Statement';

const ruleText = (statement: GroupSplitStatement) => `${statement.rule.weighting === SplitWeighting.equal ? 'Equal shares' : 'Weighted by time present'} · ` +
    `${statement.rule.bankerCutPercent}% banker cut · ${statement.rule.deductAuctionCharges ? 'deduct' : 'do not deduct'} auction fees and lost deposits · ` +
    `${statement.rule.showUnsoldEstimate ? 'show estimates; pay realised gold only' : 'realised gold only'}`;

const totals = (statement: GroupSplitStatement): [string, number][] => [
    ['Gross proceeds', statement.grossCopper], ['Auction fees', statement.feesCopper], ['Deposits returned (not proceeds)', statement.returnedDepositsCopper],
    ['Deposits lost', statement.lostDepositsCopper], ['Other costs', statement.costsCopper], ['Net pot after deductions', statement.netCopper],
    ['Banker cut', statement.bankerCutCopper], ['Remainder (included in seat 1)', statement.remainderCopper],
    ...(statement.unsoldEstimateCopper == null ? [] : [['Unsold estimate (not paid)', statement.unsoldEstimateCopper] satisfies [string, number]])
];

const checksum = (statement: GroupSplitStatement) => {
    const shares = statement.seats.reduce((sum, seat) => sum + seat.shareCopper, 0);
    const total = shares + statement.bankerCutCopper + statement.deductionsCopper;
    const valid = statement.ready && statement.netCopper >= 0 && total === statement.grossCopper;
    return valid ? `Shares + cut + fees = pot: ${copper(shares)} + ${copper(statement.bankerCutCopper)} + ${copper(statement.deductionsCopper)} = ${copper(total)} (fees and agreed costs combined)` :
        'No payable split: costs exceed proceeds or no time present is recorded.';
};

const copyText = (statement: GroupSplitStatement) => [
    'Group split statement', ruleText(statement), ...totals(statement).map(([label, amount]) => `${label}: ${copper(amount)}`), checksum(statement),
    ...statement.seats.map(seat => `Seat ${seat.seat}${seat.label ? ` (${seat.label})` : ''}: ${copper(seat.shareCopper)}${seat.sent ? ' · marked sent' : ''}`)
].join('\n');

const CopyStatement = ({ ids }: { ids: SplitIdentity }) => {
    const [labels, setLabels] = useState(false);
    const [preview, setPreview] = useState<string>();
    const [status, setStatus] = useState('');
    const [loading, setLoading] = useState(false);
    const review = async () => {
        setLoading(true); setStatus(''); setPreview(undefined);
        try {
            const outcome = await new StatementForSplit().perform({ ...ids, includeLabels: labels });
            if (!outcome.isSuccess || !outcome.hasData || !outcome.data.seats) { setStatus('Could not prepare the statement.'); return; }
            setPreview(copyText(outcome.data));
        } catch { setStatus('Could not prepare the statement.'); }
        finally { setLoading(false); }
    };
    const copy = async () => {
        if (!preview) return;
        try { await navigator.clipboard.writeText(preview); setStatus('Statement copied.'); }
        catch { setStatus('Could not copy the statement.'); }
        finally { setPreview(undefined); setLabels(false); }
    };
    return <div className='split-copy'>
        <h3>Copy statement</h3>
        <label><input type='checkbox' checked={labels} disabled={loading} onChange={event => { setLabels(event.currentTarget.checked); setPreview(undefined); }} /> Include member labels in this copy only</label>
        <Button variant='outline' disabled={loading} onClick={review}>Preview statement</Button>
        {preview && <><pre>{preview}</pre><Button onClick={copy}>Copy preview</Button></>}
        <p role='status'>{status}</p>
    </div>;
};

export const SplitStatement = ({ details, ids, run, sample }: SplitSectionProps & { sample: boolean }) => {
    const [mark] = MarkGroupSplitPayoutSent.use();
    const [unmark] = UnmarkGroupSplitPayout.use();
    const [close] = CloseGroupSplit.use();
    const [reopen] = ReopenGroupSplit.use();
    const { split, statement } = details;
    const closed = Boolean(split.closedAt);
    return <Surface className='split-card'>
        <h2>Statement and payout checklist</h2>
        <p>{ruleText(statement)}</p>
        {details.items.length > 0 && <ul>{details.items.map(row => <li key={row.itemId}>
            Item #{row.itemId}: {row.sold} sold, {row.quantity - row.sold} unsold, {row.vendorSold} vendored
        </li>)}</ul>}
        <dl className='split-totals'>{totals(statement).map(([label, amount]) => <div key={label}><dt>{label}</dt><dd>{copper(amount)}</dd></div>)}</dl>
        <p>{checksum(statement)}</p>
        <p><strong>Owed to group: {copper(statement.owedCopper)}</strong> · not part of ledger totals or worth</p>
        <Message severity='info' text='Mark sent only records your own statement. It does not send mail or trade.' />
        <ul className='split-list'>{statement.seats.map(seat => <li key={seat.seat} className='split-row'>
            <span>Seat {seat.seat}{seat.seat === 1 ? ' (banker)' : ''}{seat.label ? ` · ${seat.label}` : ''} · {copper(seat.shareCopper)}
                {seat.seat === 1 ? ` + ${copper(statement.bankerCutCopper)} cut` : seat.sent ? ' · marked sent' : ' · not sent'}</span>
            {seat.seat !== 1 && !sample && <Button variant='outline' disabled={closed || seat.shareCopper <= 0}
                aria-label={`${seat.sent ? 'Unmark' : 'Mark sent'} seat ${seat.seat}`} onClick={() => run(() => {
                    if (seat.sent) { Object.assign(unmark, { ...ids, seat: seat.seat }); return unmark.execute(); }
                    Object.assign(mark, { ...ids, seat: seat.seat, expectedCopper: seat.shareCopper });
                    return mark.execute();
                })}>{seat.sent ? 'Unmark' : 'Mark sent'}</Button>}
        </li>)}</ul>
        {!sample && <Button variant='outline' disabled={!closed && !statement.ready} onClick={() => run(() => {
            const command = closed ? reopen : close;
            Object.assign(command, ids);
            return command.execute();
        })}>{closed ? 'Reopen split' : 'Close split'}</Button>}
        <CopyStatement ids={ids} />
    </Surface>;
};
