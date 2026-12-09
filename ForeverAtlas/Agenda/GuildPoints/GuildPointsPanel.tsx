import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import '../../Design/LabeledField.css';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { QueryState } from '../../Design/QueryState';
import { GuildPointKind } from './GuildPointKind';
import { GuildPointLine, guildPointEntryKey, pointKindKey, pointKinds } from './GuildPointLine';
import { GuildPointsHistory } from './Listing/Listing';
import { RecordGuildPoints } from './Recording/Recording';
import { guildPointsText } from './guildPointsText';
import { GuildPointsFormViewModel } from './GuildPointsFormViewModel';
import '../agenda.css';

const GuildPointsForm = withViewModel<GuildPointsFormViewModel, { workspaceId: Guid; characterId: Guid }>(GuildPointsFormViewModel, ({ viewModel: runner, props: { workspaceId, characterId } }) => {
    const text = useTranslation(guildPointsText);
    const [command] = RecordGuildPoints.use();
    const [guild, setGuild] = useState('');
    const [kind, setKind] = useState(GuildPointKind.dkp);
    const fieldId = useId();
    const [amount, setAmount] = useState<number | null>(null);
    const value = amount ?? Number.NaN;
    const validAmount = amount !== null && /^-?\d+(?:\.\d{1,4})?$/.test(String(value)) && Math.abs(value) <= 1_000_000_000;
    const valid = !!guild.trim() && validAmount;
    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        command.workspaceId = workspaceId;
        command.ownerId = characterId;
        command.balance = { ownerId: characterId, guild: guild.trim(), kind, value };
        if (await runner.record(command, text.failed)) setAmount(null);
    };

    return <form onSubmit={event => void save(event)} className='agenda-stack atlas-no-print'>
        <div className='agenda-fields'>
            <LabeledTextInput required label={text.guild} value={guild} disabled={runner.busy} maxLength={96} onChange={setGuild} />
            <LabeledDropdown label={text.kind} value={kind} disabled={runner.busy}
                onChange={next => setKind(pointKinds.find(option => option === next) ?? GuildPointKind.dkp)}
                options={pointKinds.map(option => ({ value: option, label: text.kinds[pointKindKey[option]] }))} />
            <div className='labeled-field'>
                <label htmlFor={`${fieldId}-value`}>{text.value}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                <NumberInput id={`${fieldId}-value`} required value={amount} disabled={runner.busy} onChange={setAmount}
                    maximumFractionDigits={20} useGrouping={false} invalid={amount !== null && !validAmount} />
            </div>
        </div>
        {runner.errors.length > 0 && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
        <Button variant='outline' type='submit' className='agenda-start' disabled={!valid || runner.busy}>{text.save}</Button>
    </form>;
});

export const GuildPointsPanel = ({ workspaceId, characterId, canRecord }: { workspaceId: Guid; characterId: Guid; canRecord: boolean }) => {
    const text = useTranslation(guildPointsText);
    const [result] = GuildPointsHistory.use({ workspaceId, characterId });
    return <section className='agenda-stack'>
        <h2 className='agenda-heading'>{text.history}</h2>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.help}</p>
        {canRecord && <GuildPointsForm workspaceId={workspaceId} characterId={characterId} />}
        <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={text.empty}>
            {result.data.map(entry => <GuildPointLine key={guildPointEntryKey(entry)} entry={entry} />)}
        </QueryState>
    </section>;
};
