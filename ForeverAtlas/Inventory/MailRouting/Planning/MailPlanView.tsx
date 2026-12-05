// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { MailPlan } from './Planning';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { ItemLabel, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { DemoChip } from '../../../Design/Planning';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

type Source = MailPlan['sources'][number];
type Line = Source['lines'][number];
type Age = Source['bags'];

const ready = 0;
const bindingUnknown = 1;
const bound = 2;
const keptForReserve = 5;

/** Localized text of the mail plan. Statuses and keep reasons are indexed by the MailLineStatus and MailKeepReason enums. */
const useMailPlanText = () => {
    const { mail: { plan: text } } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const quantity = (value: number) => value.toLocaleString(format.locale ?? 'en-US');

    const keepLabel = (line: Line) => {
        const reason = text.keepReasons[Number(line.keepReason)] ?? '';
        const kept = quantity(line.keptOnSource);
        if (!reason) return format.fill(text.afterKeeping, { kept });
        return line.keepNote
            ? format.fill(text.afterKeepingReasonNote, { kept, reason, note: line.keepNote })
            : format.fill(text.afterKeepingReason, { kept, reason });
    };

    /** The age of one observation. A container that was never observed, or has no date, stays unknown. */
    const ageLabel = (age: Age): string => {
        if (!age.isObserved) return text.ageNever;
        const when = age.observedAt ? format.fill(text.ageObserved, { when: formatRelative(age.observedAt, undefined, format.locale) }) : text.ageNoDate;
        const stale = age.knowledge === 'stale' ? text.ageStale : '';
        return `${when}${stale}${age.completeness === SectionCompleteness.partial ? text.agePartial : ''}`;
    };

    const where = (line: Line) => {
        const inBank = line.quantity - line.inBags;
        if (inBank <= 0) return text.whereBags;
        return line.inBags <= 0 ? text.whereBank : format.fill(text.whereBoth, { bags: quantity(line.inBags), bank: quantity(inBank) });
    };

    return { text, format, quantity, keepLabel, ageLabel, where };
};

const ReserveLocation = ({ line }: { line: Line }) => {
    const { text, format, quantity } = useMailPlanText();
    const bank = line.quantity - line.inBags;
    if (bank <= 0) return text.reserve.bags;
    if (line.inBags <= 0) return text.reserve.bank;
    return format.fill(text.reserve.split, { bags: quantity(line.inBags), bank: quantity(bank) });
};

const Lines = ({ lines, names, label }: { lines: Line[]; names: ItemNames; label: string }) => {
    const { text, format, quantity, keepLabel, where } = useMailPlanText();
    return (
    <TableContainer>
        <Table size='small' aria-label={label} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    <TableCell>{text.headings.item}</TableCell>
                    <TableCell align='right'>{text.headings.quantity}</TableCell>
                    <TableCell>{text.headings.observedIn}</TableCell>
                    <TableCell>{text.headings.destination}</TableCell>
                    <TableCell>{text.headings.state}</TableCell>
                </TableRow>
            </TableHead>
            <TableBody>
                {lines.map(line => {
                    const status = Number(line.status);
                    const reserveLine = status === keptForReserve;
                    return <TableRow key={`${line.itemId}:${status}`}>
                        <TableCell component='th' scope='row'><ItemLabel itemId={line.itemId} names={names} /></TableCell>
                        <TableCell align='right'>
                            {quantity(line.quantity)}
                            {!reserveLine && line.keptOnSource > 0 && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{keepLabel(line)}</Typography>}
                            {line.neededByPlan != null && (
                                <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>
                                    {format.fill(line.usesFullPlanNeed ? text.fullPlanNeed : text.neededByPlan, { plan: line.planName, quantity: quantity(line.neededByPlan) })}
                                </Typography>
                            )}
                        </TableCell>
                        <TableCell>{reserveLine ? <ReserveLocation line={line} /> : where(line)}</TableCell>
                        <TableCell>
                            {line.destinationName}
                            {line.ruleName && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{format.fill(text.rule, { name: line.ruleName })}</Typography>}
                        </TableCell>
                        <TableCell>
                            <Chip size='small' variant={status === ready ? 'filled' : 'outlined'} color={status === ready ? 'success' : 'warning'}
                                label={reserveLine ? text.reserve.held : text.statuses[status] ?? text.statusUnknown} />
                            {reserveLine && line.keepNote && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{line.keepNote}</Typography>}
                            {line.reason && status !== bindingUnknown && status !== bound && <Typography variant='caption' sx={{ display: 'block' }}>{line.reason}</Typography>}
                            {!reserveLine && line.scopeBlockers && line.scopeBlockers !== line.reason && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{line.scopeBlockers}</Typography>}
                        </TableCell>
                    </TableRow>;
                })}
            </TableBody>
        </Table>
    </TableContainer>
    );
};

const SourceCard = ({ source, names }: { source: Source; names: ItemNames }) => {
    const { text, format, ageLabel } = useMailPlanText();
    const toMail = source.lines.filter(line => Number(line.status) === ready);
    const notRouted = source.lines.filter(line => Number(line.status) !== ready);
    return (
        <Paper component='article' variant='outlined' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='subtitle1' component='h3'>{source.characterName}</Typography>
            <Typography variant='body2' color='text.secondary'>{format.fill(text.sourceAges, { bags: ageLabel(source.bags), bank: ageLabel(source.bank) })}</Typography>
            {(!source.bags.isObserved || !source.bank.isObserved) && (
                <Alert severity='warning' variant='outlined'>
                    {!source.bags.isObserved && !source.bank.isObserved ? text.neverBoth : !source.bags.isObserved ? text.neverBags : text.neverBank}
                </Alert>
            )}
            {toMail.length > 0 && <>
                <Typography variant='subtitle2' component='h4'>{text.toMail}</Typography>
                <Lines lines={toMail} names={names} label={format.fill(text.toMailAria, { name: source.characterName })} />
            </>}
            {notRouted.length > 0 && <>
                <Typography variant='subtitle2' component='h4'>{text.notRouted}</Typography>
                <Lines lines={notRouted} names={names} label={format.fill(text.notRoutedAria, { name: source.characterName })} />
            </>}
            {source.lines.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noMatch}</Typography>}
        </Paper>
    );
};

/** The mail plan: per character, what its observed bags and bank hold that a rule sends elsewhere. */
export const MailPlanView = ({ plan, names }: { plan: MailPlan; names: ItemNames }) => {
    const { text } = useMailPlanText();
    const lines = plan.sources.flatMap(source => source.lines);
    const anyBindingUnknown = lines.some(line => Number(line.status) === bindingUnknown);
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                {plan.isDemo && <DemoChip />}
                <Typography variant='body2' color='text.secondary'>
                    {text.explanation}
                </Typography>
            </Box>
            {anyBindingUnknown && (
                <Alert severity='info' variant='outlined'>
                    {text.bindingUnknown}
                </Alert>
            )}
            {plan.sources.length === 0
                ? <Typography color='text.secondary'>{text.noRules}</Typography>
                : plan.sources.map(source => <SourceCard key={source.characterId.toString()} source={source} names={names} />)}
        </Box>
    );
};
