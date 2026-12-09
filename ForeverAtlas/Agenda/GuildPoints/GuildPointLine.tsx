import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GuildPointKind } from './GuildPointKind';
import { GuildPointAgeStatus } from './Listing/GuildPointAgeStatus';
import type { GuildPointRow } from './Listing/Listing';
import { guildPointsText } from './guildPointsText';
import '../agenda.css';

export const pointKinds = [GuildPointKind.dkp, GuildPointKind.epgp, GuildPointKind.priority] as const;
export const pointKindKey = {
    [GuildPointKind.dkp]: 'dkp',
    [GuildPointKind.epgp]: 'epgp',
    [GuildPointKind.priority]: 'priority',
} as const;

export const guildPointEntryKey = ({ balance, typedAt }: GuildPointRow): string =>
    JSON.stringify([balance.ownerId.toString(), balance.guild.toString(), balance.kind, balance.value, typedAt]);

export const GuildPointLine = ({ entry }: { entry: GuildPointRow }) => {
    const text = useTranslation(guildPointsText);
    const format = useMessageFormat();
    const { balance, typedAt, evaluatedAt, status } = entry;
    const value = new Intl.NumberFormat(format.locale, { maximumFractionDigits: 4 }).format(Number(balance.value));
    const date = format.instant(typedAt);
    const age = status === GuildPointAgeStatus.futureDated ? date : formatRelative(typedAt, new Date(evaluatedAt), format.locale);
    const statusLabel = {
        [GuildPointAgeStatus.current]: null,
        [GuildPointAgeStatus.expired]: text.expired,
        [GuildPointAgeStatus.futureDated]: text.futureDated,
    }[status];
    return <div className='agenda-inline'>
        <p className='agenda-text agenda-text--small'>{format.parts(text.balance, {
            guild: balance.guild.toString(), kind: text.kinds[pointKindKey[balance.kind]], value,
            age: <time dateTime={new Date(typedAt).toISOString()} title={date}>{age}</time>,
        })}</p>
        {statusLabel && <Tag severity='secondary' value={statusLabel} />}
    </div>;
};
