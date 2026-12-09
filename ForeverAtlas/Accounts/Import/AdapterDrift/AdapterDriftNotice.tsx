import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { defineTranslations } from '@cratis/arc/localization';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CheckAdapterLayout } from './Checking/Checking';
import { checkAdapterDrift } from './checkAdapterDrift';
import type { AdapterDriftFinding } from './Reporting/Reporting';
import './AdapterDriftNotice.css';

export const adapterDriftText = defineTranslations('en', {
    title: '{adapter}: SavedVariables layout changed',
    lastGood: 'Last good import: {when} ({age}).',
    never: 'No previous successful import is known.',
    kept: 'No rows from this file were imported. Earlier data was kept.',
    open: 'Review adapter compatibility',
    types: {
        missing: 'missing', table: 'table', string: 'string', integer: 'integer', number: 'number', boolean: 'boolean',
        supportedVersion: 'supported version', unsupportedVersion: 'unsupported version', differentShape: 'different shape',
        stringOrZero: 'string or zero', collectionMarker: 'collection marker',
        pinnedFormat: 'pinned format', tableRows: 'table rows', integerRows: 'integer rows', numberRows: 'number rows',
    },
}, {
    nb: {
        title: '{adapter}: Strukturen i SavedVariables er endret',
        lastGood: 'Siste vellykkede import: {when} ({age}).',
        never: 'Ingen tidligere vellykket import er registrert.',
        kept: 'Ingen rader fra denne filen ble importert. Tidligere data er beholdt.',
        open: 'Se adapterkompatibilitet',
        types: {
            missing: 'mangler', table: 'tabell', string: 'tekst', integer: 'heltall', number: 'tall', boolean: 'boolsk verdi',
            supportedVersion: 'støttet versjon', unsupportedVersion: 'versjon uten støtte', differentShape: 'annen struktur',
            stringOrZero: 'tekst eller null som tall', collectionMarker: 'samlingsmarkør',
            pinnedFormat: 'fastsatt format', tableRows: 'tabellrader', integerRows: 'rader med heltall', numberRows: 'rader med tall',
        },
    },
});

export const useAdapterDriftLabels = () => {
    const text = useTranslation(adapterDriftText);
    const { fill, dateTime, locale } = useMessageFormat();
    const type = (value: string) => text.types[value as keyof typeof text.types] ?? value;
    return {
        ...text,
        heading: (finding: AdapterDriftFinding) => fill(text.title, { adapter: finding.adapter }),
        differences: (finding: AdapterDriftFinding) => finding.differences.map(row => `${row.path}: ${type(row.expected)} → ${type(row.actual)}`),
        history: (finding: AdapterDriftFinding) => {
            if (!finding.lastGoodImport) return text.never;
            const minutes = Math.max(0, Math.floor((Date.now() - new Date(finding.lastGoodImport).getTime()) / 60000));
            const unit = minutes >= 1440 ? 'day' : minutes >= 60 ? 'hour' : 'minute';
            const amount = Math.floor(minutes / (unit === 'day' ? 1440 : unit === 'hour' ? 60 : 1));
            const age = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' }).format(-amount, unit);
            return fill(text.lastGood, { when: dateTime(finding.lastGoodImport), age });
        },
    };
};

export const AdapterDriftNotice = ({ finding }: { finding?: AdapterDriftFinding }) => {
    const labels = useAdapterDriftLabels();
    if (!finding) return null;
    return <div role='alert'>
        <Message severity='warn' live={false}>
            <div className='adapter-drift-notice'>
                <strong>{labels.heading(finding)}</strong>
                <ul>{labels.differences(finding).map((difference, index) => <li key={index}>{difference}</li>)}</ul>
                <p>{labels.history(finding)} {labels.kept}</p>
            </div>
        </Message>
    </div>;
};

/** Hook for importers outside the Accounts import flows; the Accounts panels run the same check from their view models. */
export const useAdapterDriftCheck = () => {
    const [command] = CheckAdapterLayout.use();
    const [finding, setFinding] = useState<AdapterDriftFinding>();
    return {
        finding,
        clear: () => setFinding(undefined),
        refuses: async (workspaceId: Guid | string, adapterId: string, files: string[], fileName?: string) => {
            setFinding(undefined);
            const drift = await checkAdapterDrift(command, workspaceId, adapterId, files, fileName);
            if (drift) setFinding(drift);
            return !!drift;
        },
    };
};
