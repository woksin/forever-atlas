// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { Alert, Box, Paper, Typography } from '@mui/material';
import { type ICommandResult } from '@cratis/arc/commands';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { formatInstant } from '../../money';
import {
    PreviewAddonFarmSessions,
    type AddonFarmSessionPreview,
    type AddonFarmSessionPreviewRow,
} from '../PreviewingAddon/PreviewingAddon';
import { AddonSessionReview } from './AddonSessionReview';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ImportAddonFarmSession } from './ImportingAddon';

type Review = { fileName: string; content: string; preview: AddonFarmSessionPreview };

type Props = {
    workspaceId: string;
    isDemo: boolean;
    names?: ItemNames;
    journalSessionIds: ReadonlySet<string>;
};

enum PendingAction {
    Preview,
    Confirm,
    Import,
}

const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string) => {
    if (!outcome.isAuthorized) return 'You are not authorized to import addon sessions in this workspace.';
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

export const AddonSessionImportPanel = ({ workspaceId, isDemo, journalSessionIds, names }: Props) => {
    const [previewCommand, , clearPreviewCommand] = PreviewAddonFarmSessions.use();
    const [importCommand, , clearImportCommand] = ImportAddonFarmSession.use();
    const [showConfirmation] = useConfirmationDialog();
    const [review, setReview] = useState<Review>();
    const [acceptedIds, setAcceptedIds] = useState<ReadonlySet<string>>(() => new Set());
    const [pending, setPending] = useState<PendingAction>();
    const [error, setError] = useState<string>();
    const headingId = useId();
    const inputId = useId();
    const mounted = useRef(false);

    useLayoutEffect(() => {
        mounted.current = true;
        return () => { mounted.current = false; };
    }, []);

    const busy = pending !== undefined;

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file) return;
        if (busy) return;

        setReview(undefined);
        setError(undefined);
        if (file.size > 16 * 1024 * 1024) {
            setError('Choose a SavedVariables file no larger than 16 MiB.');
            return;
        }

        let failure = 'The file could not be read as UTF-8 Lua.';
        setPending(PendingAction.Preview);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (!mounted.current) return;

            failure = 'The addon session preview could not be loaded.';
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess) {
                setError(commandFailure(outcome, failure));
                return;
            }
            if (!outcome.response) {
                setError(failure);
                return;
            }
            setReview({ fileName: file.name, content, preview: outcome.response });
        } catch {
            setError(failure);
        } finally {
            clearPreviewCommand();
            setPending(undefined);
        }
    };

    const confirmImport = async (row: AddonFarmSessionPreviewRow) => {
        if (!review || busy) return;

        const failure = 'The session could not be imported. Choose the file again for an updated preview before retrying.';
        setError(undefined);
        setPending(PendingAction.Confirm);
        try {
            const result = await showConfirmation(
                'Import this addon session?',
                `Record ${row.report.characterName}’s session ending ${formatInstant(row.report.endedAt)} in this workspace’s Farming journal?`,
                DialogButtons.YesNo,
            );
            // Workspace changes unmount this panel. Do not submit a confirmation for the old selection.
            if (result !== DialogResult.Yes || !mounted.current) return;

            setPending(PendingAction.Import);
            importCommand.workspaceId = Guid.parse(workspaceId);
            importCommand.sessionId = row.sessionId;
            importCommand.content = review.content;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setAcceptedIds(previous => new Set([...previous, row.sessionId.toString()]));
            } else {
                setError(commandFailure(outcome, failure));
            }
        } catch {
            setError(failure);
        } finally {
            clearImportCommand();
            setPending(undefined);
        }
    };

    return (
        <Paper variant='outlined' component='section' aria-labelledby={headingId} sx={{ p: 2, display: 'grid', gap: 1.5 }}>
            <Typography id={headingId} variant='h2' component='h2'>Import addon farm sessions</Typography>
            {isDemo ? <Alert severity='info'>Addon sessions cannot be imported into demo workspaces.</Alert> : (
                <>
                    <Typography color='text.secondary'>End your Forever Atlas session or save the session to LootAppraiser Reloaded’s history, then let the game save the file. Previewing does not import anything.</Typography>
                    <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                        <Typography component='label' htmlFor={inputId}>Choose ForeverAtlas.lua or LootAppraiserReloaded.lua</Typography>
                        <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
                    </Box>
                    {pending === PendingAction.Preview && <Typography role='status'>Loading session preview…</Typography>}
                    {pending === PendingAction.Import && <Typography role='status'>Importing session…</Typography>}
                    {error && <Alert severity='error'>{error}</Alert>}
                    {review && (
                        <AddonSessionReview
                            workspaceId={Guid.parse(workspaceId)}
                            fileName={review.fileName}
                            preview={review.preview}
                            names={names}
                            journalSessionIds={journalSessionIds}
                            acceptedIds={acceptedIds}
                            busy={busy}
                            onImport={confirmImport}
                        />
                    )}
                </>
            )}
        </Paper>
    );
};
