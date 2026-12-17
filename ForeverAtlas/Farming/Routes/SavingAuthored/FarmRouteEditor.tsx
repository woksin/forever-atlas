import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Checkbox, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { farmingText } from '../../farmingText';
import { authoredRouteText } from '../authoredRouteText';
import type { RouteDefinition } from '../ListingAuthored/RouteDefinitionDetails';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { FarmRouteEditorViewModel } from './FarmRouteEditorViewModel';
import { SaveFarmRouteVersion } from './SavingAuthored';
import '../routes.css';

const requiredFields = ['name', 'gameBuild', 'start', 'end'] as const;
const optionalFields = ['gear', 'spec', 'professions', 'prerequisites', 'riskNotes'] as const;
const listFields = ['zones', 'waypoints'] as const;
const integerFields = ['requiredLevel', 'lockoutCap', 'estimatedMinutes'] as const;
const creatureLevelFields = ['creatureLevelMin', 'creatureLevelMax'] as const;
const allFields = [...requiredFields, ...listFields, ...optionalFields, ...integerFields, ...creatureLevelFields] as const;
const candidateFields = ['source', 'measuredOn', 'copperPerHour', 'conditions'] as const;
const maximum = { name: 80, gameBuild: 80, start: 160, end: 160, zones: 1620, waypoints: 8050, gear: 240, spec: 160,
    professions: 240, prerequisites: 500, riskNotes: 500, requiredLevel: 3, lockoutCap: 4, estimatedMinutes: 5,
    creatureLevelMin: 3, creatureLevelMax: 3,
    source: 240, measuredOn: 10, copperPerHour: 16, conditions: 500 } as const;
const lines = (value: string) => value.split('\n').map(line => line.trim()).filter(Boolean);
const optional = (value: string) => value.trim() || undefined;
const whole = (value: string) => value ? /^\d+$/.test(value) && Number.isSafeInteger(Number(value)) ? Number(value) : NaN : undefined;

const creatureLevelRange = (lowest: string, highest: string) => {
    if (!lowest && !highest) return {};
    const minimum = whole(lowest) ?? NaN;
    const maximum = whole(highest) ?? NaN;
    if (!(minimum >= 1 && maximum <= 255) || minimum > maximum) return undefined;
    return { creatureLevelMin: minimum, creatureLevelMax: maximum };
};

/** A visible label tied to a Components text area, with the required marker hidden from assistive technology. */
const LabeledTextArea = ({ label, required, ...area }: { label: string; required?: boolean; value: string; disabled?: boolean; maxLength?: number;
    onChange: (value: string) => void }) => {
    const id = useId();
    return <div className='farm-routes__area'>
        <label htmlFor={id}>{label}{required && <span aria-hidden='true'> *</span>}</label>
        <TextArea {...area} id={id} required={required} rows={3} />
    </div>;
};

/** A visible label tied to a native date input; the value is ISO calendar date text. */
const LabeledDateInput = ({ label, value, disabled, onChange }: { label: string; value: string; disabled?: boolean; onChange: (value: string) => void }) => {
    const id = useId();
    return <div className='farm-routes__area'>
        <label htmlFor={id}>{label}<span aria-hidden='true'> *</span></label>
        <input id={id} type='date' required disabled={disabled} value={value} onChange={event => onChange(event.target.value)} />
    </div>;
};

interface Props {
    workspaceId: Guid;
    draft?: { routeId: Guid; currentVersionId?: Guid; definition: RouteDefinition };
    onClose: () => void;
}

