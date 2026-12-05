import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Card, CardContent, Stack, Typography } from '@mui/material';
import { formatCopper } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { InstanceRecapsInWorkspace } from './RecapQuery';
import { recapText } from './recapText';

export const InstanceRecapPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = InstanceRecapsInWorkspace.use({ workspaceId });
    const text = useTranslation(recapText);
    const format = useMessageFormat();
    return (
        <QueryState {...result} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <Stack spacing={2}>
                <Typography variant='body2' color='text.secondary'>{text.evidence}</Typography>
                {result.data.map(({ run, characterId, characterName, observedDeaths, repairQuote }) => (
                    <Card key={`${characterId}:${run.id}`} component='article' variant='outlined'>
                        <CardContent>
                            <Typography component='h2' variant='h6'>{run.name ?? text.instance} · {characterName}</Typography>
                            <Typography>{text.entered}: {format.instant(run.enteredAt)}</Typography>
                            <Typography>{text.exited}: {run.exitedAt ? format.instant(run.exitedAt) : text.unknown}</Typography>
                            <Typography>{text.duration}: {run.exitedAt ? format.fill(text.seconds, {
                                seconds: (new Date(run.exitedAt).getTime() - new Date(run.enteredAt).getTime()) / 1000,
                            }) : text.unknown}</Typography>
                            <Typography>{text.deaths}: {observedDeaths == null ? text.unknown : format.number(observedDeaths)}</Typography>
                            <Typography>{text.repair}: {repairQuote ? format.fill(text.quote, {
                                cost: formatCopper(repairQuote.copper, format.locale), time: format.instant(repairQuote.observedAt),
                            }) : text.unknown}</Typography>
                            <Typography>{text.gold}: {run.goldCopper == null ? text.unknown : formatCopper(run.goldCopper, format.locale)}</Typography>
                            <Typography>{text.loot}: {run.loot.length ? run.loot.map(item => format.fill(text.item, { id: item.itemId, quantity: item.quantity })).join(', ') : text.unknown}</Typography>
                            <Typography>{text.encounters}: {run.encounters.length ? run.encounters.map(item => format.fill(text[item.phase], { name: item.name, time: format.instant(item.at) })).join('; ') : text.unknown}</Typography>
                        </CardContent>
                    </Card>
                ))}
            </Stack>
        </QueryState>
    );
};
