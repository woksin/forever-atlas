import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { FarmSessionView } from '../../Sessions/Journal/Journal';
import type { CharacterNames } from '../../useCharacterNames';
import { farmingText } from '../../farmingText';
import { authoredRouteText } from '../authoredRouteText';
import type { AuthoredRoute } from '../ListingAuthored/RouteDefinitionDetails';
import { LinkFarmSessionToRoute } from './LinkingSession';
import { SessionLinkFormViewModel } from './SessionLinkFormViewModel';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import '../routes.css';

interface Props {
    workspaceId: Guid;
    session: FarmSessionView;
    routes: readonly AuthoredRoute[];
    onDone: () => void;
}

const SessionLinkForm = withViewModel<SessionLinkFormViewModel, Props>(SessionLinkFormViewModel, ({ viewModel: runner, props: { workspaceId, session, routes, onDone } }) => {
    const text = useTranslation(authoredRouteText);
    const { common } = useTranslation(farmingText);
    const format = useMessageFormat();
    const [command, , clear] = LinkFarmSessionToRoute.use();
    const current = session.authoredRouteVersionId?.toString() ?? '';
    const versions = routes.flatMap(route => route.versions.flatMap((version, index) => {
        const id = version.id.toString();
        return route.currentVersionId != null || current === id ? [{ version, id, number: index + 1 }] : [];
    }));
    const [selected, setSelected] = useState(current);
    const known = versions.some(version => version.id === selected);

    const save = async (event: FormEvent) => {
        event.preventDefault();
        command.workspaceId = workspaceId;
        command.sessionId = session.id;
        command.routeVersionId = selected === '' ? undefined : Guid.parse(selected);
        if (await runner.link(command, clear, common.saveFailed)) onDone();
    };

    return <form onSubmit={event => { void save(event); }}>
        <div className='farm-routes__stack farm-routes__stack--tight'>
            <LabeledDropdown label={text.version} value={known ? selected : ''} onChange={setSelected} disabled={runner.busy}
                options={[{ value: '', label: text.notLinked }, ...versions.map(({ id, version, number }) => ({
                    value: id, label: `${version.definition.name} · ${format.fill(text.versionLabel, { number, build: version.definition.gameBuild })}`,
                }))]} />
            {runner.error && <Message severity='error' text={runner.error} />}
            <div><Button type='submit' variant='outline' disabled={runner.busy || selected === current || (selected !== '' && !known)}>{text.link}</Button></div>
        </div>
    </form>;
});

export const FarmRouteSessionLink = ({ workspaceId, sessions, routes, characters }: Omit<Props, 'session' | 'onDone'> & {
    sessions: readonly FarmSessionView[];
    characters: CharacterNames;
}) => {
    const text = useTranslation(authoredRouteText);
    const format = useMessageFormat();
    const [sessionId, setSessionId] = useState('');
    const owners = new Set(characters.options.map(option => option.id));
    const eligible = sessions.filter(session => !session.isSample && session.characterId && owners.has(session.characterId.toString()));
    const session = eligible.find(row => row.id.toString() === sessionId);
    if (!routes.length) return null;
    return <div className='farm-routes__stack farm-routes__stack--tight'>
        <h3 className='farm-routes__subtitle'>{text.linkTitle}</h3>
        {eligible.length === 0 ? <p className='farm-routes__body'>{text.noSessions}</p> : <>
            <LabeledDropdown label={text.session} value={session?.id.toString() ?? ''} onChange={setSessionId}
                options={eligible.map(row => ({ value: row.id.toString(), label: format.fill(text.sessionLabel, { character: characters.nameOf(row.characterId), started: format.instant(row.startedAt) }) }))} />
            {session && <SessionLinkForm key={`${session.id}:${session.authoredRouteVersionId ?? ''}`} workspaceId={workspaceId} session={session}
                routes={routes} onDone={() => setSessionId('')} />}
        </>}
    </div>;
};
