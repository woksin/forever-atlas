// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { formatCopper } from '../../../Design/format';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { dealLabel } from '../dealText';
import { buyScopeLabel, dealWatchText, type Scope } from '../Watching/dealWatchText';
import type { BuyRuleSettings } from './BuyRuleSettings';
import { RemoveBuyRule } from './Removing/Removing';
import { SetBuyRule } from './Setting/Setting';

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

export const BuyRulesEditor = ({ workspaceId, rules }: { workspaceId: Guid; rules: Rule[] }) => {
    const text = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const [draft, setDraft] = useState(empty);
    const [set] = SetBuyRule.use();
    const [remove] = RemoveBuyRule.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.failure);
    const update = (key: keyof typeof empty, value: string) => setDraft(previous => ({ ...previous, [key]: value }));
    const field = (key: keyof typeof empty, label: string) => <TextField size='small' label={label} value={draft[key]}
        onChange={event => update(key, event.target.value)} />;
    const select = (key: keyof typeof empty, label: string, values: Record<string, string>) => <TextField select size='small' label={label}
        value={draft[key]} onChange={event => update(key, event.target.value)}>
        {Object.entries(values).map(([value, name]) => <MenuItem key={value} value={value}>{name}</MenuItem>)}
    </TextField>;
    const scope: Scope = draft.scope === 'item' ? { itemId: integer(draft.item) } : draft.scope === 'category'
        ? { classId: integer(draft.category), subclassId: draft.subclass ? integer(draft.subclass) : undefined } : {};
    const fixed = draft.basis === 'fixed';
    const rule: Rule = { scope, priceBasis: draft.basis, maxUnitCopper: fixed ? integer(draft.ceiling) : undefined,
        maxBasisPoints: fixed ? undefined : percent(draft.ceiling), minimumQuantity: integer(draft.minimum),
        purpose: draft.purpose === 'none' ? undefined : draft.purpose };
    const maxId = 2_147_483_647;
    const valid = inRange(scope.itemId, 1, maxId) && inRange(scope.classId, 0, maxId) && inRange(scope.subclassId, 0, maxId) &&
        inRange(rule.maxUnitCopper, 1, 100_000_000_000) && inRange(rule.maxBasisPoints, 1, 100_000) && inRange(rule.minimumQuantity, 1, 10_000);
    const save = () => run(() => { set.workspaceId = workspaceId; set.rule = rule; return set.execute(); });
    const deleteRule = (target: Scope) => run(() => { remove.workspaceId = workspaceId; remove.scope = target; return remove.execute(); });
    const summary = (row: Rule) => format.fill(text.ruleSummary, {
        scope: buyScopeLabel(row.scope, text, format.fill), minimum: format.number(row.minimumQuantity),
        ceiling: row.maxUnitCopper != null ? formatCopper(row.maxUnitCopper, format.locale) : format.fill(text.referenceCeiling, {
            percent: format.number((row.maxBasisPoints ?? 0) / 100, 2), basis: dealLabel(text.bases, row.priceBasis),
        }),
    });

    return <Stack spacing={1}>
        <Typography variant='h3'>{text.rules}</Typography>
        <Typography variant='body2'>{text.precedence}</Typography>
        {rules.map(row => <Stack key={JSON.stringify(row.scope)} direction='row' spacing={1} alignItems='center'>
            <Typography variant='body2'>{summary(row)}{row.purpose && <> · {dealLabel(text.purposes, row.purpose)}</>}</Typography>
            <Button disabled={busy} onClick={() => setDraft(fromRule(row))}>{text.edit}</Button>
            <Button disabled={busy} onClick={() => deleteRule(row.scope)}>{text.remove}</Button>
        </Stack>)}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap flexWrap='wrap'>
            {select('scope', text.scope, text.scopes)}
            {draft.scope === 'item' && field('item', text.item)}
            {draft.scope === 'category' && <>{field('category', text.category)}{field('subclass', text.subclass)}</>}
            {select('basis', text.priceBasis, text.bases)}{field('ceiling', fixed ? text.fixedCopper : text.percent)}
            {field('minimum', text.minimum)}{select('purpose', text.purpose, text.purposes)}
        </Stack>
        <Stack direction='row' spacing={1}>
            <Button disabled={busy || !valid} onClick={save}>{text.save}</Button>
            <Button disabled={busy} onClick={() => setDraft(empty)}>{text.add}</Button>
        </Stack>
        {succeeded && <Typography role='status' variant='body2'>{text.saved}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Stack>;
};
