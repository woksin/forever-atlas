// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { type ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { Alert, Box, Paper, Typography } from '@mui/material';
import { type ICommandResult } from '@cratis/arc/commands';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { formatInstant } from '../../money';
import {
    PreviewAddonFarmSessions,
    type AddonFarmSessionPreview,
    type AddonFarmSessionPreviewRow,
} from '../PreviewingAddon/PreviewingAddon';
import { AddonSessionReview } from './AddonSessionReview';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ImportAddonFarmSession } from './ImportingAddon';
import { panelPadding } from '../../../Design/responsive';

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

const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string, unauthorized: string) => {
    if (!outcome.isAuthorized) return unauthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

export const AddonSessionImportPanel = ({ workspaceId, isDemo, journalSessionIds, names }: Props) => {
    const drift = useAdapterDriftCheck();
    const [previewCommand, , clearPreviewCommand] = PreviewAddonFarmSessions.use();
    const [importCommand, , clearImportCommand] = ImportAddonFarmSession.use();
    const [showConfirmation] = useConfirmationDialog();
    const { common, addonImport: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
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
        drift.clear();
        if (file.size > 16 * 1024 * 1024) {
            setError(text.tooLarge);
            return;
        }

        let failure = text.unreadable;
        setPending(PendingAction.Preview);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'farm', [content], file.name)) return;
            if (!mounted.current) return;

            failure = text.previewFailed;
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess) {
                setError(commandFailure(outcome, failure, text.unauthorized));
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

        const failure = text.importFailed;
        setError(undefined);
        setPending(PendingAction.Confirm);
        try {
            const result = await showConfirmation(
                text.confirmTitle,
                fillTemplate(text.confirmBody, { character: row.report.characterName, ended: formatInstant(row.report.endedAt, common.unknown, locale) }),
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
                setError(commandFailure(outcome, failure, text.unauthorized));
            }
        } catch {
            setError(failure);
        } finally {
            clearImportCommand();
            setPending(undefined);
        }
    };

    return (
        <Paper variant='outlined' component='section' aria-labelledby={headingId} sx={{ p: panelPadding, display: 'grid', gap: 1.5 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography id={headingId} variant='h2' component='h2'>{text.title}</Typography>
            {isDemo ? <Alert severity='info'>{text.demo}</Alert> : (
                <>
                    <Typography color='text.secondary'>{text.intro}</Typography>
                    <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                        <Typography component='label' htmlFor={inputId}>{text.chooseFile}</Typography>
                        <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
                    </Box>
                    {pending === PendingAction.Preview && <Typography role='status'>{text.loadingPreview}</Typography>}
                    {pending === PendingAction.Import && <Typography role='status'>{text.importing}</Typography>}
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
