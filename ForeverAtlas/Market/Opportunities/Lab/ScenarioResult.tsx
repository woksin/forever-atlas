// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { ReactNode } from 'react';
import { scrollTableSx } from '../../../Design/responsive';
import { OpportunityReason } from '../OpportunityReason';
import { OpportunityStatus } from '../OpportunityStatus';
import { ScenarioKind } from '../ScenarioKind';
import { BookEvidenceView, OpportunityBookView, OpportunityScenario } from './Lab';
import { useLabFormat } from './useLabFormat';

const Facts = ({ rows }: { rows: [string, ReactNode][] }) => <Box component='dl' sx={{ m: 0, overflowWrap: 'anywhere' }}>
    {rows.map(([label, value]) => <Box key={label} sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mb: 0.5 }}>
        <Typography component='dt' variant='body2' sx={{ fontWeight: 'bold' }}>{label}</Typography>
        <Typography component='dd' variant='body2' sx={{ m: 0 }}>{value}</Typography>
    </Box>)}
</Box>;

export const Evidence = ({ book, evaluation, model }: { book: OpportunityBookView; evaluation?: BookEvidenceView; model?: string }) => {
    const { text, dateTime } = useLabFormat();
    const evidence = evaluation ?? book.evidence;
    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1}>
            <Typography variant='h6' component='h2'>{text.evidence}</Typography>
            <Facts rows={[
                [text.market, `${book.marketKey} · ${book.sample}`], [text.source, `${evidence.source} · ${evidence.snapshotId}`],
                [text.build, evidence.gameBuild], [text.coverage, evidence.coverage === 'Complete' ? text.complete : evidence.coverage],
                [text.observed, dateTime(evidence.observedAt)], [text.retrieved, dateTime(evidence.retrievedAt)],
                [text.expires, dateTime(evidence.validUntil)], [text.asOf, dateTime(evidence.asOf)],
                [text.model, model ?? '—'],
            ]} />
            <Typography variant='body2'>{text.assumptions}</Typography>
            <Typography variant='body2'>{text.feeNote}</Typography>
        </Stack>
    </Paper>;
};

const OutcomeTable = ({ result }: { result: OpportunityScenario }) => {
    const { text, copper, quantity } = useLabFormat();
    const labels = {
        [ScenarioKind.collapse]: text.collapse, [ScenarioKind.base]: text.base,
        [ScenarioKind.optimistic]: text.optimistic, [ScenarioKind.allAtTarget]: text.allAtTarget,
    };
    const headings = [text.targetUnits, text.unsold, text.netSales, text.fallbackSales, text.residual, text.cash, text.gain];
    return <Stack spacing={1}>
        <Typography variant='h6' component='h2'>{text.outcomes}</Typography>
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label={text.outcomes} sx={scrollTableSx}>
                <TableHead><TableRow><TableCell>{text.scenario}</TableCell>{headings.map(heading =>
                    <TableCell key={heading} align='right'>{heading}</TableCell>)}</TableRow></TableHead>
                <TableBody>{result.outcomes.map(row => <TableRow key={row.kind}>
                    <TableCell component='th' scope='row'>{labels[row.kind]}</TableCell>
                    <TableCell align='right'>{quantity(row.targetUnits)}</TableCell>
                    <TableCell align='right'>{quantity(row.unsoldUnits)}</TableCell>
                    <TableCell align='right'>{copper(row.saleNetCopper)}</TableCell>
                    <TableCell align='right'>{copper(row.fallbackSaleNetCopper)}</TableCell>
                    <TableCell align='right'>{copper(row.residualCopper)}</TableCell>
                    <TableCell align='right'>{copper(row.cashDeltaCopper)}</TableCell>
                    <TableCell align='right'>{copper(row.economicGainCopper)}</TableCell>
                </TableRow>)}</TableBody>
            </Table>
        </TableContainer>
        <Facts rows={[
            [text.minTarget, result.minimumTargetUnits == null ? text.infeasible : quantity(result.minimumTargetUnits)],
            [text.breakEven, result.breakEvenUnitCopper == null ? text.infeasible : copper(result.breakEvenUnitCopper)],
        ]} />
    </Stack>;
};

export const ScenarioResult = ({ result, prefix }: { result: OpportunityScenario; prefix: boolean }) => {
    const { text, copper, quantity, ask, percent } = useLabFormat();
    const status = result.status === OpportunityStatus.stale ? text.stale :
        result.status === OpportunityStatus.blocked ? text.blocked : text.unknown;
    const reasons: Partial<Record<OpportunityReason, string>> = {
        [OpportunityReason.demoDisabled]: text.disabled, [OpportunityReason.bookUnavailable]: text.unavailableBook,
        [OpportunityReason.expiredEvidence]: text.expiredBook, [OpportunityReason.invalidInputs]: text.invalid,
        [OpportunityReason.depthUnavailable]: text.missingDepth, [OpportunityReason.ownershipUnverified]: text.unknownOwnership,
        [OpportunityReason.ownLotsInBook]: text.ownLots, [OpportunityReason.insufficientDepth]: text.insufficient,
        [OpportunityReason.cashCapExceeded]: text.exceedsCap, [OpportunityReason.exitAssumptionsRequired]: text.missingExit,
        [OpportunityReason.sellThroughExceedsFill]: text.exceedsFill, [OpportunityReason.outOfRange]: text.outOfRange,
    };
    const fill = result.acquisition;
    return <Stack spacing={2} aria-live='polite'>
        {result.status !== OpportunityStatus.available && <Alert severity='warning'>
            <strong>{status}</strong> · {reasons[result.reason] ?? text.unknown}
        </Alert>}
        {fill && <Paper variant='outlined' sx={{ p: 2 }}>
            <Typography variant='h6' component='h2'>{text.acquisition}</Typography>
            <Facts rows={[
                [text.acquired, quantity(fill.units)], [text.unfilled, quantity(fill.unfilledUnits)], [text.excess, quantity(fill.excessUnits)],
                [text.purchase, copper(fill.costCopper)], [text.required, copper(result.cashRequiredCopper)],
                [text.average, ask(fill.average)], [text.marginal, ask(fill.marginalAsk)],
                ...(prefix ? ([[text.next, fill.nextAsk ? ask(fill.nextAsk) : text.nextUnknown],
                    [text.gap, percent(fill.gapPercent)]] satisfies [string, ReactNode][]) : []),
                ...(fill.lotIds.length ? ([[text.chosenLots, fill.lotIds.join(', ')]] satisfies [string, ReactNode][]) : []),
            ]} />
        </Paper>}
        {result.outcomes.length > 0 && <OutcomeTable result={result} />}
    </Stack>;
};
