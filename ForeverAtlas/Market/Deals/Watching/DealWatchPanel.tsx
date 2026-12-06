// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Checkbox, Chip, FormControlLabel, Link as MuiLink, Paper, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { formatCopper } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { BuyRulesEditor } from '../BuyRules/BuyRulesEditor';
import { BuyRulesForWorkspace } from '../BuyRules/BuyRuleSettings';
import { dealLabel } from '../dealText';
import { DealWatchInMarket, type DealWatchSignal } from './Watching';
import { dealWatchText } from './dealWatchText';

const purposeLinks: Record<string, string> = { goal: '/goals', restock: '/inventory?tab=restock', craft: '/workshop' };

const Signal = ({ signal, checked, onCheck }: { signal: DealWatchSignal; checked: boolean; onCheck: (checked: boolean) => void }) => {
    const text = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const item = signal.itemName ?? format.fill(text.itemName, { itemId: signal.itemId });
    const money = (amount: number) => `${amount < 0 ? '−' : ''}${formatCopper(Math.abs(amount), format.locale)}`;
    const scanDay = !signal.inferredTime && signal.source === 'auctionator-scan';
    const scanLabel = signal.inferredTime ? text.inferred : scanDay ? text.scanDay : text.scan;
    const resale = signal.resale;
    const purpose = signal.rule.purpose;
    const link = purpose == null ? undefined : purposeLinks[purpose];

    return <Paper component='li' variant='outlined' sx={{ px: 2, py: 1, listStyle: 'none' }}>
        <Stack spacing={0.5}>
            <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap' alignItems='center'>
                <FormControlLabel control={<Checkbox checked={checked} size='small' onChange={(_, value) => onCheck(value)}
                    slotProps={{ input: { 'aria-label': format.fill(text.checked, { item }) } }} />} label={item} />
                {signal.isStale && <Chip size='small' color='warning' label={text.stale} />}
                {signal.isFixture && <Chip size='small' variant='outlined' label={text.fixture} />}
            </Stack>
            <Typography variant='body2'>{format.fill(text.prices, {
                ask: money(signal.askCopper), ceiling: money(signal.ceilingCopper), gap: money(signal.ceilingCopper - signal.askCopper),
            })}</Typography>
            {signal.referenceCopper != null && <Typography variant='body2'>{format.fill(text.reference, {
                basis: dealLabel(text.bases, signal.rule.priceBasis), price: money(signal.referenceCopper),
            })}</Typography>}
            <Typography variant='body2'>{format.fill(signal.stackQuantity == null ? text.unknownQuantity : text.quantity, {
                quantity: format.number(signal.stackQuantity ?? 0), minimum: format.number(signal.rule.minimumQuantity),
            })} · {text.unknownAge}</Typography>
            <Typography variant='body2' color='text.secondary'>{format.fill(scanLabel, {
                source: dealLabel(text.sources, signal.source), time: format.instant(signal.scanTime),
                day: new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(signal.scanTime)),
            })}</Typography>
            {resale && <Typography variant='body2' color='text.secondary'>{format.fill(
                resale.depositCopper == null ? text.resaleWithoutDeposit : text.resale,
                { margin: money(resale.marginCopper), cut: format.number(resale.cutBasisPoints / 100, 2), deposit: money(resale.depositCopper ?? 0),
                    price: money(resale.referenceCopper), basis: dealLabel(text.bases, resale.referenceBasis) },
            )}</Typography>}
            {purpose && link && <MuiLink component={Link} to={link} variant='body2'>{dealLabel(text.purposes, purpose)}</MuiLink>}
        </Stack>
    </Paper>;
};

export const DealWatchPanel = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const text = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const [settings] = BuyRulesForWorkspace.use({ workspaceId });
    const [result] = DealWatchInMarket.use({ workspaceId, marketKey });
    const [checked, setChecked] = useState<string[]>([]);
    const rules = settings.data?.[0]?.rules ?? [];
    const view = result.data;
    const mark = (key: string, value: boolean) => setChecked(previous => value ? [...previous, key].slice(-100) : previous.filter(id => id !== key));

    return <Stack spacing={1.5}>
        <Typography variant='h2'>{text.title}</Typography>
        <Alert severity='info'>{text.help}</Alert>
        <QueryState {...result} isEmpty={result.hasData && !view?.signals.length}
            emptyMessage={rules.length === 0 ? text.noRules : text.noSignals}>
            {!!view?.signals.length && <>
                <Typography variant='body2' color='text.secondary'>{format.fill(text.expiry, { hours: view.maxScanAgeHours })}</Typography>
                <Stack component='ul' spacing={1} sx={{ p: 0, my: 0 }}>
                    {view.signals.map(signal => <Signal key={signal.key} signal={signal} checked={checked.includes(signal.key)}
                        onCheck={value => mark(signal.key, value)} />)}
                </Stack>
                {view.hiddenSignals > 0 && <Typography variant='body2'>{format.fill(text.more, { count: view.hiddenSignals })}</Typography>}
            </>}
        </QueryState>
        <QueryState {...settings}>
            {settings.isSuccess && <BuyRulesEditor workspaceId={workspaceId} rules={rules} />}
        </QueryState>
    </Stack>;
};
