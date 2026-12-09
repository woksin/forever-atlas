import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { GuildPointLine, guildPointEntryKey } from './GuildPointLine';
import { CurrentGuildPoints } from './Listing/Listing';
import { guildPointsText } from './guildPointsText';
import '../agenda.css';

export const GuildPointsSummary = ({ workspaceId, characters }: { workspaceId: Guid; characters: readonly { id: string; name: string }[] }) => {
    const text = useTranslation(guildPointsText);
    const [result] = CurrentGuildPoints.use({ workspaceId });
    const names = new Map(characters.map(character => [character.id, character.name]));
    const rows = result.data.filter(entry => names.has(entry.balance.ownerId.toString()));
    if (!result.isSuccess || rows.length === 0) return null;

    return <section className='agenda-stack agenda-stack--tight'>
        <h2 className='agenda-heading'>{text.title}</h2>
        {rows.map(entry => {
            const id = entry.balance.ownerId.toString();
            return <div key={guildPointEntryKey(entry)} className='agenda-inline'>
                <AtlasLink to={`/characters/${id}`}>{names.get(id)}</AtlasLink>
                <GuildPointLine entry={entry} />
            </div>;
        })}
    </section>;
};
