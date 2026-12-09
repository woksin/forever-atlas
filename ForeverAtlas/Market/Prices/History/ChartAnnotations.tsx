// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { contentText } from '../../../Content/contentText';
import { factStatusLabels } from '../../../Content/labels';
import { LedgerCategory } from '../../../Ledger/LedgerCategory';
import { LedgerOrigin } from '../../../Ledger/LedgerOrigin';
import { useLedgerLabels } from '../../../Ledger/useLedgerLabels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ChartMarkersForItem } from './ChartMarkers';
import { chartAnnotationsText } from './chartAnnotationsText';
import '../PricesViews.css';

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
    const data = result.isReady && result.hasData ? result.data : undefined;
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
    const format = useMessageFormat();
    return <g aria-hidden='true'>
        {rows.map(row => {
            const px = x(row.date.getTime());
            const title = `${row.label} · ${format.instant(row.date)} · ${row.details}`;
            if (!row.sale) return <line key={row.key} x1={px} x2={px} y1={top} y2={bottom}
                stroke={'var(--cratis-warning-text)'} strokeWidth={1.5} strokeDasharray='6 4'><title>{title}</title></line>;
            const unit = row.sale.unitCopper;
            const py = priceScale && unit >= priceScale.min && unit <= priceScale.max ? priceScale.y(unit) : bottom + 7;
            return <path key={row.key} d={`M ${px} ${py - 5} l 5 5 -5 5 -5 -5 Z`}
                fill={'var(--cratis-success-text)'} stroke={'var(--cratis-surface-card)'}><title>{title}</title></path>;
        })}
    </g>;
};

export const ChartAnnotationNotes = ({ rows, unavailable, loaded }: ReturnType<typeof useChartAnnotations>) => {
    const id = useId();
    const text = useTranslation(chartAnnotationsText);
    const format = useMessageFormat();
    if (!loaded && !unavailable) return null;
    return <section className='prices-annotations' aria-labelledby={id}>
        <h3 className='prices-subheading prices-subheading--small' id={id}>{text.heading}</h3>
        {unavailable && <p className='prices-text' role='status'>{text.unavailable}</p>}
        {loaded && !unavailable && <p className='prices-text prices-muted'>
            {text.contentNote}{' '}<RouterLink to='/content'>{text.timeline}</RouterLink>
        </p>}
        {rows.length === 0 && loaded && !unavailable && <p className='prices-text'>{text.empty}</p>}
        {rows.length > 0 && <>
            {rows.some(row => row.sale) && <p className='prices-text prices-muted'>{text.saleNote}</p>}
            {rows.some(row => row.sale?.fromAuctionMail) && <p className='prices-text prices-muted'>{text.mailNote}</p>}
            <ul className='prices-annotations__list'>
                {rows.map(row => <li className='prices-annotations__item' key={row.key}>
                    <strong>{row.label}</strong>{' · '}<time dateTime={row.date.toISOString()}>{format.instant(row.date)}</time>{' · '}{row.details}
                    {row.source && <> · <a href={row.source.url} target='_blank' rel='noopener noreferrer'>{row.source.headline}</a></>}
                </li>)}
            </ul>
        </>}
    </section>;
};
