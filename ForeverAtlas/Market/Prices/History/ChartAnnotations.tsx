// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Link, Typography, useTheme } from '@mui/material';
import { contentText } from '../../../Content/contentText';
import { factStatusLabels } from '../../../Content/labels';
import { LedgerCategory } from '../../../Ledger/LedgerCategory';
import { LedgerOrigin } from '../../../Ledger/LedgerOrigin';
import { useLedgerLabels } from '../../../Ledger/useLedgerLabels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ChartMarkersForItem } from './ChartMarkers';
import { chartAnnotationsText } from './chartAnnotationsText';

export interface ChartAnnotationScope {
    workspaceId: Guid;
    marketKey: string;
    itemId: number;
}

interface Annotation {
    key: string;
    date: Date;
    label: string;
    details: string;
    sale?: { unitCopper: number; fromAuctionMail: boolean };
    source?: { url: string; headline: string };
}

const copperLabel = (copper: string, locale?: string) => {
    const value = BigInt(copper);
    const magnitude = value < 0n ? -value : value;
    return `${value < 0n ? '−' : ''}${(magnitude / 10000n).toLocaleString(locale)}g ${magnitude / 100n % 100n}s ${magnitude % 100n}c`;
};

export const useChartAnnotations = (scope?: ChartAnnotationScope, bounds?: { start: number; end: number }) => {
    const text = useTranslation(chartAnnotationsText);
    const content = useTranslation(contentText);
    const { originLabels, categoryLabels } = useLedgerLabels();
    const format = useMessageFormat();
    const args = scope && bounds ? { ...scope, from: bounds.start, through: bounds.end } : undefined;
    const [result] = ChartMarkersForItem.when(!!args).use(args);
    const data = result.hasData ? result.data : undefined;
    // An observable query can retain its last result while switching workspace, item, market or window.
    const scoped = args && data && data.workspaceId?.toString() === args.workspaceId.toString() &&
        data.marketKey === args.marketKey && data.itemId === args.itemId && data.from === args.from && data.through === args.through;
    const statusLabels = factStatusLabels(content.labels.factStatus);
    const rows: Annotation[] = scoped ? [
        ...data.sales.map(sale => ({
            key: `sale:${sale.key}`,
            date: new Date(sale.at),
            label: text.sale,
            details: format.fill(text.saleDetails, {
                quantity: BigInt(sale.quantity).toLocaleString(format.locale),
                net: copperLabel(sale.netCopper, format.locale),
                unit: `${sale.unitIsRounded ? '≈ ' : ''}${copperLabel(sale.unitNetCopper, format.locale)}`,
                category: categoryLabels[sale.category],
                source: originLabels[sale.origin],
            }),
            sale: {
                // Only the SVG position uses Number; the displayed amount stays exact.
                unitCopper: Number(sale.unitNetCopper),
                fromAuctionMail: sale.origin === LedgerOrigin.auctionMail ||
                    (sale.origin === LedgerOrigin.journalator && sale.category === LedgerCategory.auctionSale),
            },
        })),
        ...data.content.map(event => ({
            key: `content:${event.id}`,
            date: new Date(event.at),
            label: text.content,
            details: format.fill(text.contentDetails, { status: statusLabels[event.status], assertion: event.assertion }),
            source: { url: event.sourceUrl, headline: event.headline },
        })),
    ] : [];
    return {
        rows: rows.sort((a, b) => a.date.getTime() - b.date.getTime()),
        unavailable: !!args && (!result.isAuthorized || (!result.isSuccess && !result.isPerforming)),
        loaded: !!scoped,
    };
};

interface AnnotationMarksProps {
    rows: readonly Annotation[];
    x: (time: number) => number;
    top: number;
    bottom: number;
    priceScale?: { min: number; max: number; y: (price: number) => number };
}

export const ChartAnnotationMarks = ({ rows, x, top, bottom, priceScale }: AnnotationMarksProps) => {
    const theme = useTheme();
    const format = useMessageFormat();
    return <g aria-hidden='true'>
        {rows.map(row => {
            const px = x(row.date.getTime());
            const title = `${row.label} · ${format.instant(row.date)} · ${row.details}`;
            if (!row.sale) return <line key={row.key} x1={px} x2={px} y1={top} y2={bottom}
                stroke={theme.palette.warning.main} strokeWidth={1.5} strokeDasharray='6 4'><title>{title}</title></line>;
            const unit = row.sale.unitCopper;
            const py = priceScale && unit >= priceScale.min && unit <= priceScale.max ? priceScale.y(unit) : bottom + 7;
            return <path key={row.key} d={`M ${px} ${py - 5} l 5 5 -5 5 -5 -5 Z`}
                fill={theme.palette.success.main} stroke={theme.palette.background.paper}><title>{title}</title></path>;
        })}
    </g>;
};

export const ChartAnnotationNotes = ({ rows, unavailable, loaded }: ReturnType<typeof useChartAnnotations>) => {
    const id = useId();
    const text = useTranslation(chartAnnotationsText);
    const format = useMessageFormat();
    if (!loaded && !unavailable) return null;
    return <Box component='section' aria-labelledby={id} sx={{ mt: 1 }}>
        <Typography component='h3' variant='subtitle2' id={id}>{text.heading}</Typography>
        {unavailable && <Typography role='status' variant='body2'>{text.unavailable}</Typography>}
        {loaded && !unavailable && <Typography variant='body2' color='text.secondary'>
            {text.contentNote}{' '}<Link component={RouterLink} to='/content'>{text.timeline}</Link>
        </Typography>}
        {rows.length === 0 && loaded && !unavailable && <Typography variant='body2'>{text.empty}</Typography>}
        {rows.length > 0 && <>
            {rows.some(row => row.sale) && <Typography variant='body2' color='text.secondary'>{text.saleNote}</Typography>}
            {rows.some(row => row.sale?.fromAuctionMail) && <Typography variant='body2' color='text.secondary'>{text.mailNote}</Typography>}
            <Box component='ul' sx={{ my: 0.5, pl: 3, overflowWrap: 'anywhere' }}>
                {rows.map(row => <Typography component='li' key={row.key} variant='body2' sx={{ mb: 0.5 }}>
                    <strong>{row.label}</strong>{' · '}<time dateTime={row.date.toISOString()}>{format.instant(row.date)}</time>{' · '}{row.details}
                    {row.source && <> · <Link href={row.source.url} target='_blank' rel='noopener noreferrer'>{row.source.headline}</Link></>}
                </Typography>)}
            </Box>
        </>}
    </Box>;
};
