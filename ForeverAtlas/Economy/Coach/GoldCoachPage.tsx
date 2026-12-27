// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { ChartAlternative } from '../../Design/ChartAlternative';
import { formatRange } from '../../Design/evidence';
import { formatCopper } from '../../Design/format';
import { QueryState } from '../../Design/QueryState';
import { ItemLabel, useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { CashDirection } from '../../Ledger/CashDirection';
import { useLedgerLabels } from '../../Ledger/useLedgerLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import type { ActivityYieldRow } from '../../Today/ActivityYield/ActivityYield';
import { activityYieldText } from '../../Today/ActivityYield/activityYieldText';
import { YieldActivity } from '../../Today/ActivityYield/YieldActivity';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { GoldCoachForWorkspace, type GoldCoach } from './GoldCoach';
import { goldCoachText } from './goldCoachText';
import '../../Agenda/agenda.css';
import './goldCoach.css';

const activityPath: Record<YieldActivity, string> = {
    [YieldActivity.farming]: '/farming', [YieldActivity.cooldownCrafts]: '/workshop',
    [YieldActivity.auctionTrading]: '/market', [YieldActivity.raidCash]: '/ledger',
};

const useCoachFormat = () => {
    const format = useMessageFormat();
    const text = useTranslation(goldCoachText);
    const { categoryLabels } = useLedgerLabels();
    const activities = useTranslation(activityYieldText);
    const activityLabels = {
        [YieldActivity.farming]: activities.farming.label, [YieldActivity.cooldownCrafts]: activities.cooldownCrafts.label,
        [YieldActivity.auctionTrading]: activities.auctionTrading.label, [YieldActivity.raidCash]: activities.raidCash.label,
    };
    const gold = new Intl.NumberFormat(format.locale, { maximumFractionDigits: 2 });
    const ratio = new Intl.NumberFormat(format.locale, { style: 'percent' });
    const range = (low: number, high: number) => formatRange(gold.format(low), gold.format(high), format.locale);
    const money = (value?: number | null) => value == null ? text.unknown : formatCopper(value, format.locale);
    const share = (value: number) => ratio.format(value);
    const rate = (row: ActivityYieldRow) => row.lowCopperPerHour == null || row.highCopperPerHour == null
        ? format.fill(text.sessions, { count: row.ratedSessions })
        : format.fill(text.rate, { range: range(row.lowCopperPerHour / 10_000, row.highCopperPerHour / 10_000), count: row.ratedSessions });
    return { format, text, categoryLabels, activityLabels, range, money, share, rate };
};

const CoachPanel = ({ title, children }: { title: string; children: ReactNode }) => <Surface className='agenda-panel'>
    <h2 className='agenda-heading'>{title}</h2>
    {children}
</Surface>;

const CoachMix = ({ mix }: { mix: GoldCoach['mix'] }) => {
    const { text, categoryLabels, money, share } = useCoachFormat();
    const direction = (value: CashDirection) => value === CashDirection.income ? text.income : text.expense;
    if (!mix.length) return <p>{text.unknown}</p>;
    return <ChartAlternative label={text.mix} summary={text.mixBasis} columns={[text.category, text.direction, text.amount, text.share]}
        rows={mix.map(row => [categoryLabels[row.category], direction(row.direction), money(row.copper), share(row.share)])}>
        <div role='img' aria-label={text.mix}>
            {mix.map(row => <div key={`${row.direction}:${row.category}`} aria-hidden='true'>
                <span>{direction(row.direction)} · {categoryLabels[row.category]} · {share(row.share)} </span>
                <svg viewBox='0 0 100 8' width='100' height='8' aria-hidden='true'><rect width={row.share * 100} height='8' fill='currentColor' /></svg>
            </div>)}
        </div>
    </ChartAlternative>;
};

const CoachResults = ({ data, workspaceId }: { data: GoldCoach; workspaceId: Guid }) => {
    const { format, text, categoryLabels, activityLabels, range, money, share, rate } = useCoachFormat();
    const names = useItemNames(data.isDemo ? undefined : workspaceId);
    const { headline, leakSummary: leaks, weeklyPlays: plays } = data;
    const to = (path: string, market?: string) => `${path}?${new URLSearchParams({ workspace: workspaceId.toString(), ...(market ? { market } : {}) })}`;
    const itemLink = (id: number, market?: string) => <AtlasLink to={to(`/market/items/${id}`, market)}><ItemLabel itemId={id} names={names} /></AtlasLink>;
    const income = headline?.largestIncome;
    return <>
        <p className='agenda-strong'>{headline ? format.fill(text.headline, { days: data.windowDays, range: range(headline.lowNetGold, headline.highNetGold),
            source: income ? format.fill(text.largestIncome, { share: share(income.share), category: categoryLabels[income.category] }) : '' })
            : format.fill(text.noLedger, { days: data.windowDays })}</p>
        <p className='agenda-secondary'>{format.fill(text.basis, { date: format.instant(data.asOf) })}</p>
        {data.isDemo && <p>{text.demo}</p>}
        <CoachPanel title={text.mix}>
            <CoachMix mix={data.mix} />
        </CoachPanel>
        <CoachPanel title={text.rates}>
            {data.activities.length ? <ul>{data.activities.map(row => <li key={row.activity}>{activityLabels[row.activity]}: {rate(row)}</li>)}</ul> : <p>{text.unknown}</p>}
        </CoachPanel>
        <CoachPanel title={text.leaks}>
            <ul>
                <li><AtlasLink to={to('/ledger')}>{format.fill(text.fees, { amount: money(leaks.feesAndDepositsCopper) })}</AtlasLink></li>
                <li><AtlasLink to={to('/ledger')}>{format.fill(text.repairs, { amount: money(leaks.repairsCopper) })}</AtlasLink></li>
                {leaks.expiries.map(row => <li key={row.itemId}>{itemLink(row.itemId)}: {format.fill(text.expiry, {
                    sold: row.sold, expired: row.expired, sample: row.sampleSize, rate: row.expiryEstimate == null ? '' : format.fill(text.expiryRate, { rate: share(row.expiryEstimate) }),
                })}</li>)}
            </ul>
        </CoachPanel>
        <CoachPanel title={text.plays}>
            {!plays.activity && !plays.held.length && !plays.higherBand ? <p>{text.noPlays}</p> : <ol>
                {plays.activity && <li><AtlasLink to={to(activityPath[plays.activity.activity])}>
                    {format.fill(text.activityPlay, { activity: activityLabels[plays.activity.activity] })}</AtlasLink>
                    <p>{format.fill(text.activityWhy, { rate: rate(plays.activity) })}</p></li>}
                {plays.held.length > 0 && <li>{text.heldPlay}<ul>{plays.held.map(item => <li key={item.itemId}>{itemLink(item.itemId, item.marketKey)}
                    <p>{format.fill(text.heldWhy, { quantity: item.quantity, use: item.use === 'craft' ? text.craft : text.sell,
                        best: money(item.bestUnitCopper), vendor: money(item.vendorUnitCopper) })}</p></li>)}</ul></li>}
                {plays.higherBand && <li>{text.higherPlay}: {itemLink(plays.higherBand.itemId)}
                    <p>{format.fill(text.higherWhy, { sold: plays.higherBand.sold, sample: plays.higherBand.sampleSize, rate: share(plays.higherBand.sellThrough) })}</p></li>}
            </ol>}
        </CoachPanel>
    </>;
};

const WorkspaceCoach = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const [result] = GoldCoachForWorkspace.use({ workspaceId, marketKey });
    const data = result.data?.asOf ? result.data : undefined;
    return <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={!!data} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
        {data && <CoachResults data={data} workspaceId={workspaceId} />}
    </QueryState>;
};

export const GoldCoachPage = () => {
    const text = useTranslation(goldCoachText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    // Real market keys are region/ruleset/house. A non-market key keeps ledger evidence available without prices.
    const marketKey = useSelectedMarket().selected?.key ?? '-';
    return <section className='agenda-stack agenda-stack--loose gold-coach'>
        <h1 className='agenda-title'>{text.title}</h1>
        {selected ? <WorkspaceCoach key={`${selected.id}:${marketKey}`} workspaceId={selected.id} marketKey={marketKey} />
            : <p role='status'>{isFailed ? text.failed : isLoading ? text.loading : text.workspace}</p>}
    </section>;
};
