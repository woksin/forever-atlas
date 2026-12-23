import { useId, useRef, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { refusalMessages } from '../../../../Design/Commands/commandFeedback';
import { LabeledDropdown } from '../../../../Design/LabeledDropdown';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import type { LootDecisionRow } from '../../Listing/Listing';
import { LootClause } from '../../LootClause';
import { classifyAwardsText, lootRulesText } from '../../lootRulesText';
import { PreviewLootAwardClassification } from '../PreviewingClassification/PreviewingClassification';
import type { AwardClassification } from './AwardClassification';
import { AwardMismatch } from './AwardMismatch';
import { ClassifyLootAwards } from './Classifying';

export type AwardSelection = { checked: boolean; toggle: () => void };
type ClassifyImportedAwardsProps = {
    workspaceId: Guid;
    rows: LootDecisionRow[];
    clauseOptions: { value: LootClause; label: string }[];
    describe: (row: LootDecisionRow) => string;
    card: (row: LootDecisionRow, selection: AwardSelection) => ReactNode;
    onClassified: () => void;
};

const keyOf = (row: LootDecisionRow) => row.decision.id.toString();
const checkKey = (ids: string[], clause: LootClause) => [clause, ...[...ids].sort()].join(' ');

/** Sets one loot rule on several imported awards. The server decides which awards the rule fits. */
export const ClassifyImportedAwards = ({ workspaceId, rows, clauseOptions, describe, card, onClassified }: ClassifyImportedAwardsProps) => {
    const text = useTranslation(classifyAwardsText);
    const shared = useTranslation(lootRulesText);
    const format = useMessageFormat();
    const headingId = useId();
    const feedback = useRef<HTMLDivElement>(null);
    const [preview] = PreviewLootAwardClassification.use();
    const [classify] = ClassifyLootAwards.use();
    const [selected, setSelected] = useState<string[]>([]);
    const [clause, setClause] = useState<LootClause>(LootClause.unspecified);
    const [checked, setChecked] = useState<{ key: string; result: AwardClassification }>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const [done, setDone] = useState('');

    const chosen = rows.filter(row => selected.includes(keyOf(row)));
    const key = checkKey(chosen.map(keyOf), clause);
    // A check only holds for the exact awards and rule it was made for.
    const result = checked?.key === key ? checked.result : undefined;
    const ready = !busy && chosen.length > 0 && clause !== LootClause.unspecified;
    const reasons: Record<AwardMismatch, string> = {
        [AwardMismatch.notEligible]: text.notEligible,
        [AwardMismatch.noRulesInForce]: text.noRulesInForce,
        [AwardMismatch.ruleNotInVersion]: text.ruleNotInVersion,
        [AwardMismatch.itemNotOnPriorityList]: text.itemNotOnPriorityList,
    };
    const clearFeedback = () => { setError(''); setDone(''); };
    const select = (ids: string[]) => { setSelected(ids); clearFeedback(); };
    const attempt = async (action: () => Promise<void>) => {
        setBusy(true);
        clearFeedback();
        try { await action(); }
        catch { setError(text.failed); }
        finally { setBusy(false); }
    };
    const check = () => attempt(async () => {
        preview.workspaceId = workspaceId;
        preview.decisionIds = chosen.map(row => row.decision.id);
        preview.clause = clause;
        const outcome = await preview.execute();
        if (outcome.isSuccess && outcome.response) setChecked({ key, result: outcome.response });
        else setError(refusalMessages(outcome, text.failed).join(' '));
    });
    const confirm = ({ fitting, mismatched }: AwardClassification) => attempt(async () => {
        classify.workspaceId = workspaceId;
        classify.decisionIds = fitting;
        classify.clause = clause;
        const outcome = await classify.execute();
        // The confirm button goes away either way, so keep keyboard focus next to the outcome.
        feedback.current?.focus();
        if (!outcome.isSuccess) {
            setChecked(undefined);
            setError(refusalMessages(outcome, text.failed).join(' '));
            return;
        }
        const left = mismatched.map(award => award.id.toString());
        setSelected(left);
        setChecked({ key: checkKey(left, clause), result: { fitting: [], mismatched } });
        setDone(format.fill(text.done, { count: fitting.length }));
        onClassified();
    });
    const allChosen = rows.length > 0 && chosen.length === rows.length;
    return <section className='agenda-stack' aria-labelledby={headingId}>
        <Surface className='agenda-panel'>
            <h3 id={headingId} className='agenda-heading agenda-heading--sub'>{text.title}</h3>
            <p>{text.help}</p>
            {rows.length > 0 && <>
                <label><input type='checkbox' checked={allChosen} onChange={() => select(allChosen ? [] : rows.map(keyOf))} /> {format.fill(text.selectAll, { count: rows.length })}</label>
                <LabeledDropdown label={shared.clause} value={clause} onChange={value => { setClause(value); clearFeedback(); }}
                    options={[{ value: LootClause.unspecified, label: shared.choose, disabled: true }, ...clauseOptions]} />
                <div className='groups-actions'>
                    <Button variant='outline' aria-disabled={!ready} onClick={() => { if (ready) void check(); }}>{format.fill(text.check, { count: chosen.length })}</Button>
                </div>
            </>}
            <div ref={feedback} tabIndex={-1}>
                {error && <p role='alert'>{error}</p>}
                <div role='status'>
                    {done && <p>{done}</p>}
                    {result && !done && <p>{format.fill(text.fits, { count: result.fitting.length })}</p>}
                    {result && result.mismatched.length > 0 && <p>{format.fill(text.doesNotFit, { count: result.mismatched.length })}</p>}
                </div>
            </div>
            {result && result.mismatched.length > 0 && <ul className='agenda-list--flush agenda-wrap'>{result.mismatched.map(({ id, reason }) => {
                const row = chosen.find(award => keyOf(award) === id.toString());
                return row && <li key={id.toString()}>{describe(row)}: {reasons[reason]}</li>;
            })}</ul>}
            {result && result.fitting.length > 0 && <div className='groups-actions'>
                <Button variant='solid' aria-disabled={busy} onClick={() => { if (!busy) void confirm(result); }}>{format.fill(text.confirm, { count: result.fitting.length })}</Button>
            </div>}
        </Surface>
        {rows.map(row => {
            const id = keyOf(row);
            const isChosen = selected.includes(id);
            return card(row, { checked: isChosen, toggle: () => select(isChosen ? selected.filter(other => other !== id) : [...selected, id]) });
        })}
    </section>;
};
