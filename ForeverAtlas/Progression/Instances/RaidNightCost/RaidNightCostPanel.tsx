import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Card, CardContent, Stack, Typography } from '@mui/material';
import { formatRange } from '../../../Design/evidence';
import { formatSignedCopper } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RaidNightCostsInWorkspace } from './RaidNightCostQuery';
import type { RaidNightCostReading, RaidNightItem, RaidNightRange } from './RaidNightCostQuery';
import { raidNightCostText } from './raidNightCostText';

const rangeLabel = (value: RaidNightRange | null | undefined, unknown: string, locale?: string): string => value == null ? unknown :
    formatRange(formatSignedCopper(value.lowCopper, locale), formatSignedCopper(value.highCopper, locale), locale);

const CostLine = ({ label, value, source, at }: {
    label: string; value?: RaidNightRange; source: string; at?: Date;
}) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    return (
        <div>
            <Typography>{label}: {rangeLabel(value, text.unknown, format.locale)}</Typography>
            <Typography variant='body2' color='text.secondary'>
                {at ? format.fill(text.at, { source, time: format.instant(at) }) : source}
            </Typography>
        </div>
    );
};

const RaidNightItems = ({ items }: { items: RaidNightItem[] }) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    if (items.length === 0) return null;
    return (
        <Stack component='ul' sx={{ mt: 0, mb: 0, pl: 3 }}>
            {items.map(item => (
                <Typography component='li' key={item.itemId} variant='body2'>
                    {format.fill(text.item, { id: item.itemId, quantity: item.quantity })}: {rangeLabel(item.value, text.unknown, format.locale)}
                    {item.priceSource && item.pricedAt && ` · ${format.fill(text.at, { source: item.priceSource, time: format.instant(item.pricedAt) })}`}
                </Typography>
            ))}
        </Stack>
    );
};

const RaidNightCard = ({ night }: { night: RaidNightCostReading }) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    return (
        <Card component='article' variant='outlined'>
            <CardContent>
                <Stack spacing={1}>
                    <Typography component='h3' variant='h6'>{night.date} · {night.characterName}</Typography>
                    <Typography variant='body2' color='text.secondary'>{text.attendance}</Typography>
                    {night.attendance.map((entry, index) => (
                        <Typography key={`${entry.enteredAt}:${index}`} variant='body2'>
                            {format.fill(text.entry, {
                                raid: entry.name ?? (entry.instanceId == null ? text.raid : format.fill(text.instance, { id: entry.instanceId })),
                                time: format.instant(entry.enteredAt),
                            })}
                        </Typography>
                    ))}
                    <CostLine label={text.consumables} value={night.consumableValue} source={text.consumableSource} />
                    {night.market && <Typography variant='body2'>{format.fill(text.market, { market: night.market })}</Typography>}
                    <RaidNightItems items={night.consumables} />
                    <CostLine label={text.repair} value={night.repairSpend} source={text.repairSource} at={night.lastRepairAt} />
                    <CostLine label={text.quote} value={night.repairQuote} source={text.quoteSource} at={night.repairQuotedAt} />
                    <CostLine label={text.gdkp} value={night.gdkpPaid} source={text.gdkpSource} />
                    <CostLine label={text.loot} value={night.lootVendorValue} source={text.lootSource} />
                    <RaidNightItems items={night.loot} />
                    <CostLine label={text.coin} value={night.lootCoin} source={text.coinSource} at={night.lastLootCoinAt} />
                    <CostLine label={text.comparison} value={night.knownCostLessLoot} source={text.comparisonSource} />
                </Stack>
            </CardContent>
        </Card>
    );
};

const RaidNightReadings = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(raidNightCostText);
    const format = useMessageFormat();
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const [result] = RaidNightCostsInWorkspace.use({ workspaceId, timeZoneId });
    return (
        <QueryState {...result} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <Stack spacing={2}>
                <Typography variant='body2' color='text.secondary'>{format.fill(text.scope, { zone: timeZoneId })}</Typography>
                {result.data.map(night => <RaidNightCard key={`${night.characterId}:${night.date}`} night={night} />)}
            </Stack>
        </QueryState>
    );
};

export const RaidNightCostPanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const text = useTranslation(raidNightCostText);
    return (
        <Accordion slotProps={{ transition: { mountOnEnter: true, unmountOnExit: true } }}>
            <AccordionSummary id='raid-night-cost' aria-controls='raid-night-cost-details'>
                <Typography component='span' variant='h6'>{text.title}</Typography>
            </AccordionSummary>
            <AccordionDetails>
                {isDemo ? <Typography>{text.demo}</Typography> : <RaidNightReadings key={workspaceId.toString()} workspaceId={workspaceId} />}
            </AccordionDetails>
        </Accordion>
    );
};
