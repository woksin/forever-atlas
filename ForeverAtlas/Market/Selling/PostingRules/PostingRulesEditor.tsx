// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useState } from 'react';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useSellLabels } from '../useSellLabels';
import type { SellPreferences } from '../Preferences/Preferences';
import { PostingRulesEditorViewModel } from './PostingRulesEditorViewModel';
import { RemovePostingRule } from './Removing/Removing';
import { SetPostingRule } from './Setting/Setting';
import { postingRuleText, scopeName, type RuleScope } from './postingRuleText';
import '../Selling.css';

type Rule = NonNullable<SellPreferences['postingRules']>[number];
const empty = { scope: 'default', item: '', category: '', subclass: '', undercutKind: 'copper', undercut: '1', floor: 'vendor',
    fixed: '', multiplier: '100', normal: '', maximum: '', duration: '24', stack: '1', cap: '1', keep: '0' };
const fromRule = (rule: Rule): typeof empty => ({
    scope: rule.scope.itemId != null ? 'item' : rule.scope.classId != null ? 'category' : 'default',
    item: String(rule.scope.itemId ?? ''), category: String(rule.scope.classId ?? ''), subclass: String(rule.scope.subclassId ?? ''),
    undercutKind: rule.undercutKind, undercut: String(rule.undercut / (rule.undercutKind === 'percent' ? 100 : 1)),
    floor: rule.floorSource, fixed: String(rule.fixedFloorCopper ?? ''), multiplier: String(rule.floorBasisPoints / 100),
    normal: String(rule.normalUnitCopper), maximum: String(rule.maximumUnitCopper), duration: String(rule.durationHours),
    stack: String(rule.stackSize), cap: String(rule.postCap), keep: String(rule.keepQuantity),
});
const integer = (value: string) => /^\d+$/.test(value) && Number.isSafeInteger(Number(value)) ? Number(value) : NaN;
const percent = (value: string) => /^\d+(?:[.,]\d{1,2})?$/.test(value) ? Math.round(Number(value.replace(',', '.')) * 100) : NaN;
const inRange = (value: number, min: number, max: number) => value >= min && value <= max;

export const PostingRulesEditor = withViewModel<PostingRulesEditorViewModel, { workspaceId: Guid; rules: Rule[] }>(PostingRulesEditorViewModel, ({ viewModel, props: { workspaceId, rules } }) => {
    const text = useTranslation(postingRuleText);
    const { format } = useSellLabels();
    const [draft, setDraft] = useState(empty);
    const [set] = SetPostingRule.use();
    const [remove] = RemovePostingRule.use();
    const { errors, succeeded } = viewModel.command;
    const busy = viewModel.busy;
    const field = (key: keyof typeof empty, label: string) => <LabeledTextInput key={key} label={label} value={draft[key]}
        onChange={value => setDraft(previous => ({ ...previous, [key]: value }))} />;
    const select = (key: keyof typeof empty, label: string, labels: Record<string, string>) => <LabeledDropdown label={label}
        value={draft[key]} onChange={value => setDraft(previous => ({ ...previous, [key]: value }))}
        options={Object.entries(labels).map(([value, name]) => ({ value, label: name }))} />;
    const scope: RuleScope = draft.scope === 'item' ? { itemId: integer(draft.item) } : draft.scope === 'category'
        ? { classId: integer(draft.category), subclassId: draft.subclass ? integer(draft.subclass) : undefined } : {};
    const rule: Rule = { scope, undercutKind: draft.undercutKind, undercut: draft.undercutKind === 'percent' ? percent(draft.undercut) : integer(draft.undercut),
        floorSource: draft.floor, fixedFloorCopper: draft.floor === 'fixed' ? integer(draft.fixed) : undefined, floorBasisPoints: percent(draft.multiplier),
        normalUnitCopper: integer(draft.normal), maximumUnitCopper: integer(draft.maximum), durationHours: integer(draft.duration),
        stackSize: integer(draft.stack), postCap: integer(draft.cap), keepQuantity: integer(draft.keep) };
    const maxId = 2_147_483_647;
    const valid = (scope.itemId == null || inRange(scope.itemId, 1, maxId)) && (scope.classId == null || inRange(scope.classId, 0, maxId)) &&
        (scope.subclassId == null || inRange(scope.subclassId, 0, maxId)) && inRange(rule.undercut, 0, draft.undercutKind === 'percent' ? 10_000 : Number.MAX_SAFE_INTEGER) &&
        (rule.fixedFloorCopper == null || rule.fixedFloorCopper >= 0) && inRange(rule.floorBasisPoints, 1, 1_000_000) &&
        inRange(rule.normalUnitCopper, 1, rule.maximumUnitCopper) && inRange(rule.durationHours, 1, 168) &&
        inRange(rule.stackSize, 1, 10_000) && inRange(rule.postCap, 1, 1_000) && inRange(rule.keepQuantity, 0, maxId);
    const save = () => viewModel.save(set, workspaceId, rule, text.failure);
    const deleteRule = (target: RuleScope) => viewModel.remove(remove, workspaceId, target, text.failure);
    return <details className='sell-details'>
        <summary>{text.title}</summary>
        <div className='sell-details__body'>
            <p className='sell-text'>{text.help}</p>
            {rules.map(row => <div key={JSON.stringify(row.scope)} className='sell-row'>
                <p className='sell-text'>{scopeName(row.scope, text, format.fill)}</p>
                <Button variant='outline' disabled={busy} onClick={() => setDraft(fromRule(row))}>{text.edit}</Button>
                <Button variant='outline' disabled={busy} onClick={() => deleteRule(row.scope)}>{text.remove}</Button>
            </div>)}
            <div className='sell-form sell-form--row'>
                {select('scope', text.scope, text.scopes)}
                {draft.scope === 'item' && field('item', text.item)}
                {draft.scope === 'category' && <>{field('category', text.category)}{field('subclass', text.subclass)}</>}
                {select('undercutKind', text.undercutKind, text.undercuts)}{field('undercut', text.undercut)}
                {select('floor', text.floor, text.floors)}{draft.floor === 'fixed' && field('fixed', text.fixed)}{field('multiplier', text.multiplier)}
                {field('normal', text.normal)}{field('maximum', text.maximum)}{field('duration', text.duration)}
                {field('stack', text.stack)}{field('cap', text.cap)}{field('keep', text.keep)}
            </div>
            <div className='sell-actions'>
                <Button variant='outline' disabled={busy || !valid} onClick={save}>{text.save}</Button>
                <Button variant='outline' disabled={busy} onClick={() => setDraft(empty)}>{text.add}</Button>
            </div>
            {succeeded && <p role='status' className='sell-text'>{text.saved}</p>}
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </div>
    </details>;
});
