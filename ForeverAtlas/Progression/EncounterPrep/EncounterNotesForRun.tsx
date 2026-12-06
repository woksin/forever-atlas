import { Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { EncounterPrepNoteRow } from './Listing/Listing';
import { encounterPrepText } from './encounterPrepText';

const identity = (value: string) => value.trim().toUpperCase();

export const EncounterNotesForRun = ({ rows, instance, build }: {
    rows: readonly EncounterPrepNoteRow[]; instance: string; build?: string;
}) => {
    const text = useTranslation(encounterPrepText);
    const buildKey = identity(build ?? '');
    const instanceKey = identity(instance);
    const known = !!buildKey && buildKey !== 'UNKNOWN';
    const matches = rows.filter(({ note: { key } }) => identity(key.instance) === instanceKey &&
        (!known || identity(key.build) === buildKey));
    return <Stack component='section' spacing={0.5}>
        <Typography component='h4' variant='subtitle2'>{text.title}</Typography>
        {!matches.length && <Typography variant='body2' color='text.secondary'>{text.noMatch}</Typography>}
        {!known && !!matches.length && <Typography variant='caption' color='text.secondary'>{text.unknownBuild}</Typography>}
        {matches.map(({ id, note }) => <div key={id}>
            <Typography variant='body2' fontWeight={600}>{fillTemplate(text.heading, { ...note.key })}</Typography>
            <Typography variant='body2' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{note.text}</Typography>
        </div>)}
    </Stack>;
};
