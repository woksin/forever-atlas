import { useTranslation } from '@cratis/arc.react';
import { Chip, Stack, Typography } from '@mui/material';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GuildPointKind } from './GuildPointKind';
import type { GuildPointEntry } from './Listing/GuildPointEntry';
import { guildPointsText } from './guildPointsText';

export const pointKinds = [GuildPointKind.dkp, GuildPointKind.epgp, GuildPointKind.priority] as const;
export const pointKindKey = {
    [GuildPointKind.dkp]: 'dkp',
    [GuildPointKind.epgp]: 'epgp',
    [GuildPointKind.priority]: 'priority',
} as const;

export const guildPointEntryKey = ({ balance, typedAt }: GuildPointEntry): string =>
    JSON.stringify([balance.ownerId.toString(), balance.guild.toString(), balance.kind, balance.value, typedAt]);

export const guildPointsExpired = (entry: GuildPointEntry, now: Date) =>
    now.getTime() - new Date(entry.typedAt).getTime() >= 14 * 86_400_000;

export const GuildPointLine = ({ entry, now }: { entry: GuildPointEntry; now: Date }) => {
    const text = useTranslation(guildPointsText);
    const format = useMessageFormat();
    const { balance, typedAt } = entry;
    const value = new Intl.NumberFormat(format.locale, { maximumFractionDigits: 4 }).format(Number(balance.value));
    return <Stack direction='row' gap={1} alignItems='center' flexWrap='wrap'>
        <Typography variant='body2'>{format.parts(text.balance, {
            guild: balance.guild.toString(), kind: text.kinds[pointKindKey[balance.kind]], value,
            age: <time dateTime={new Date(typedAt).toISOString()} title={format.instant(typedAt)}>{formatRelative(typedAt, now, format.locale)}</time>,
        })}</Typography>
        {guildPointsExpired(entry, now) && <Chip size='small' label={text.expired} />}
    </Stack>;
};
