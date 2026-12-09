// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { FarmSessionSource } from '../../FarmSessionSource';
import { formatInstant, formatOptionalCopper } from '../../money';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import type { AddonFarmSessionPreview, AddonFarmSessionPreviewRow } from '../PreviewingAddon/PreviewingAddon';
import type { Guid } from '@cratis/fundamentals';
import { WhereToGetIt } from '../../LootLog/Listing/WhereToGetIt';
import { sourceLabels, sourceYieldText } from '../Journal/sourceYieldText';
import './AddonSessionReview.css';

type ReviewProps = {
    workspaceId: Guid;
    fileName: string;
    preview: AddonFarmSessionPreview;
    names?: ItemNames;
    journalSessionIds: ReadonlySet<string>;
    acceptedIds: ReadonlySet<string>;
    busy: boolean;
    onImport: (row: AddonFarmSessionPreviewRow) => void;
};

export const AddonSessionReview = ({ fileName, preview, journalSessionIds, acceptedIds, busy, onImport, names, workspaceId }: ReviewProps) => {
    const { addonReview: text } = useTranslation(farmingText);
    return (
    <>
        <h6 className='addon-session-review__heading'>{fillTemplate(text.preview, { file: fileName })}</h6>
        {preview.warnings.length > 0 && (
            <div role='alert'>
                <Message severity='warn' live={false}>
                    <ul className='addon-session-review__warnings'>
                        {preview.warnings.map(warning => <li key={warning}>{warning}</li>)}
                    </ul>
                </Message>
            </div>
        )}
        {preview.sessions.length === 0 ? <div role='alert'><Message severity='info' text={text.none} live={false} /></div> : (
            <ul aria-label={text.listLabel} className='addon-session-review__sessions'>
                {preview.sessions.map(row => {
                    const id = row.sessionId.toString();
                    return (
                        <SessionRow
                            key={id}
                            row={row}
                            names={names}
                            workspaceId={workspaceId}
                            imported={row.alreadyImported || journalSessionIds.has(id)}
                            awaitingJournal={acceptedIds.has(id)}
                            busy={busy}
                            onImport={() => onImport(row)}
                        />
                    );
                })}
            </ul>
        )}
    </>
    );
};

type RowProps = {
    workspaceId: Guid;
    row: AddonFarmSessionPreviewRow;
    names?: ItemNames;
    imported: boolean;
    awaitingJournal: boolean;
    busy: boolean;
    onImport: () => void;
};

const SessionRow = (props: RowProps) => {
    const { report } = props.row;
    const { common, addonReview: text } = useTranslation(farmingText);
    const receipts = useTranslation(sourceYieldText);
    const kinds = sourceLabels(receipts);
    const locale = useLocale()?.formatLocale;
    const when = (value: Date | string | undefined) => formatInstant(value, common.unknown, locale);
    if (report.source === FarmSessionSource.lootAppraiserReloaded) {
        return (
            <li className='addon-session-review__session'>
                <h3 className='addon-session-review__title'>{fillTemplate(text.lootAppraiserTitle, { character: report.characterName })}</h3>
                <p className='addon-session-review__text'>{fillTemplate(text.startedSaved, { started: when(report.startedAt), ended: when(report.endedAt) })}</p>
                <p className='addon-session-review__text'>{fillTemplate(text.reportedActive, { seconds: report.activeSeconds.toLocaleString(locale) })}</p>
                <p className='addon-session-review__text'>{report.observationNotes.join(' ')}</p>
                <SessionImportAction {...props} />
            </li>
        );
    }

    const ended = when(report.endedAt);

    return (
        <li className='addon-session-review__session'>
            <h3 className='addon-session-review__title'>{fillTemplate(text.endedTitle, { character: report.characterName, ended })}</h3>
            <p className='addon-session-review__text'>{fillTemplate(text.startedActive, { started: when(report.startedAt), seconds: report.activeSeconds.toLocaleString(locale) })}</p>
            <p className='addon-session-review__text'>{fillTemplate(text.purse, { value: formatOptionalCopper(report.purseDeltaCopper, common.unknown, locale) })}</p>
            <p className='addon-session-review__text'>{fillTemplate(text.manualCost, { value: formatOptionalCopper(report.manualCostCopper, common.unknown, locale) })}</p>
            {report.loot.length > 0 ? (
                <>
                    {report.loot.some(line => !line.sourceKind) && <p className='addon-session-review__text'>{text.bagGains}</p>}
                    {report.loot.some(line => line.sourceKind) && <p className='addon-session-review__text'>{receipts.receipt}</p>}
                    <ul className='addon-session-review__loot'>
                        {report.loot.map((line, index) => (
                            <li key={`${line.itemId}-${line.sourceKind ?? 'legacy'}-${index}`}>
                                <p className='addon-session-review__text'>
                                    <ItemLabel itemId={line.itemId} names={props.names} /> × {line.quantity.toLocaleString(locale)}
                                    {line.sourceKind && ` — ${kinds.get(line.sourceKind) ?? receipts.unknown}`}
                                </p>
                                <WhereToGetIt workspaceId={props.workspaceId} itemId={line.itemId} />
                            </li>
                        ))}
                    </ul>
                </>
            ) : <p className='addon-session-review__text'>{report.lootCapture ? receipts.none : text.noGains}</p>}
            {report.lootCapture?.partial && <p className='addon-session-review__text'>{receipts.partial}</p>}
            {report.lootCapture?.unverified && <p className='addon-session-review__text'>{receipts.unverified}</p>}
            {report.note && <p className='addon-session-review__text'>{fillTemplate(text.addonNote, { note: report.note })}</p>}
            <details>
                <summary>{text.observationNotes}</summary>
                <p className='addon-session-review__text'>{report.observationNotes.join(' ')}</p>
            </details>
            <SessionImportAction {...props} />
        </li>
    );
};

const SessionImportAction = ({ row, imported, awaitingJournal, busy, onImport }: RowProps) => {
    const { common, addonReview: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    if (imported) return <p role='status' className='addon-session-review__text addon-session-review__text--secondary'>{text.alreadyImported}</p>;
    if (row.report.source !== FarmSessionSource.lootAppraiserReloaded && !row.characterInWorkspace) {
        return <div role='alert'><Message severity='warn' text={text.notInWorkspace} live={false} /></div>;
    }
    if (awaitingJournal) return <p role='status' className='addon-session-review__text'>{text.awaiting}</p>;

    return (
        <Button
            variant='outline'
            size='small'
            className='addon-session-review__import'
            aria-label={fillTemplate(text.importAria, { character: row.report.characterName, ended: formatInstant(row.report.endedAt, common.unknown, locale) })}
            disabled={busy}
            onClick={onImport}
        >
            {text.import}
        </Button>
    );
};
