// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../Exporting/ExportNotice';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../Design/AtlasLink';
import { ledgerCsvHref } from '../Economy/Reporting/Exporting/accountingCsvDownloads';
import { ledgerText } from './ledgerText';
import './Ledger.css';

export const LedgerDownloadHeading = ({ workspaceId, characterId, ruleset }: { workspaceId: string; characterId?: string; ruleset?: string }) => {
    const { page: text } = useTranslation(ledgerText);
    return (
        <div className='ledger-download-heading'>
            <h2 id='ledger-lines-title' className='ledger-heading'>{text.realizedFlows}</h2>
            <ExportNotice audience={ExportAudience.Private} />
            <AtlasLinkButton href={ledgerCsvHref(workspaceId, characterId, ruleset)} size='small' variant='outline'>{text.downloadCsv}</AtlasLinkButton>
        </div>
    );
};
