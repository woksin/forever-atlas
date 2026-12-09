import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../Design/format';
import { Panel } from '../../Design/Planning';
import { RestockInWorkspace } from '../../Inventory/Restock/Shortfall/Shortfall';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { preparationText } from './preparationText';
import { PreparationForCharacter } from './Preparation';
import type { ExportedActiveBuffs } from './BuffEvidence';
import './PreparationCard.css';

// Classic consumables whose aura spell is explicitly known. Item names and spell names are not a reliable join.
const consumableAuras = new Map([
    [13452, 17538], // Elixir of the Mongoose
    [13453, 17537], // Elixir of Brute Force
    [13454, 17539], // Greater Arcane Elixir
    [13510, 17626], // Flask of the Titans
    [13511, 17627], // Flask of Distilled Wisdom
    [13512, 17628], // Flask of Supreme Power
    [13513, 17629], // Flask of Chromatic Resistance
]);

const buffStatus = (itemId: number, snapshot?: ExportedActiveBuffs) => {
    const spellId = consumableAuras.get(itemId);
    if (!spellId) return 'unmapped';
    if (snapshot?.buffs.some(buff => buff.spellId === spellId)) return 'activeAtSnapshot';
    return snapshot?.completeness === SectionCompleteness.complete ? 'absentAtSnapshot' : 'unknownAtSnapshot';
};

export const PreparationCard = ({ workspaceId, characterId, characterName }: { workspaceId: Guid; characterId: Guid; characterName: string }) => {
    const text = useTranslation(preparationText);
    const format = useMessageFormat();
    const [preparation] = PreparationForCharacter.use({ workspaceId, characterId });
    const [restock] = RestockInWorkspace.use({ workspaceId });
    const row = preparation.isReady && preparation.hasData ? preparation.data : undefined;
    const selected = row?.workspaceId?.toString() === workspaceId.toString() && row?.id?.toString() === characterId.toString() ? row : undefined;
    const snapshot = selected?.activeBuffs ?? undefined;
    const log = selected?.personalWorldBuffs;
    const targets = restock.data.find(result => result.workspaceId.toString() === workspaceId.toString())?.characters
        .find(result => result.characterId.toString() === characterId.toString())?.lines ?? [];
    const number = new Intl.NumberFormat(format.locale);
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'short' });

    return (
        <Panel title={text.title}>
            <div className='preparation-card__group'>
                <h6 className='preparation-card__heading'>{text.active}</h6>
                {snapshot ? <>
                    <p className='preparation-card__line preparation-card__line--secondary'>{format.fill(text.observed, { age: formatRelative(snapshot.observedAt, undefined, format.locale) })}</p>
                    {snapshot.completeness !== SectionCompleteness.complete && <p className='preparation-card__line'>{text.partial}</p>}
                    {snapshot.completeness === SectionCompleteness.complete && snapshot.buffs.length === 0 && <p className='preparation-card__line'>{text.empty}</p>}
                    {snapshot.buffs.map((buff, index) => <p className='preparation-card__line' key={`${buff.spellId}:${index}`}>
                        {buff.remainingSeconds == null ? format.fill(text.untimed, { name: buff.name }) : format.fill(text.remaining, { name: buff.name, seconds: number.format(buff.remainingSeconds) })}
                    </p>)}
                </> : <p className='preparation-card__line'>{text.missing}</p>}
            </div>
            <div className='preparation-card__group'>
                <h6 className='preparation-card__heading'>{text.targets}</h6>
                {targets.length === 0 && <p className='preparation-card__line'>{text.none}</p>}
                {targets.map(target => <p className='preparation-card__line' key={target.itemId}>
                    {format.fill(text.target, { name: target.itemName, stock: target.observedQuantity == null ? text.unknown : number.format(target.observedQuantity),
                        target: number.format(target.targetQuantity), buff: text[buffStatus(target.itemId, snapshot)] })}
                </p>)}
            </div>
            {log?.supported && <div className='preparation-card__group'>
                <h6 className='preparation-card__heading'>{text.history}</h6>
                {log.rows.length === 0 && <p className='preparation-card__line'>{text.noGains}</p>}
                {log.rows.map(gain => <p className='preparation-card__line' key={gain.id}>
                    {format.fill(text.gain, { buff: gain.name, character: characterName, time: date.format(new Date(gain.at)), zone: gain.zone ?? text.unknownZone })}
                </p>)}
            </div>}
        </Panel>
    );
};
