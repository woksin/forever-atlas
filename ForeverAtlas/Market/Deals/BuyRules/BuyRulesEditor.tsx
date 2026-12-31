// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useState } from 'react';
import { formatCopper } from '../../../Design/format';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { isUnsavedDraft } from '../../../Design/fold';
import { FoldedSection } from '../../../Design/FoldedSection';
import { dealLabel } from '../dealText';
import { buyScopeLabel, dealWatchText, type Scope } from '../Watching/dealWatchText';
import type { BuyRuleSettings } from './BuyRuleSettings';
import { BuyRulesEditorViewModel } from './BuyRulesEditorViewModel';
import { RemoveBuyRule } from './Removing/Removing';
import { SetBuyRule } from './Setting/Setting';
import '../deals.css';

type Rule = BuyRuleSettings['rules'][number];
const empty = { scope: 'default', item: '', category: '', subclass: '', basis: 'fixed', ceiling: '', minimum: '1', purpose: 'none' };
const fromRule = (rule: Rule): typeof empty => ({
    scope: rule.scope.itemId != null ? 'item' : rule.scope.classId != null ? 'category' : 'default',
    item: String(rule.scope.itemId ?? ''), category: String(rule.scope.classId ?? ''), subclass: String(rule.scope.subclassId ?? ''),
    basis: rule.priceBasis, ceiling: rule.maxBasisPoints == null ? String(rule.maxUnitCopper ?? '') : String(rule.maxBasisPoints / 100),
    minimum: String(rule.minimumQuantity), purpose: rule.purpose ?? 'none',
});
const integer = (value: string) => /^\d+$/.test(value) ? Number(value) : NaN;
const percent = (value: string) => /^\d+(?:[.,]\d{1,2})?$/.test(value) ? Math.round(Number(value.replace(',', '.')) * 100) : NaN;
const inRange = (value: number | undefined, minimum: number, maximum: number) => value == null || value >= minimum && value <= maximum;

export const BuyRulesEditor = withViewModel<BuyRulesEditorViewModel, { workspaceId: Guid; rules: Rule[] }>(BuyRulesEditorViewModel, ({ viewModel, props: { workspaceId, rules } }) => {
    const text = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const [draft, setDraft] = useState(empty);
    const [choice, onChoose] = useState<boolean>();
    const [set] = SetBuyRule.use();
    const [remove] = RemoveBuyRule.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;
    const update = (key: keyof typeof empty, value: string) => setDraft(previous => ({ ...previous, [key]: value }));
    const field = (key: keyof typeof empty, label: string) => <LabeledTextInput label={label} value={draft[key]}
        onChange={value => update(key, value)} />;
    const select = (key: keyof typeof empty, label: string, values: Record<string, string>) => <LabeledDropdown label={label}
        value={draft[key]} onChange={value => update(key, value)}
        options={Object.entries(values).map(([value, name]) => ({ value, label: name }))} />;
    const scope: Scope = draft.scope === 'item' ? { itemId: integer(draft.item) } : draft.scope === 'category'
        ? { classId: integer(draft.category), subclassId: draft.subclass ? integer(draft.subclass) : undefined } : {};
    const fixed = draft.basis === 'fixed';
    const rule: Rule = { scope, priceBasis: draft.basis, maxUnitCopper: fixed ? integer(draft.ceiling) : undefined,
        maxBasisPoints: fixed ? undefined : percent(draft.ceiling), minimumQuantity: integer(draft.minimum),
        purpose: draft.purpose === 'none' ? undefined : draft.purpose };
    const maxId = 2_147_483_647;
    const valid = inRange(scope.itemId, 1, maxId) && inRange(scope.classId, 0, maxId) && inRange(scope.subclassId, 0, maxId) &&
        inRange(rule.maxUnitCopper, 1, 100_000_000_000) && inRange(rule.maxBasisPoints, 1, 100_000) && inRange(rule.minimumQuantity, 1, 10_000);
    const save = () => viewModel.save(set, workspaceId, rule, text.failure);
    const deleteRule = (target: Scope) => viewModel.remove(remove, workspaceId, target, text.failure);
    const summary = (row: Rule) => format.fill(text.ruleSummary, {
        scope: buyScopeLabel(row.scope, text, format.fill), minimum: format.number(row.minimumQuantity),
        ceiling: row.maxUnitCopper != null ? formatCopper(row.maxUnitCopper, format.locale) : format.fill(text.referenceCeiling, {
            percent: format.number((row.maxBasisPoints ?? 0) / 100, 2), basis: dealLabel(text.bases, row.priceBasis),
        }),
    });

    // A draft that is neither blank nor a saved rule would be lost on leaving.
    // A percentage typed with a decimal comma is stored, and read back, with a point.
    const unsaved = isUnsavedDraft({ ...draft, ceiling: draft.ceiling.replace(',', '.') }, [empty, ...rules.map(fromRule)]);

    return <FoldedSection level='h3' choice={choice} onChoose={onChoose} title={`${text.rules} (${format.number(rules.length)})`}
        sign={errors.length > 0 ? 'problem' : unsaved ? 'unsaved' : undefined}>
        <p className='deals-text'>{text.precedence}</p>
        {rules.map(row => <div key={JSON.stringify(row.scope)} className='deals-row'>
            <p className='deals-text'>{summary(row)}{row.purpose && <> · {dealLabel(text.purposes, row.purpose)}</>}</p>
            <Button disabled={busy} onClick={() => setDraft(fromRule(row))}>{text.edit}</Button>
            <Button disabled={busy} onClick={() => deleteRule(row.scope)}>{text.remove}</Button>
        </div>)}
        <div className='deals-row deals-row--form'>
            {select('scope', text.scope, text.scopes)}
            {draft.scope === 'item' && field('item', text.item)}
            {draft.scope === 'category' && <>{field('category', text.category)}{field('subclass', text.subclass)}</>}
            {select('basis', text.priceBasis, text.bases)}{field('ceiling', fixed ? text.fixedCopper : text.percent)}
            {field('minimum', text.minimum)}{select('purpose', text.purpose, text.purposes)}
        </div>
        <div className='deals-row'>
            <Button disabled={busy || !valid} onClick={save}>{text.save}</Button>
            <Button disabled={busy} onClick={() => setDraft(empty)}>{text.add}</Button>
        </div>
        {succeeded && <p className='deals-text' role='status'>{text.saved}</p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </FoldedSection>;
});
