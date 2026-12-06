import { useId, useState, type ComponentProps } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Paper, Stack, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import type { FarmSessionView } from '../../Sessions/Journal/Journal';
import type { CharacterNames } from '../../useCharacterNames';
import { authoredRouteText } from '../authoredRouteText';
import { FarmRouteSessionLink } from '../LinkingSession/FarmRouteSessionLink';
import { FarmRouteFilePanel } from '../PreviewingFile/FarmRouteFilePanel';
import { FarmRouteEditor } from '../SavingAuthored/FarmRouteEditor';
import { AuthoredRouteCard } from './AuthoredRouteCard';
import { AuthoredFarmRoutesInWorkspace } from './ListingAuthored';

interface Props {
    workspaceId: Guid;
    sessions: readonly FarmSessionView[];
    characters: CharacterNames;
}

type Draft = NonNullable<ComponentProps<typeof FarmRouteEditor>['draft']> & { versionId: Guid };

export const AuthoredFarmRoutesPanel = ({ workspaceId, sessions, characters }: Props) => {
    const heading = useId();
    const text = useTranslation(authoredRouteText);
    const [result] = AuthoredFarmRoutesInWorkspace.use({ workspaceId });
    const [editor, setEditor] = useState<Draft | 'new'>();
    const routes = result.data[0]?.routes ?? [];
    const results = new Map((result.data[0]?.results ?? []).map(row => [row.versionId.toString(), row]));
    const close = () => setEditor(undefined);

    return <Stack component='section' aria-labelledby={heading} spacing={2}>
        <Typography id={heading} component='h2' variant='h2'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <QueryState {...result}>
            {editor ? <Paper variant='outlined' sx={{ p: 2 }}>
                <FarmRouteEditor key={editor === 'new' ? editor : editor.versionId.toString()} workspaceId={workspaceId}
                    draft={editor === 'new' ? undefined : editor} onClose={close} />
            </Paper> : <Stack sx={{ alignItems: 'flex-start' }}>
                <Button variant='contained' onClick={() => setEditor('new')}>{text.create}</Button>
            </Stack>}
            <FarmRouteFilePanel workspaceId={workspaceId} />
            {!routes.length && <Typography color='text.secondary'>{text.empty}</Typography>}
            <FarmRouteSessionLink workspaceId={workspaceId} sessions={sessions} routes={routes} characters={characters} />
            {routes.map(route => <AuthoredRouteCard key={route.id.toString()} route={route} results={results} onEdit={version => setEditor({
                routeId: route.id, versionId: version.id, currentVersionId: route.currentVersionId ?? undefined, definition: version.definition,
            })} />)}
        </QueryState>
    </Stack>;
};
