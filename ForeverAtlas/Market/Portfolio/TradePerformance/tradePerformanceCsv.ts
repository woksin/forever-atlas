import type { CurrentManualHolding, RealizedAuctionSales, TradePerformance } from './TradePerformance';

const csvCell = (value: string | number | null | undefined): string => {
    if (value == null) return '';
    if (typeof value === 'number') return String(value);
    // Imported item names are untrusted. Quoting alone does not stop spreadsheet formulas.
    const safe = /^(?:\s*[=+\-@＝＋－＠]|[\t\r\n])/.test(value) ? `'${value}` : value;
    return /[",\r\n]/.test(safe) ? `"${safe.replaceAll('"', '""')}"` : safe;
};

const salesCells = (sales?: RealizedAuctionSales) => [
    sales?.unitsSold, sales?.invoices, sales?.grossCopper, sales?.feesCopper, sales?.returnedDepositCopper,
    sales?.netCopper, sales?.costBasisCopper, sales?.marginCopper,
];

const holdingCells = (holding?: CurrentManualHolding) => {
    const referenceAt = holding?.referenceObservedAt;
    return [holding?.quantity, holding?.costBasisCopper, holding?.unrealizedCopper,
        referenceAt ? new Date(referenceAt).toISOString() : undefined, referenceAt ? String(holding?.isFixture) : undefined];
};

export const tradingCsv = (performance: TradePerformance, timeZone: string, isDemo: boolean): string => {
    const header = [
        'fromLocalDate', 'throughLocalDate', 'timeZone', 'demoWorkspace', 'itemId', 'itemName', 'market',
        'unitsSold', 'saleInvoices', 'grossCopper', 'recordedFeeCopper', 'recordedReturnedDepositCopper', 'netMailCopper',
        'soldCostBasisCopper', 'realizedMarginCopper', 'listingsPastScheduledEndNotConfirmedExpired',
        'manualHoldingQuantity', 'manualHoldingCostBasisCopper', 'unrealizedCopper', 'referenceObservedAt', 'referenceIsFixture',
    ];
    const rows = performance.rows.map(({ itemId, itemName, market, sales, listingsPastScheduledEnd, holding }) => [
        performance.fromDate, performance.throughDate, timeZone, String(isDemo), itemId, itemName, market,
        ...salesCells(sales), listingsPastScheduledEnd, ...holdingCells(holding),
    ]);
    return [header, ...rows].map(row => row.map(csvCell).join(',')).join('\r\n') + '\r\n';
};

export const downloadTradingCsv = (performance: TradePerformance, timeZone: string, isDemo: boolean): void => {
    const url = URL.createObjectURL(new Blob([tradingCsv(performance, timeZone, isDemo)], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = `forever-atlas-trading-${performance.fromDate}-to-${performance.throughDate}.csv`;
    try {
        document.body.append(link);
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
