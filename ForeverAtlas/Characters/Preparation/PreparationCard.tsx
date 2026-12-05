import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Stack, Typography } from '@mui/material';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../Design/format';
import { Panel } from '../../Design/Planning';
import { RestockInWorkspace } from '../../Inventory/Restock/Shortfall/Shortfall';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { preparationText } from './preparationText';
import { PreparationForCharacter } from './PreparationQuery';
import type { ExportedActiveBuffs } from './BuffEvidence';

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
    const row = preparation.data;
    const selected = row?.workspaceId?.toString() === workspaceId.toString() && row?.id?.toString() === characterId.toString() ? row : undefined;
    const snapshot = selected?.activeBuffs ?? undefined;
    const log = selected?.personalWorldBuffs;
    const targets = restock.data.find(result => result.workspaceId.toString() === workspaceId.toString())?.characters
        .find(result => result.characterId.toString() === characterId.toString())?.lines ?? [];
    const number = new Intl.NumberFormat(format.locale);
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'short' });

    return (
        <Panel title={text.title}>
            <Stack spacing={0.5}>
                <Typography variant='subtitle2'>{text.active}</Typography>
                {snapshot ? <>
                    <Typography variant='body2' color='text.secondary'>{format.fill(text.observed, { age: formatRelative(snapshot.observedAt, undefined, format.locale) })}</Typography>
                    {snapshot.completeness !== SectionCompleteness.complete && <Typography variant='body2'>{text.partial}</Typography>}
                    {snapshot.completeness === SectionCompleteness.complete && snapshot.buffs.length === 0 && <Typography variant='body2'>{text.empty}</Typography>}
                    {snapshot.buffs.map((buff, index) => <Typography variant='body2' key={`${buff.spellId}:${index}`}>
                        {buff.remainingSeconds == null ? format.fill(text.untimed, { name: buff.name }) : format.fill(text.remaining, { name: buff.name, seconds: number.format(buff.remainingSeconds) })}
                    </Typography>)}
                </> : <Typography variant='body2'>{text.missing}</Typography>}
            </Stack>
            <Stack spacing={0.5}>
                <Typography variant='subtitle2'>{text.targets}</Typography>
                {targets.length === 0 && <Typography variant='body2'>{text.none}</Typography>}
                {targets.map(target => <Typography variant='body2' key={target.itemId}>
                    {format.fill(text.target, { name: target.itemName, stock: target.observedQuantity == null ? text.unknown : number.format(target.observedQuantity),
                        target: number.format(target.targetQuantity), buff: text[buffStatus(target.itemId, snapshot)] })}
                </Typography>)}
            </Stack>
            {log?.supported && <Stack spacing={0.5}>
                <Typography variant='subtitle2'>{text.history}</Typography>
                {log.rows.length === 0 && <Typography variant='body2'>{text.noGains}</Typography>}
                {log.rows.map(gain => <Typography variant='body2' key={gain.id}>
                    {format.fill(text.gain, { buff: gain.name, character: characterName, time: date.format(new Date(gain.at)), zone: gain.zone ?? text.unknownZone })}
                </Typography>)}
            </Stack>}
        </Panel>
    );
};
