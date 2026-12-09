// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { defineTranslations } from '@cratis/arc/localization';
import { Guid } from '@cratis/fundamentals';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharacterObserverErrors, ObserverErrorsForWorkspace } from './ObserverErrors';
import '../Coverage.css';

const observerText = defineTranslations('en', {
    title: 'Addon observer errors',
    note: 'Recorded failures can explain missing or older captures. A failure does not prove that a later capture failed. No raw error text is saved.',
    empty: 'No observer errors imported. An older export or a failure before character identification may not include this ledger.',
    lua: 'Observer raised a Lua error',
    restricted: 'Restricted client value',
    interval: '{count} · first: {first} · last: {last} · addon: {addon} · client build: {client}',
    unknown: 'unknown',
    missing: 'Atlas recorded an error in the {observer} observer. That error may explain why this section is missing. Update the addon, repeat the capture step, then log out and import again.',
    stale: 'Atlas recorded a more recent error in the {observer} observer. Update the addon, repeat the capture step, then log out and import again.',
}, {
    nb: {
        title: 'Feil i addonobservatører',
        note: 'Registrerte feil kan forklare manglende eller eldre data. En feil bekrefter ikke at en senere innsamling mislyktes. Rå feilmeldinger lagres ikke.',
        empty: 'Ingen observatørfeil er importert. Eldre eksporter og feil før karakteren ble identifisert kan mangle denne oversikten.',
        lua: 'Observatøren utløste en Lua-feil',
        restricted: 'Beskyttet klientverdi',
        interval: '{count} · første: {first} · siste: {last} · addon: {addon} · klientbygg: {client}',
        unknown: 'ukjent',
        missing: 'Atlas registrerte en feil i observatøren {observer}. Feilen kan forklare hvorfor denne delen mangler. Oppdater addonet, gjenta innsamlingstrinnet, logg ut og importer på nytt.',
        stale: 'Atlas registrerte en nyere feil i observatøren {observer}. Oppdater addonet, gjenta innsamlingstrinnet, logg ut og importer på nytt.',
    },
});

const observerForSection: Record<string, string> = { currency: 'money', questHistory: 'quests', wellRested: 'legacyPoints' };

export const ObserverGapHint = ({ ledger, section, observedAt }: {
    ledger?: CharacterObserverErrors; section: string; observedAt?: Date | string;
}) => {
    const text = useTranslation(observerText);
    const format = useMessageFormat();
    const observer = observerForSection[section] ?? section;
    const failure = ledger?.snapshot.rows.find(row => row.observer === observer);
    if (!failure || (observedAt && new Date(failure.lastAt).getTime() <= new Date(observedAt).getTime())) return null;
    return <small className='coverage-hint'>
        {format.fill(observedAt ? text.stale : text.missing, { observer })}
    </small>;
};

export const useObserverErrors = (workspace?: Guid) =>
    ObserverErrorsForWorkspace.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined)[0];

export const ObserverErrorLedger = ({ result, characters, showEmpty = true }: {
    result: ReturnType<typeof useObserverErrors>; characters: CharacterDirectoryEntry[]; showEmpty?: boolean;
}) => {
    const text = useTranslation(observerText);
    const format = useMessageFormat();
    const names = new Map(characters.map(character => [character.id.toString(), character.name.toString()]));
    const rows = (result.data ?? []).filter(row => names.has(row.id.toString()));
    if (!showEmpty && rows.length === 0 && result.isSuccess) return null;
    return (
        <section className='coverage-section'>
            <h2 className='coverage-section__heading'>{text.title}</h2>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.empty}>
                <p className='coverage-section__note'>{text.note}</p>
                {rows.map(row => <div key={row.id.toString()}>
                    <h3 className='coverage-section__subheading'>{names.get(row.id.toString())}</h3>
                    <ul className='coverage-list'>
                        {row.snapshot.rows.map(failure => <li key={failure.observer}>
                            <span className='coverage-list__item'>
                                {failure.observer}: {failure.message === 'Restricted client value' ? text.restricted : text.lua}
                                {' · '}{format.fill(text.interval, { count: failure.count, first: format.dateTime(failure.firstAt),
                                    last: format.dateTime(failure.lastAt), addon: failure.addonVersion ?? text.unknown, client: failure.clientBuild ?? text.unknown })}
                            </span>
                        </li>)}
                    </ul>
                </div>)}
            </QueryState>
        </section>
    );
};

export const ObserverErrorsInInbox = () => {
    const { selected } = useSelectedWorkspace();
    const workspace = selected && !selected.isDemo ? selected.id : undefined;
    const [characters] = CharactersInWorkspace.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const result = useObserverErrors(workspace);
    return workspace ? <ObserverErrorLedger result={result} characters={characters.data ?? []} showEmpty={false} /> : null;
};
