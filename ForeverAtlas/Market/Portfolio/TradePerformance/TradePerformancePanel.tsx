import { useState } from 'react';
import { Alert, Box, Button, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { isItemIdLabel, ItemLabel, type ItemNames, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { formatDateTime, formatPrice, formatQuantity, freshnessOf } from '../../marketFormat';
import { CurrentManualHolding, ItemTradingPerformance, RealizedAuctionSales, TradePerformance, TradePerformanceInWorkspace } from './TradePerformance';
import { downloadTradingCsv } from './tradePerformanceCsv';

const windows = [7, 30, 90];
const saleHeaders = ['Units sold', 'Sale invoices', 'Gross sales', 'Recorded fees', 'Returned deposit', 'Net proceeds', 'Sold cost basis', 'Realized margin'];
const amountHeaders = [...saleHeaders, 'Past scheduled end', 'Current units', 'Current cost basis', 'Unrealized P&L'];

const SalesCells = ({ sales }: { sales?: RealizedAuctionSales }) => {
    if (!sales) return <>{saleHeaders.map(header => <TableCell key={header} align='right'>—</TableCell>)}</>;

    return (
        <>
            <TableCell align='right'>{sales.unitsSold == null ? 'Unknown' : formatQuantity(sales.unitsSold)}</TableCell>
            <TableCell align='right'>{formatQuantity(sales.invoices)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.grossCopper)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.feesCopper)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.returnedDepositCopper)}</TableCell>
            <TableCell align='right'>{formatPrice(sales.netCopper)}</TableCell>
            <TableCell align='right'>{sales.costBasisCopper == null ? 'Unknown cost' : formatPrice(sales.costBasisCopper)}</TableCell>
            <TableCell align='right'>{sales.marginCopper == null ? 'Unknown' : formatPrice(sales.marginCopper)}</TableCell>
        </>
    );
};

const HoldingCells = ({ holding }: { holding?: CurrentManualHolding }) => {
    const referenceAt = holding?.referenceObservedAt;
    return (
        <>
            <TableCell align='right'>{formatQuantity(holding?.quantity)}</TableCell>
            <TableCell align='right'>{formatPrice(holding?.costBasisCopper)}</TableCell>
            <TableCell align='right'>
                {holding && holding.unrealizedCopper == null ? 'Unknown' : formatPrice(holding?.unrealizedCopper)}
                {referenceAt && <Typography variant='caption' display='block' color='text.secondary'>
                    {holding?.isFixture ? 'Fixture · ' : ''}{freshnessOf(referenceAt)} · {formatDateTime(referenceAt)}
                </Typography>}
            </TableCell>
        </>
    );
};

const PerformanceRow = ({ row, names }: { row: ItemTradingPerformance; names?: ItemNames }) => (
    <TableRow>
        <TableCell component='th' scope='row'>
            {row.itemId != null && isItemIdLabel(row.itemId, row.itemName)
                ? <ItemLabel itemId={row.itemId} names={names} />
                : row.itemName}
            <Typography variant='caption' display='block' color='text.secondary'>
                {row.market}{row.itemId == null ? ' · no resolved item ID' : ` · #${row.itemId}`}
            </Typography>
        </TableCell>
        <SalesCells sales={row.sales} />
        <TableCell align='right'>{formatQuantity(row.listingsPastScheduledEnd)}</TableCell>
        <HoldingCells holding={row.holding} />
    </TableRow>
);

const PerformanceTable = ({ data, names }: { data: TradePerformance; names?: ItemNames }) => (
    <>
        <Typography variant='caption' color='text.secondary'>{data.fromDate} through {data.throughDate}</Typography>
        <TableContainer component={Paper} variant='outlined' tabIndex={0} role='region' aria-labelledby='trade-performance-title'>
            <Table size='small' aria-labelledby='trade-performance-title' sx={{ minWidth: 1220 }}>
                <TableHead>
                    <TableRow>
                        <TableCell scope='col'>Item / market</TableCell>
                        {amountHeaders.map(label => <TableCell key={label} scope='col' align='right'>{label}</TableCell>)}
                    </TableRow>
                </TableHead>
                <TableBody>{data.rows?.map(row => <PerformanceRow key={row.key} row={row} names={names} />)}</TableBody>
            </Table>
        </TableContainer>
    </>
);

export const TradePerformancePanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const [days, setDays] = useState(30);
    const [timeZone] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC');
    const [result] = TradePerformanceInWorkspace.use({ workspaceId, days, timeZoneId: timeZone });
    const data = result.data;
    const names = useItemNames(isDemo ? undefined : workspaceId);
    const hasRows = Boolean(data?.rows?.length);
    const canExport = result.isSuccess && result.isAuthorized && !result.isPerforming && hasRows;

    return (
        <Box component='section' aria-labelledby='trade-performance-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='trade-performance-title' variant='h6' component='h2'>Trading P&L</Typography>
            {isDemo && <Alert severity='info'>Demo workspace. Sample invoices are excluded.</Alert>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                <ToggleButtonGroup size='small' exclusive value={days} onChange={(_, value: number | null) => value !== null && setDays(value)} aria-label='Trading period'>
                    {windows.map(value => <ToggleButton key={value} value={value}>{value} days</ToggleButton>)}
                </ToggleButtonGroup>
                <Button size='small' variant='outlined' disabled={!canExport} onClick={() => downloadTradingCsv(data, timeZone, isDemo)}>Download CSV</Button>
            </Box>
            <Typography variant='body2' color='text.secondary'>
                All markets in this workspace. Periods include today ({timeZone}). Sales use the date the addon first saw the invoice, not the sale time.
                The importer captures sales with a recorded cut and deposit. Net is gross plus returned deposit minus that cut; original posting costs are not observed.
            </Typography>
            <QueryState {...result} isEmpty={!data?.inputError && !hasRows} emptyMessage='No counted auction sales, past listing end times or current manual holdings to show.'>
                {data?.inputError ? <Alert severity='warning'>{data.inputError}</Alert> : <PerformanceTable data={data} names={names} />}
            </QueryState>
            <Typography variant='caption' color='text.secondary'>
                Sold cost uses weighted-average acquisition cost where item, quantity and basis are known. Name-only invoices match only a unique exact item name in that market.
                Past scheduled ends are from the latest imported listings, not confirmed expirations; they cannot establish a sell-through rate.
                Current holdings and marks are manual-position estimates, not adjusted by mail or ledger decisions.
            </Typography>
        </Box>
    );
};
