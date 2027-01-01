// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { type ChangeEvent, useId, useState } from 'react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { Message } from '@cratis/components/Display';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { formatInstant } from '../../money';
import {
    PreviewAddonFarmSessions,
    type AddonFarmSessionPreviewRow,
} from '../PreviewingAddon/PreviewingAddon';
import { AddonSessionImportPanelViewModel, PendingAction, type AddonImportCollaborators } from './AddonSessionImportPanelViewModel';
import { AddonSessionReview } from './AddonSessionReview';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ImportAddonFarmSession } from './ImportingAddon';
import './AddonSessionImportPanel.css';

type Props = {
    workspaceId: string;
    isDemo: boolean;
    names?: ItemNames;
    journalSessionIds: ReadonlySet<string>;
};

export const AddonSessionImportPanel = withViewModel<AddonSessionImportPanelViewModel, Props>(AddonSessionImportPanelViewModel, ({ viewModel, props: { workspaceId, isDemo, journalSessionIds, names } }) => {
    const drift = useAdapterDriftCheck();
    const [previewCommand, , clearPreviewCommand] = PreviewAddonFarmSessions.use();
    const [importCommand, , clearImportCommand] = ImportAddonFarmSession.use();
    const [showConfirmation] = useConfirmationDialog();
    const { common, addonImport: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const headingId = useId();
    const [choice, setChoice] = useState<boolean>();
    const inputId = useId();
    const { review, acceptedIds, pending, error, busy } = viewModel;

    const io: AddonImportCollaborators = {
        workspaceId,
        refuses: (content, fileName) => drift.refuses(workspaceId, 'farm', [content], fileName),
        previewCommand,
        clearPreviewCommand,
        confirm: async row => await showConfirmation(
            text.confirmTitle,
            fillTemplate(text.confirmBody, { character: row.report.characterName, ended: formatInstant(row.report.endedAt, common.unknown, locale) }),
            DialogButtons.YesNo,
        ) === DialogResult.Yes,
        importCommand,
        clearImportCommand,
    };

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;
        drift.clear();
        await viewModel.choose(file, io, text);
    };

    const confirmImport = (row: AddonFarmSessionPreviewRow) => viewModel.confirmImport(row, io, text);

    return (
        <FoldedSection titleId={headingId} title={text.title} level='h2' choice={choice} onChoose={setChoice}
            sign={error || drift.finding ? 'problem' : review || busy ? 'unsaved' : undefined}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            {isDemo ? <div role='alert'><Message severity='info' text={text.demo} live={false} /></div> : (
                <>
                    <p className='addon-session-import__note'>{text.intro}</p>
                    <div className='addon-session-import__file'>
                        <label htmlFor={inputId}>{text.chooseFile}</label>
                        <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
                    </div>
                    {pending === PendingAction.Preview && <p role='status' className='addon-session-import__status'>{text.loadingPreview}</p>}
                    {pending === PendingAction.Import && <p role='status' className='addon-session-import__status'>{text.importing}</p>}
                    {error && <Message severity='error' text={error} />}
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
        </FoldedSection>
    );
});
