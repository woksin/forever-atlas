import { useRef, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { refusalMessages, type CommandOutcome } from '../../Design/Commands/commandFeedback';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { WithdrawLootClaimYield } from './Decisions/WithdrawingYield/WithdrawingYield';
import { YieldLootClaim } from './Decisions/Yielding/Yielding';
import type { LootDecisionRow, LootRulesPage } from './Listing/Listing';
import { lootRulesText } from './lootRulesText';

/** Who wanted the item but let the winner have it. The note is shown elsewhere and never changes an order. */
export const SteppedAside = ({ workspaceId, row, members, member, award, disabled, onChanged }: {
    workspaceId: Guid; row: LootDecisionRow; members: LootRulesPage['members']; member: (id: Guid) => string; award: string; disabled: boolean;
    onChanged: () => Promise<unknown>;
}) => {
    const text = useTranslation(lootRulesText);
    const format = useMessageFormat();
    const [note, setNote] = YieldLootClaim.use();
    const [withdraw, setWithdraw] = WithdrawLootClaimYield.use();
    const [chosen, setChosen] = useState('');
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const summary = useRef<HTMLElement>(null);
    const { decision } = row;
    const unavailable = new Set([decision.award.winner, ...row.steppedAside].map(String));
    const candidates = new Set(decision.award.candidates.map(String));
    const choices = members.filter(option => !unavailable.has(option.id.toString()))
        .sort((left, right) => Number(candidates.has(right.id.toString())) - Number(candidates.has(left.id.toString())));
    const run = async (action: () => Promise<CommandOutcome>) => {
        setBusy(true);
        setError('');
        try {
            const outcome = await action();
            if (!outcome.isSuccess) { setError(refusalMessages(outcome, text.failed).join(' ')); return; }
            setChosen('');
            await onChanged();
            // The button that was pressed is gone or disabled now.
            summary.current?.focus();
        } catch { setError(text.failed); }
        finally { setBusy(false); }
    };
    return <>
        {row.steppedAside.length > 0 && <div className='agenda-inline'><span>{text.steppedAside}:</span>{row.steppedAside.map(id => <span key={id.toString()} className='agenda-inline'>
            {member(id)} <Button variant='ghost' disabled={disabled || busy} aria-label={format.fill(text.steppedAsideRemoveFor, { name: member(id), award })}
                onClick={() => { setWithdraw({ workspaceId, decisionId: decision.id, memberId: id }); void run(() => withdraw.execute()); }}>{text.remove}</Button>
        </span>)}</div>}
        {error && <p role='alert'>{error}</p>}
        {choices.length > 0 && <details className='agenda-details'>
            <summary ref={summary}>{text.steppedAsideNote}</summary>
            <p>{text.steppedAsideHelp}</p>
            <div className='agenda-inline'>
                <LabeledDropdown label={text.member} value={chosen} onChange={setChosen}
                    options={[{ value: '', label: text.choose }, ...choices.map(option => ({ value: option.id.toString(), label: option.label }))]} />
                <Button variant='outline' disabled={disabled || busy || !chosen} aria-label={format.fill(text.steppedAsideAddFor, { award })}
                    onClick={() => { setNote({ workspaceId, decisionId: decision.id, memberId: Guid.parse(chosen) }); void run(() => note.execute()); }}>{text.steppedAsideAdd}</Button>
            </div>
        </details>}
    </>;
};
