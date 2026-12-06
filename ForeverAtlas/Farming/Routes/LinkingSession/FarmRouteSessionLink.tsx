import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { FarmSessionView } from '../../Sessions/Journal/Journal';
import type { CharacterNames } from '../../useCharacterNames';
import { useCommandRunner } from '../../useCommandRunner';
import { authoredRouteText } from '../authoredRouteText';
import type { AuthoredRoute } from '../ListingAuthored/RouteDefinitionDetails';
import { LinkFarmSessionToRoute } from './LinkingSession';

interface Props {
    workspaceId: Guid;
    session: FarmSessionView;
    routes: readonly AuthoredRoute[];
    onDone: () => void;
}

const SessionLinkForm = ({ workspaceId, session, routes, onDone }: Props) => {
    const text = useTranslation(authoredRouteText);
    const format = useMessageFormat();
    const runner = useCommandRunner();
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
        try {
            if (await runner.run(() => command.execute())) onDone();
        } finally {
            clear();
        }
    };

    return <Box component='form' onSubmit={event => { void save(event); }}>
        <Stack spacing={1}>
            <TextField select size='small' label={text.version} value={known ? selected : ''} disabled={runner.busy}
                onChange={event => setSelected(event.target.value)}>
                <MenuItem value=''>{text.notLinked}</MenuItem>
                {versions.map(({ id, version, number }) => <MenuItem key={id} value={id}>
                    {version.definition.name} · {format.fill(text.versionLabel, { number, build: version.definition.gameBuild })}
                </MenuItem>)}
            </TextField>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            <Box><Button type='submit' variant='outlined' disabled={runner.busy || selected === current || (selected !== '' && !known)}>{text.link}</Button></Box>
        </Stack>
    </Box>;
};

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
    return <Stack spacing={1}>
        <Typography component='h3' variant='subtitle1'>{text.linkTitle}</Typography>
        {eligible.length === 0 ? <Typography variant='body2'>{text.noSessions}</Typography> : <>
            <TextField select size='small' label={text.session} value={session?.id.toString() ?? ''} onChange={event => setSessionId(event.target.value)}>
                {eligible.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>
                    {format.fill(text.sessionLabel, { character: characters.nameOf(row.characterId), started: format.instant(row.startedAt) })}
                </MenuItem>)}
            </TextField>
            {session && <SessionLinkForm key={`${session.id}:${session.authoredRouteVersionId ?? ''}`} workspaceId={workspaceId} session={session}
                routes={routes} onDone={() => setSessionId('')} />}
        </>}
    </Stack>;
};
