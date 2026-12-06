import { useState, type ChangeEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Paper, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../useCommandRunner';
import { authoredRouteText } from '../authoredRouteText';
import { ImportFarmRouteFile } from '../ImportingFile/ImportingFile';
import { RouteDefinitionDetails, type RouteDefinition } from '../ListingAuthored/RouteDefinitionDetails';
import { PreviewFarmRouteFile } from './PreviewingFile';

export const FarmRouteFilePanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(authoredRouteText);
    const [preview, , clearPreview] = PreviewFarmRouteFile.use();
    const [importRoute, , clearImport] = ImportFarmRouteFile.use();
    const [review, setReview] = useState<{ content: string; definition: RouteDefinition; routeId: Guid; versionId: Guid }>();
    const [fileFailure, setFileFailure] = useState(false);
    const [imported, setImported] = useState(false);
    const [reading, setReading] = useState(false);
    const runner = useCommandRunner();
    const busy = reading || runner.busy;

    const readFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;
        setReview(undefined);
        setImported(false);
        runner.clear();
        setFileFailure(false);
        if (file.size > 64 * 1024) {
            setFileFailure(true);
            return;
        }
        setReading(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            preview.content = content;
            await runner.run(async () => {
                const outcome = await preview.execute();
                if (outcome.isSuccess && outcome.response) {
                    setReview({ content, definition: outcome.response, routeId: Guid.create(), versionId: Guid.create() });
                } else if (outcome.isSuccess) {
                    setFileFailure(true);
                }
                return outcome;
            }, text.fileFailed);
        } catch {
            setFileFailure(true);
        } finally {
            clearPreview();
            setReading(false);
        }
    };

    const confirmImport = async () => {
        if (!review || busy) return;
        importRoute.workspaceId = workspaceId;
        importRoute.routeId = review.routeId;
        importRoute.versionId = review.versionId;
        importRoute.content = review.content;
        try {
            if (await runner.run(() => importRoute.execute())) {
                setReview(undefined);
                setImported(true);
            }
        } finally {
            clearImport();
        }
    };

    return <Stack spacing={1} sx={{ alignItems: 'flex-start' }}>
        <Typography component='label' variant='body2'>
            {text.file}<br />
            <input type='file' accept='.json,application/json' disabled={busy} onChange={event => { void readFile(event); }} />
        </Typography>
        {fileFailure && <Alert severity='error'>{text.fileFailed}</Alert>}
        {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        {imported && <Alert severity='success'>{text.imported}</Alert>}
        {review && <Paper variant='outlined' sx={{ p: 2, width: '100%' }}>
            <Typography component='h3' variant='subtitle1'>{text.review}</Typography>
            <RouteDefinitionDetails definition={review.definition} />
            <Stack direction='row' spacing={1} sx={{ mt: 2 }}>
                <Button variant='contained' disabled={busy} onClick={() => { void confirmImport(); }}>{text.importFile}</Button>
                <Button disabled={busy} onClick={() => { setReview(undefined); runner.clear(); }}>{text.cancel}</Button>
            </Stack>
        </Paper>}
    </Stack>;
};
