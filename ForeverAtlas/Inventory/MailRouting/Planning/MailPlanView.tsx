// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { MailPlan } from './Planning';
import { mailRoutingText } from '../mailRoutingText';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { ItemLabel, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { DemoChip } from '../../../Design/Planning';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';

type Source = MailPlan['sources'][number];
type Line = Source['lines'][number];
type Age = Source['bags'];

/** Indexed by the MailLineStatus enum. Only 0 (ready) is a routing. */
const statusLabels = ['Ready to mail', 'Binding unknown – check in game', 'Bound – cannot mail', 'Kept for a gear set', 'Check that mail can reach this character'];
const ready = 0;
const bindingUnknown = 1;
const bound = 2;
const keptForReserve = 5;

/** Indexed by the MailKeepReason enum: which keep amount was the largest. */
const keepReasons = ['', 'rule keep amount', 'workspace reserve', 'restock target of this character'];

const quantity = (value: number) => value.toLocaleString('en-US');

const keepLabel = (line: Line) => {
    const reason = keepReasons[Number(line.keepReason)] ?? '';
    const note = line.keepNote ? ` (${line.keepNote})` : '';
    return `after keeping ${quantity(line.keptOnSource)}${reason ? `: ${reason}${note}` : ''}`;
};

/** The age of one observation. A container that was never observed, or has no date, stays unknown. */
const ageLabel = (age: Age): string => {
    if (!age.isObserved) return 'unknown – never observed';
    const when = age.observedAt ? `observed ${formatRelative(age.observedAt)}` : 'observed, age unknown';
    const stale = age.knowledge === 'stale' ? ', stale' : '';
    return `${when}${stale}${age.completeness === SectionCompleteness.partial ? ', partial (quantities are a lower bound)' : ''}`;
};

const where = (line: Line) => {
    const inBank = line.quantity - line.inBags;
    if (inBank <= 0) return 'Bags';
    return line.inBags <= 0 ? 'Bank (withdraw first)' : `${quantity(line.inBags)} bags, ${quantity(inBank)} bank (withdraw first)`;
};

const ReserveLocation = ({ line }: { line: Line }) => {
    const { reserve } = useTranslation(mailRoutingText);
    const { fill } = useMessageFormat();
    const bank = line.quantity - line.inBags;
    if (bank === 0) return reserve.bags;
    if (line.inBags === 0) return reserve.bank;
    return fill(reserve.split, { bags: line.inBags, bank });
};

const Lines = ({ lines, names, label }: { lines: Line[]; names: ItemNames; label: string }) => {
    const { reserve } = useTranslation(mailRoutingText);
    return <TableContainer>
        <Table size='small' aria-label={label}>
            <TableHead>
                <TableRow>
                    <TableCell>Item</TableCell>
                    <TableCell align='right'>Quantity</TableCell>
                    <TableCell>Observed in</TableCell>
                    <TableCell>Destination</TableCell>
                    <TableCell>State</TableCell>
                </TableRow>
            </TableHead>
            <TableBody>
                {lines.map(line => {
                    const status = Number(line.status);
                    const reserveLine = status === keptForReserve;
                    return <TableRow key={`${line.itemId}:${status}`}>
                        <TableCell><ItemLabel itemId={line.itemId} names={names} /></TableCell>
                        <TableCell align='right'>
                            {quantity(line.quantity)}
                            {!reserveLine && line.keptOnSource > 0 && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{keepLabel(line)}</Typography>}
                            {line.neededByPlan != null && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>needed by plan {line.planName}: {quantity(line.neededByPlan)}</Typography>}
                        </TableCell>
                        <TableCell>{reserveLine ? <ReserveLocation line={line} /> : where(line)}</TableCell>
                        <TableCell>
                            {line.destinationName}
                            {line.ruleName && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>Rule: {line.ruleName}</Typography>}
                        </TableCell>
                        <TableCell>
                            <Chip size='small' variant={status === ready ? 'filled' : 'outlined'} color={status === ready ? 'success' : 'warning'}
                                label={reserveLine ? reserve.held : statusLabels[status] ?? 'Unknown'} />
                            {reserveLine && line.keepNote && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{line.keepNote}</Typography>}
                            {line.reason && status !== bindingUnknown && status !== bound && <Typography variant='caption' sx={{ display: 'block' }}>{line.reason}</Typography>}
                            {!reserveLine && line.scopeBlockers && line.scopeBlockers !== line.reason && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{line.scopeBlockers}</Typography>}
                        </TableCell>
                    </TableRow>;
                })}
            </TableBody>
        </Table>
    </TableContainer>;
};

const SourceCard = ({ source, names }: { source: Source; names: ItemNames }) => {
    const toMail = source.lines.filter(line => Number(line.status) === ready);
    const notRouted = source.lines.filter(line => Number(line.status) !== ready);
    return (
        <Paper component='article' variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='subtitle1' component='h3'>{source.characterName}</Typography>
            <Typography variant='body2' color='text.secondary'>Bags: {ageLabel(source.bags)}. Bank: {ageLabel(source.bank)}.</Typography>
            {(!source.bags.isObserved || !source.bank.isObserved) && (
                <Alert severity='warning' variant='outlined'>
                    {!source.bags.isObserved && !source.bank.isObserved ? 'Bags and bank were' : !source.bags.isObserved ? 'Bags were' : 'The bank was'} never observed for this character, so matching items there are unknown, not absent.
                </Alert>
            )}
            {toMail.length > 0 && <>
                <Typography variant='subtitle2' component='h4'>To mail</Typography>
                <Lines lines={toMail} names={names} label={`Items ${source.characterName} can mail`} />
            </>}
            {notRouted.length > 0 && <>
                <Typography variant='subtitle2' component='h4'>Matched, not routed</Typography>
                <Lines lines={notRouted} names={names} label={`Matched items of ${source.characterName} that are not routed`} />
            </>}
            {source.lines.length === 0 && <Typography variant='body2' color='text.secondary'>No observed item here matches a rule.</Typography>}
        </Paper>
    );
};

/** The mail plan: per character, what its observed bags and bank hold that a rule sends elsewhere. */
export const MailPlanView = ({ plan, names }: { plan: MailPlan; names: ItemNames }) => {
    const { reserve } = useTranslation(mailRoutingText);
    const lines = plan.sources.flatMap(source => source.lines);
    const anyBindingUnknown = lines.some(line => Number(line.status) === bindingUnknown);
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                {plan.isDemo && <DemoChip />}
                <Typography variant='body2' color='text.secondary'>
                    Computed from observed bags and bank each time it is shown. Atlas mails nothing; follow it by hand. Items in mail, in auction listings or equipped are never sources. {reserve.explanation} A plan rule sends at most what the plan still needs after what the destination holds, handed out in the order the characters are listed. Postage is not shown: no cost is observed.
                </Typography>
            </Box>
            {anyBindingUnknown && (
                <Alert severity='info' variant='outlined'>
                    Binding is only known for bags and bank exported by the Forever Atlas addon on a game client that reports it. Stacks from any other source, or from an older export, are listed as “binding unknown – check in game” and are not marked ready to mail. Atlas does not guess binding from the item.
                </Alert>
            )}
            {plan.sources.length === 0
                ? <Typography color='text.secondary'>No observed item matches a routing rule.</Typography>
                : plan.sources.map(source => <SourceCard key={source.characterId.toString()} source={source} names={names} />)}
        </Box>
    );
};
