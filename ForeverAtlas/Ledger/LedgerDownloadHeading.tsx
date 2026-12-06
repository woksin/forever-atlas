// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../Exporting/ExportNotice';
import { Box, Button, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { ledgerCsvHref } from '../Economy/Reporting/Exporting/accountingCsvDownloads';
import { ledgerText } from './ledgerText';

export const LedgerDownloadHeading = ({ workspaceId, characterId, ruleset }: { workspaceId: string; characterId?: string; ruleset?: string }) => {
    const { page: text } = useTranslation(ledgerText);
    return (
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap' }}>
            <Typography id='ledger-lines-title' variant='h2' component='h2'>{text.realizedFlows}</Typography>
            <ExportNotice audience={ExportAudience.Private} />
            <Button href={ledgerCsvHref(workspaceId, characterId, ruleset)} size='small' variant='outlined'>{text.downloadCsv}</Button>
        </Box>
    );
};
