import { useState, type ChangeEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { farmingText } from '../../farmingText';
import { authoredRouteText } from '../authoredRouteText';
import { ImportFarmRouteFile } from '../ImportingFile/ImportingFile';
import { RouteDefinitionDetails, type RouteDefinition } from '../ListingAuthored/RouteDefinitionDetails';
import { FarmRouteFilePanelViewModel } from './FarmRouteFilePanelViewModel';
import { PreviewFarmRouteFile } from './PreviewingFile';
import '../routes.css';

export const FarmRouteFilePanel = withViewModel<FarmRouteFilePanelViewModel, { workspaceId: Guid }>(FarmRouteFilePanelViewModel, ({ viewModel: runner, props: { workspaceId } }) => {
    const text = useTranslation(authoredRouteText);
    const { common } = useTranslation(farmingText);
    const [preview, , clearPreview] = PreviewFarmRouteFile.use();
    const [importRoute, , clearImport] = ImportFarmRouteFile.use();
    const [review, setReview] = useState<{ content: string; definition: RouteDefinition; routeId: Guid; versionId: Guid }>();
    const [fileFailure, setFileFailure] = useState(false);
    const [imported, setImported] = useState(false);
    const busy = runner.busy;

    const readFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;
        setReview(undefined);
        setImported(false);
        runner.clearError();
        setFileFailure(false);
        if (file.size > 64 * 1024) {
            setFileFailure(true);
            return;
        }
        runner.startReading();
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            const { succeeded, definition } = await runner.preview(preview, content, text.fileFailed);
            if (definition) setReview({ content, definition, routeId: Guid.create(), versionId: Guid.create() });
            else if (succeeded) setFileFailure(true);
        } catch {
            setFileFailure(true);
        } finally {
            clearPreview();
            runner.stopReading();
        }
    };

    const confirmImport = async () => {
        if (!review || busy) return;
        importRoute.workspaceId = workspaceId;
        importRoute.routeId = review.routeId.toString();
        importRoute.versionId = review.versionId;
        importRoute.content = review.content;
        if (await runner.importFile(importRoute, clearImport, common.saveFailed)) {
            setReview(undefined);
            setImported(true);
        }
    };

    return <div className='farm-routes__stack farm-routes__stack--tight farm-routes__stack--start'>
        <label className='farm-routes__body'>
            {text.file}<br />
            <input type='file' accept='.json,application/json' disabled={busy} onChange={event => { void readFile(event); }} />
        </label>
        {fileFailure && <Message severity='error' text={text.fileFailed} />}
        {runner.error && <Message severity='error' text={runner.error} />}
        {imported && <div role='alert'><Message severity='success' text={text.imported} live={false} /></div>}
        {review && <Surface className='farm-routes__card farm-routes__card--full'>
            <h3 className='farm-routes__subtitle'>{text.review}</h3>
            <RouteDefinitionDetails definition={review.definition} />
            <div className='farm-routes__row farm-routes__row--spaced'>
                <Button disabled={busy} onClick={() => { void confirmImport(); }}>{text.importFile}</Button>
                <Button variant='ghost' disabled={busy} onClick={() => { setReview(undefined); runner.clearError(); }}>{text.cancel}</Button>
            </div>
        </Surface>}
    </div>;
});