export const FarmRouteEditor = withViewModel<FarmRouteEditorViewModel, Props>(FarmRouteEditorViewModel, ({ viewModel: runner, props: { workspaceId, draft, onClose } }) => {
    const text = useTranslation(authoredRouteText);
    const { common } = useTranslation(farmingText);
    const [command, , clear] = SaveFarmRouteVersion.use();
    const [routeId] = useState(() => draft?.routeId ?? Guid.create());
    const [values, setValues] = useState(() => Object.fromEntries(allFields.map(key => {
        const value = draft?.definition[key];
        return [key, Array.isArray(value) ? value.join('\n') : String(value ?? '')];
    })) as Record<typeof allFields[number], string>);
    const [candidateValues, setCandidateValues] = useState(() => Object.fromEntries(candidateFields.map(key =>
        [key, String(draft?.definition.candidate?.[key] ?? '')])) as Record<typeof candidateFields[number], string>);
    const [candidate, setCandidate] = useState(Boolean(draft?.definition.candidate));
    const [invalid, setInvalid] = useState(false);
    const [rangeInvalid, setRangeInvalid] = useState(false);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        const zones = lines(values.zones);
        const waypoints = lines(values.waypoints);
        if (!zones.length && !waypoints.length || integerFields.some(key => Number.isNaN(whole(values[key]))) ||
            candidate && Number.isNaN(whole(candidateValues.copperPerHour))) {
            setInvalid(true);
            return;
        }
        setInvalid(false);
        const range = creatureLevelRange(values.creatureLevelMin, values.creatureLevelMax);
        if (!range) {
            setRangeInvalid(true);
            return;
        }
        command.workspaceId = workspaceId;
        command.routeId = routeId.toString();
        command.versionId = Guid.create();
        command.expectedCurrentVersionId = draft?.currentVersionId;
        command.definition = {
            name: values.name.trim(), gameBuild: values.gameBuild.trim(), start: values.start.trim(), end: values.end.trim(), zones, waypoints,
            requiredLevel: whole(values.requiredLevel), gear: optional(values.gear), spec: optional(values.spec), professions: optional(values.professions),
            prerequisites: optional(values.prerequisites), lockoutCap: whole(values.lockoutCap), estimatedMinutes: whole(values.estimatedMinutes),
            riskNotes: optional(values.riskNotes), ...range,
            candidate: candidate ? { source: candidateValues.source.trim(), measuredOn: candidateValues.measuredOn,
                copperPerHour: whole(candidateValues.copperPerHour), conditions: optional(candidateValues.conditions) } : undefined,
        };
        if (await runner.save(command, clear, common.saveFailed)) onClose();
    };

    return <form onSubmit={event => { void submit(event); }}>
        <div className='farm-routes__stack'>
            <h6 className='farm-routes__subtitle'>{draft ? text.edit : text.create}</h6>
            <div className='farm-routes__fields'>
                {allFields.map(key => key === 'zones' || key === 'waypoints' || key === 'riskNotes' || key === 'prerequisites'
                    ? <LabeledTextArea key={key} label={text[key]} value={values[key]} disabled={runner.busy} maxLength={maximum[key]}
                        onChange={next => setValues(previous => ({ ...previous, [key]: next }))} />
                    : <LabeledTextInput key={key} label={text[key]} autoFocus={key === 'name'} value={values[key]} disabled={runner.busy}
                        required={requiredFields.some(field => field === key)} maxLength={maximum[key]}
                        inputMode={[...integerFields, ...creatureLevelFields].some(field => field === key) ? 'numeric' : 'text'}
                        help={key === 'creatureLevelMin' && !rangeInvalid ? text.creatureLevelRangeHelp : undefined}
                        error={key === 'creatureLevelMin' && rangeInvalid ? text.creatureLevelRangeHelp : undefined}
                        invalid={key === 'creatureLevelMax' && rangeInvalid}
                        onChange={next => {
                            if (creatureLevelFields.some(field => field === key)) setRangeInvalid(false);
                            setValues(previous => ({ ...previous, [key]: next }));
                        }} />)}
            </div>
            <Checkbox label={text.candidate} checked={candidate} disabled={runner.busy} onChange={setCandidate} />
            {candidate && candidateFields.map(key => key === 'measuredOn'
                ? <LabeledDateInput key={key} label={text.candidateDate} value={candidateValues[key]} disabled={runner.busy}
                    onChange={next => setCandidateValues(previous => ({ ...previous, [key]: next }))} />
                : <LabeledTextInput key={key} label={key === 'source' ? text.candidateSource : key === 'copperPerHour' ? text.candidateCopper : text.candidateConditions}
                    value={candidateValues[key]} required={key === 'source'} disabled={runner.busy} maxLength={maximum[key]}
                    inputMode={key === 'copperPerHour' ? 'numeric' : undefined}
                    onChange={next => setCandidateValues(previous => ({ ...previous, [key]: next }))} />)}
            {invalid && <Message severity='error' text={text.invalid} />}
            {runner.error && <Message severity='error' text={runner.error} />}
            <div className='farm-routes__row'>
                <Button type='submit' disabled={runner.busy}>{text.save}</Button>
                <Button type='button' variant='ghost' disabled={runner.busy} onClick={onClose}>{text.cancel}</Button>
            </div>
        </div>
    </form>;
});
