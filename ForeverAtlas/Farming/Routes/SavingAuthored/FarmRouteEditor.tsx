import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Checkbox, FormControlLabel, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../useCommandRunner';
import { authoredRouteText } from '../authoredRouteText';
import type { RouteDefinition } from '../ListingAuthored/RouteDefinitionDetails';
import { SaveFarmRouteVersion } from './SavingAuthored';

const requiredFields = ['name', 'gameBuild', 'start', 'end'] as const;
const optionalFields = ['gear', 'spec', 'professions', 'prerequisites', 'riskNotes'] as const;
const listFields = ['zones', 'waypoints'] as const;
const integerFields = ['requiredLevel', 'lockoutCap', 'estimatedMinutes'] as const;
const allFields = [...requiredFields, ...listFields, ...optionalFields, ...integerFields] as const;
const candidateFields = ['source', 'measuredOn', 'copperPerHour', 'conditions'] as const;
const maximum = { name: 80, gameBuild: 80, start: 160, end: 160, zones: 1620, waypoints: 8050, gear: 240, spec: 160,
    professions: 240, prerequisites: 500, riskNotes: 500, requiredLevel: 3, lockoutCap: 4, estimatedMinutes: 5,
    source: 240, measuredOn: 10, copperPerHour: 16, conditions: 500 } as const;
const lines = (value: string) => value.split('\n').map(line => line.trim()).filter(Boolean);
const optional = (value: string) => value.trim() || undefined;
const whole = (value: string) => value ? /^\d+$/.test(value) && Number.isSafeInteger(Number(value)) ? Number(value) : NaN : undefined;

interface Props {
    workspaceId: Guid;
    draft?: { routeId: Guid; currentVersionId?: Guid; definition: RouteDefinition };
    onClose: () => void;
}

export const FarmRouteEditor = ({ workspaceId, draft, onClose }: Props) => {
    const text = useTranslation(authoredRouteText);
    const [command, , clear] = SaveFarmRouteVersion.use();
    const runner = useCommandRunner();
    const [routeId] = useState(() => draft?.routeId ?? Guid.create());
    const [values, setValues] = useState(() => Object.fromEntries(allFields.map(key => {
        const value = draft?.definition[key];
        return [key, Array.isArray(value) ? value.join('\n') : String(value ?? '')];
    })) as Record<typeof allFields[number], string>);
    const [candidateValues, setCandidateValues] = useState(() => Object.fromEntries(candidateFields.map(key =>
        [key, String(draft?.definition.candidate?.[key] ?? '')])) as Record<typeof candidateFields[number], string>);
    const [candidate, setCandidate] = useState(Boolean(draft?.definition.candidate));
    const [invalid, setInvalid] = useState(false);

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
        command.workspaceId = workspaceId;
        command.routeId = routeId;
        command.versionId = Guid.create();
        command.expectedCurrentVersionId = draft?.currentVersionId;
        command.definition = {
            name: values.name.trim(), gameBuild: values.gameBuild.trim(), start: values.start.trim(), end: values.end.trim(), zones, waypoints,
            requiredLevel: whole(values.requiredLevel), gear: optional(values.gear), spec: optional(values.spec), professions: optional(values.professions),
            prerequisites: optional(values.prerequisites), lockoutCap: whole(values.lockoutCap), estimatedMinutes: whole(values.estimatedMinutes),
            riskNotes: optional(values.riskNotes), candidate: candidate ? { source: candidateValues.source.trim(), measuredOn: candidateValues.measuredOn,
                copperPerHour: whole(candidateValues.copperPerHour), conditions: optional(candidateValues.conditions) } : undefined,
        };
        try {
            if (await runner.run(() => command.execute())) onClose();
        } finally {
            clear();
        }
    };

    return <Box component='form' onSubmit={event => { void submit(event); }}>
        <Stack spacing={2}>
            <Typography variant='subtitle1'>{draft ? text.edit : text.create}</Typography>
            <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))' } }}>
                {allFields.map(key => <TextField key={key} label={text[key]} autoFocus={key === 'name'} size='small' value={values[key]} disabled={runner.busy}
                    required={requiredFields.some(field => field === key)} multiline={key === 'zones' || key === 'waypoints' || key === 'riskNotes' || key === 'prerequisites'}
                    slotProps={{ htmlInput: { maxLength: maximum[key], inputMode: integerFields.some(field => field === key) ? 'numeric' : 'text' } }}
                    onChange={event => setValues(previous => ({ ...previous, [key]: event.target.value }))} />)}
            </Box>
            <FormControlLabel label={text.candidate} control={<Checkbox checked={candidate} disabled={runner.busy}
                onChange={event => setCandidate(event.target.checked)} />} />
            {candidate && candidateFields.map(key => <TextField key={key} label={key === 'source' ? text.candidateSource : key === 'measuredOn'
                ? text.candidateDate : key === 'copperPerHour' ? text.candidateCopper : text.candidateConditions}
                size='small' value={candidateValues[key]} required={key === 'source' || key === 'measuredOn'}
                type={key === 'measuredOn' ? 'date' : 'text'} disabled={runner.busy}
                slotProps={{ inputLabel: key === 'measuredOn' ? { shrink: true } : undefined,
                    htmlInput: { maxLength: maximum[key], inputMode: key === 'copperPerHour' ? 'numeric' : undefined } }}
                onChange={event => setCandidateValues(previous => ({ ...previous, [key]: event.target.value }))} />)}
            {invalid && <Alert severity='error'>{text.invalid}</Alert>}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            <Stack direction='row' spacing={1}>
                <Button type='submit' variant='contained' disabled={runner.busy}>{text.save}</Button>
                <Button type='button' disabled={runner.busy} onClick={onClose}>{text.cancel}</Button>
            </Stack>
        </Stack>
    </Box>;
};
