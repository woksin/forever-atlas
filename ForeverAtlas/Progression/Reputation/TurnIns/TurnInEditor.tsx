import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button, Checkbox, TextInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { formatInstant, RunError, useRunner } from '../../progressionShared';
import { CommandRunViewModel } from '../../CommandRunViewModel';
import type { TurnInRecipe } from './TurnInRecipe';
import { TurnInSamplesForFaction } from './Planning/TurnInSamples';
import { SaveReputationTurnIn } from './Saving/Saving';
import { turnInText } from './turnInText';
import '../Reputation.css';

type Props = { workspaceId: Guid; characterId: Guid; factionId: number; recipe?: TurnInRecipe; close: () => void };
const positiveInteger = (value: string, max: number) => /^\d+$/.test(value) && Number(value) > 0 && Number(value) <= max;

export const TurnInEditor = withViewModel<CommandRunViewModel, Props>(CommandRunViewModel, ({ viewModel, props: { workspaceId, characterId, factionId, recipe, close } }) => {
    const text = useTranslation(turnInText);
    const id = useId();
    const [command] = SaveReputationTurnIn.use();
    const { busy, error, run } = useRunner(viewModel, close);
    const [itemKind, setItemKind] = useState(recipe?.itemName ? 'name' : 'id');
    const [item, setItem] = useState(recipe?.itemName ?? (recipe?.itemId != null ? String(recipe.itemId) : ''));
    const [count, setCount] = useState(String(recipe?.itemsPerHandIn ?? 1));
    const [method, setMethod] = useState(recipe?.observation ? 'learned' : 'typed');
    const [gain, setGain] = useState(recipe ? String(recipe.reputationPerHandIn) : '');
    const [sampleId, setSampleId] = useState<string>();
    const validItem = itemKind === 'id' ? positiveInteger(item, 2147483647) : item.trim().length > 0 && item.length <= 120;
    const validMethod = method === 'typed' ? positiveInteger(gain, 100000) : sampleId != null;
    const canSave = !busy && validItem && validMethod && positiveInteger(count, 100000);

    return (
        <form className='reputation-stack reputation-stack--small' onSubmit={event => {
            event.preventDefault();
            if (!canSave) return;
            command.workspaceId = workspaceId as never;
            command.characterId = characterId as never;
            command.factionId = factionId;
            command.itemId = itemKind === 'id' ? Number(item) : null as never;
            command.itemName = itemKind === 'name' ? item : null as never;
            command.itemsPerHandIn = Number(count);
            command.typedReputation = method === 'typed' ? Number(gain) : null as never;
            command.confirmedSampleId = (method === 'learned' ? sampleId : null) as never;
            void run(command);
        }}>
            <RunError error={error} />
            <div className='reputation-row reputation-row--start'>
                <div className='reputation-field'>
                    <label id={`${id}-kind-label`} htmlFor={`${id}-kind`}>{text.itemKind}</label>
                    <Dropdown id={`${id}-kind`} aria-labelledby={`${id}-kind-label`} value={itemKind} onChange={next => { setItemKind(next ?? 'id'); setItem(''); }}
                        options={[{ value: 'id', label: text.itemId }, { value: 'name', label: text.itemName }]} />
                </div>
                <div className='reputation-field'>
                    <label htmlFor={`${id}-item`}>{itemKind === 'id' ? text.itemId : text.itemName}</label>
                    <TextInput id={`${id}-item`} value={item} required maxLength={itemKind === 'id' ? 10 : 120} inputMode={itemKind === 'id' ? 'numeric' : 'text'} onChange={setItem} />
                </div>
                <div className='reputation-field'>
                    <label htmlFor={`${id}-count`}>{text.count}</label>
                    <TextInput id={`${id}-count`} value={count} required inputMode='numeric' maxLength={6} onChange={setCount} />
                </div>
                <div className='reputation-field'>
                    <label id={`${id}-method-label`} htmlFor={`${id}-method`}>{text.method}</label>
                    <Dropdown id={`${id}-method`} aria-labelledby={`${id}-method-label`} value={method} onChange={next => { setMethod(next ?? 'typed'); setSampleId(undefined); }}
                        options={[{ value: 'typed', label: text.typed }, { value: 'learned', label: text.learned }]} />
                </div>
                {method === 'typed' && <div className='reputation-field'>
                    <label htmlFor={`${id}-gain`}>{text.gain}</label>
                    <TextInput id={`${id}-gain`} value={gain} required inputMode='numeric' maxLength={6} onChange={setGain} />
                </div>}
            </div>
            {method === 'learned' && <ObservationPicker {...{ workspaceId, characterId, factionId }} onConfirm={setSampleId} />}
            <div className='reputation-row'>
                <Button size='small' variant='ghost' type='submit' disabled={!canSave}>{text.save}</Button>
                <Button size='small' variant='ghost' onClick={close} disabled={busy}>{text.cancel}</Button>
            </div>
        </form>
    );
});

const ObservationPicker = ({ workspaceId, characterId, factionId, onConfirm }: Omit<Props, 'recipe' | 'close'> & { onConfirm: (value?: string) => void }) => {
    const text = useTranslation(turnInText);
    const id = useId();
    const locale = useLocale()?.formatLocale;
    const [result] = TurnInSamplesForFaction.use({ workspaceId, characterId, factionId });
    const [sampleKey, setSampleKey] = useState('');
    const [confirmed, setConfirmed] = useState(false);
    const samples = result.data ?? [];
    const sample = samples.find(row => row.id === sampleKey);
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {samples.length === 0 ? <p className='reputation-body'>{text.noSamples}</p> : (
                <div className='reputation-stack reputation-stack--small reputation-row--column'>
                    <div className='reputation-field'>
                        <label id={`${id}-sample-label`} htmlFor={`${id}-sample`}>{text.choose}</label>
                        <Dropdown id={`${id}-sample`} aria-labelledby={`${id}-sample-label`} value={sample ? sampleKey : ''}
                            onChange={next => { setSampleKey(next ?? ''); setConfirmed(false); onConfirm(); }}
                            options={[{ value: '', label: text.choosePair }, ...samples.map(({ id: sampleId, observation, gain }) => ({ value: sampleId, label: fillTemplate(text.observations, {
                                before: formatInstant(observation.before, undefined, locale), after: formatInstant(observation.after, undefined, locale), gain,
                            }) }))]} />
                    </div>
                    <Checkbox label={text.confirm} disabled={!sample} checked={!!sample && confirmed}
                        onChange={checked => { setConfirmed(checked); onConfirm(checked ? sample?.id : undefined); }} />
                </div>
            )}
        </QueryState>
    );
};
