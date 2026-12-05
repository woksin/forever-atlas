import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Alert, Box, Button, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { isItemIdLabel, ItemLabel, type ItemNames, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { evidenceAgeMarkers } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { marketEvidenceAge } from '../../marketFormat';
import { usePortfolioLabels } from '../usePortfolioLabels';
import { CurrentManualHolding, ItemTradingPerformance, RealizedAuctionSales, TradePerformance, TradePerformanceInWorkspace } from './TradePerformance';
import { downloadTradingCsv } from './tradePerformanceCsv';
import { formatRange } from '../../../Design/evidence';

const windows = [7, 30, 90];

const SalesCells = ({ sales }: { sales?: RealizedAuctionSales }) => {
    const { text, price: formatPrice, quantity: formatQuantity } = usePortfolioLabels();
    if (!sales) return <>{Array.from({ length: 8 }, (_, index) => <TableCell key={index} align='right'>—</TableCell>)}</>;

    return (
        <>
            <TableCell align='right'>{sales.unitsSold == null ? text.common.unknown : formatQuantity(sales.unitsSold)}</TableCell>
            <TableCell align='right'>{formatQuantity(sales.invoices)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.grossCopper)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.feesCopper)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.returnedDepositCopper)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.netCopper)}</TableCell>
            <TableCell align='right'>{sales.costBasisCopper == null ? text.performance.unknownCost : formatPrice(sales.costBasisCopper)}</TableCell>
            <TableCell align='right'>{sales.marginCopper == null ? text.common.unknown : formatPrice(sales.marginCopper)}</TableCell>
        </>
    );
};

const HoldingCells = ({ holding }: { holding?: CurrentManualHolding }) => {
    const { text, format, price: formatPrice, quantity: formatQuantity, dateTime: formatDateTime, freshnessLabels } = usePortfolioLabels();
    const referenceAt = holding?.referenceObservedAt;
    const { freshness, assessment } = marketEvidenceAge(referenceAt, undefined, useEvidenceAgeLimits());
    return (
        <>
            <TableCell align='right'>{formatQuantity(holding?.quantity)}</TableCell>
            <TableCell align='right'>{formatPrice(holding?.costBasisCopper)}</TableCell>
            <TableCell align='right'>
                {holding && holding.unrealizedCopper == null ? text.common.unknown : formatPrice(holding?.unrealizedCopper)}
                {referenceAt && <Typography variant='caption' display='block' color='text.secondary'>
                    {format.fill(text.performance.reference, {
                        prefix: holding?.isFixture ? text.performance.fixturePrefix : '', state: freshnessLabels[freshness], time: formatDateTime(referenceAt),
                    })}{evidenceAgeMarkers(assessment, format.locale).map(marker => ` · ${marker}`).join('')}
                </Typography>}
            </TableCell>
        </>
    );
};

const PerformanceRow = ({ row, names }: { row: ItemTradingPerformance; names?: ItemNames }) => {
    const { text, format, quantity: formatQuantity } = usePortfolioLabels();
    return (
    <TableRow>
        <TableCell component='th' scope='row'>
            {row.itemId != null && isItemIdLabel(row.itemId, row.itemName)
                ? <ItemLabel itemId={row.itemId} names={names} />
                : row.itemName}
            <Typography variant='caption' display='block' color='text.secondary'>
                {row.market}{row.itemId == null ? text.performance.noResolvedId : format.fill(text.performance.withId, { id: row.itemId })}
            </Typography>
        </TableCell>
        <SalesCells sales={row.sales} />
        <TableCell align='right'>{formatQuantity(row.listingsPastScheduledEnd)}</TableCell>
        <HoldingCells holding={row.holding} />
    </TableRow>
    );
};

const PerformanceTable = ({ data, names }: { data: TradePerformance; names?: ItemNames }) => {
    const { text, format } = usePortfolioLabels();
    const headings = text.performance.headings;
    const amountHeaders = [headings.unitsSold, headings.invoices, headings.gross, headings.fees, headings.deposit, headings.net, headings.costBasis, headings.margin,
        headings.pastEnd, headings.units, headings.currentBasis, headings.unrealized];
    return (
    <>
        <Typography variant='caption' color='text.secondary'>{format.fill(text.performance.range, { range: formatRange(data.fromDate, data.throughDate, format.locale) })}</Typography>
        <TableContainer component={Paper} variant='outlined' tabIndex={0} role='region' aria-labelledby='trade-performance-title'>
            <Table size='small' aria-labelledby='trade-performance-title' sx={[scrollTableSx, { minWidth: 1220 }]}>
                <TableHead>
                    <TableRow>
                        <TableCell scope='col'>{text.performance.itemMarket}</TableCell>
                        {amountHeaders.map(label => <TableCell key={label} scope='col' align='right'>{label}</TableCell>)}
                    </TableRow>
                </TableHead>
                <TableBody>{data.rows?.map(row => <PerformanceRow key={row.key} row={row} names={names} />)}</TableBody>
            </Table>
        </TableContainer>
    </>
    );
};

export const TradePerformancePanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const { text: portfolioLabels, format } = usePortfolioLabels();
    const text = portfolioLabels.performance;
    const [days, setDays] = useState(30);
    const [timeZone] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC');
    const [result] = TradePerformanceInWorkspace.use({ workspaceId, days, timeZoneId: timeZone });
    const data = result.data;
    const names = useItemNames(isDemo ? undefined : workspaceId);
    const hasRows = Boolean(data?.rows?.length);
    const canExport = result.isSuccess && result.isAuthorized && !result.isPerforming && hasRows;

    return (
        <Box component='section' aria-labelledby='trade-performance-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='trade-performance-title' variant='h6' component='h2'>{text.title}</Typography>
            {isDemo && <Alert severity='info'>{text.demo}</Alert>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                <ToggleButtonGroup size='small' exclusive value={days} onChange={(_, value: number | null) => value !== null && setDays(value)} aria-label={text.period}>
                    {windows.map(value => <ToggleButton key={value} value={value}>{format.fill(text.days, { count: value })}</ToggleButton>)}
                </ToggleButtonGroup>
                <ExportNotice audience={ExportAudience.Private} />
                <Button size='small' variant='outlined' disabled={!canExport} onClick={() => downloadTradingCsv(data, timeZone, isDemo)}>{text.download}</Button>
            </Box>
            <Typography variant='body2' color='text.secondary'>{format.fill(text.explanation, { timeZone })}            </Typography>
            <QueryState {...result} isEmpty={!data?.inputError && !hasRows} emptyMessage={text.empty}>
                {data?.inputError ? <Alert severity='warning'>{data.inputError}</Alert> : <PerformanceTable data={data} names={names} />}
            </QueryState>
            <Typography variant='caption' color='text.secondary'>{text.footnote}            </Typography>
        </Box>
    );
};
