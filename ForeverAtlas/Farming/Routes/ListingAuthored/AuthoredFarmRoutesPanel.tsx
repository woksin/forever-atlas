import { useId, useState, type ComponentProps } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import type { FarmSessionView } from '../../Sessions/Journal/Journal';
import type { CharacterNames, CharacterOption } from '../../useCharacterNames';
import { authoredRouteText } from '../authoredRouteText';
import { FarmRouteSessionLink } from '../LinkingSession/FarmRouteSessionLink';
import { FarmRouteFilePanel } from '../PreviewingFile/FarmRouteFilePanel';
import { FarmRouteEditor } from '../SavingAuthored/FarmRouteEditor';
import { AuthoredRouteCard } from './AuthoredRouteCard';
import { AuthoredFarmRoutesInWorkspace } from './ListingAuthored';
import '../routes.css';

interface Props {
    workspaceId: Guid;
    sessions: readonly FarmSessionView[];
    characters: CharacterNames;
    xpCharacter?: CharacterOption;
}

type Draft = NonNullable<ComponentProps<typeof FarmRouteEditor>['draft']> & { versionId: Guid };

export const AuthoredFarmRoutesPanel = ({ workspaceId, sessions, characters, xpCharacter }: Props) => {
    const heading = useId();
    const text = useTranslation(authoredRouteText);
    const [result] = AuthoredFarmRoutesInWorkspace.use({ workspaceId });
    const [editor, setEditor] = useState<Draft | 'new'>();
    const routes = result.data[0]?.routes ?? [];
    const results = new Map((result.data[0]?.results ?? []).map(row => [row.versionId.toString(), row]));
    const close = () => setEditor(undefined);

    return <section aria-labelledby={heading} className='farm-routes__stack'>
        <h2 id={heading} className='farm-routes__title'>{text.title}</h2>
        <p className='farm-routes__body farm-routes__body--muted'>{text.intro}</p>
        <QueryState {...result} hasData={result.hasData}>
            {editor ? <Surface className='farm-routes__card'>
                <FarmRouteEditor key={editor === 'new' ? editor : editor.versionId.toString()} workspaceId={workspaceId}
                    draft={editor === 'new' ? undefined : editor} onClose={close} />
            </Surface> : <div className='farm-routes__start'>
                <Button onClick={() => setEditor('new')}>{text.create}</Button>
            </div>}
            <FarmRouteFilePanel workspaceId={workspaceId} />
            {!routes.length && <p className='farm-routes__body farm-routes__body--muted'>{text.empty}</p>}
            <FarmRouteSessionLink workspaceId={workspaceId} sessions={sessions} routes={routes} characters={characters} />
            {routes.map(route => <AuthoredRouteCard key={route.id.toString()} route={route} results={results} xpCharacter={xpCharacter}
                onEdit={version => setEditor({
                    routeId: route.id, versionId: version.id, currentVersionId: route.currentVersionId ?? undefined, definition: version.definition,
                })} />)}
        </QueryState>
    </section>;
};
