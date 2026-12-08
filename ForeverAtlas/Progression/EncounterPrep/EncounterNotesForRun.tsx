import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { EncounterPrepNoteRow } from './Listing/Listing';
import { encounterPrepText } from './encounterPrepText';
import './EncounterPrep.css';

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
    return <section className='encounter-notes-run'>
        <h4 className='encounter-notes-run__title'>{text.title}</h4>
        {!matches.length && <p className='encounter-notes-run__text encounter-notes-run__muted'>{text.noMatch}</p>}
        {!known && !!matches.length && <span className='encounter-notes-run__caption'>{text.unknownBuild}</span>}
        {matches.map(({ id, note }) => <div key={id}>
            <p className='encounter-notes-run__text encounter-notes-run__heading'>{fillTemplate(text.heading, { ...note.key })}</p>
            <p className='encounter-notes-run__text encounter-notes-run__body'>{note.text}</p>
        </div>)}
    </section>;
};
