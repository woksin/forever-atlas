// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useSellLabels } from '../useSellLabels';
import type { SellPreferences } from '../Preferences/Preferences';
import { RemovePostingRule } from './Removing/Removing';
import { SetPostingRule } from './Setting/Setting';
import { postingRuleText, scopeName, type RuleScope } from './postingRuleText';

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

export const PostingRulesEditor = ({ workspaceId, rules }: { workspaceId: Guid; rules: Rule[] }) => {
    const text = useTranslation(postingRuleText);
    const { format } = useSellLabels();
    const [draft, setDraft] = useState(empty);
    const [set] = SetPostingRule.use();
    const [remove] = RemovePostingRule.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.failure);
    const field = (key: keyof typeof empty, label: string) => <TextField key={key} size='small' label={label} value={draft[key]}
        onChange={event => setDraft(previous => ({ ...previous, [key]: event.target.value }))} />;
    const select = (key: keyof typeof empty, label: string, labels: Record<string, string>) => <TextField select size='small' label={label}
        value={draft[key]} onChange={event => setDraft(previous => ({ ...previous, [key]: event.target.value }))}>
        {Object.entries(labels).map(([value, name]) => <MenuItem key={value} value={value}>{name}</MenuItem>)}
    </TextField>;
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
    const save = () => run(() => { set.workspaceId = workspaceId; set.rule = rule; return set.execute(); });
    const deleteRule = (target: RuleScope) => run(() => { remove.workspaceId = workspaceId; remove.scope = target; return remove.execute(); });
    return <Stack spacing={1}>
        <Typography variant='h3'>{text.title}</Typography>
        <Typography variant='body2'>{text.help}</Typography>
        {rules.map(row => <Stack key={JSON.stringify(row.scope)} direction='row' spacing={1} alignItems='center'>
            <Typography variant='body2'>{scopeName(row.scope, text, format.fill)}</Typography>
            <Button disabled={busy} onClick={() => setDraft(fromRule(row))}>{text.edit}</Button>
            <Button disabled={busy} onClick={() => deleteRule(row.scope)}>{text.remove}</Button>
        </Stack>)}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap flexWrap='wrap'>
            {select('scope', text.scope, text.scopes)}
            {draft.scope === 'item' && field('item', text.item)}
            {draft.scope === 'category' && <>{field('category', text.category)}{field('subclass', text.subclass)}</>}
            {select('undercutKind', text.undercutKind, text.undercuts)}{field('undercut', text.undercut)}
            {select('floor', text.floor, text.floors)}{draft.floor === 'fixed' && field('fixed', text.fixed)}{field('multiplier', text.multiplier)}
            {field('normal', text.normal)}{field('maximum', text.maximum)}{field('duration', text.duration)}
            {field('stack', text.stack)}{field('cap', text.cap)}{field('keep', text.keep)}
        </Stack>
        <Stack direction='row' spacing={1}>
            <Button disabled={busy || !valid} onClick={save}>{text.save}</Button>
            <Button disabled={busy} onClick={() => setDraft(empty)}>{text.add}</Button>
        </Stack>
        {succeeded && <Typography role='status' variant='body2'>{text.saved}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Stack>;
};
