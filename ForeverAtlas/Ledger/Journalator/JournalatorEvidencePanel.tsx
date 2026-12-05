// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ledgerText } from '../ledgerText';
import { formatInstant, formatSignedCopper } from '../../Farming/money';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import type { LedgerStatement } from '../Statement/Statement';
import { panelPadding, scrollTableSx } from '../../Design/responsive';

type Props = {
    statement?: LedgerStatement | null;
    characterId?: string;
    characters: CharacterNames;
};

export const JournalatorEvidencePanel = ({ statement, characterId, characters }: Props) => {
    const { journalator: text } = useTranslation(ledgerText);
    const format = useMessageFormat();
    const rows = statement?.journalatorEvidence ?? [];
    const total = statement?.totalJournalatorEvidence ?? 0;
    const visible = characterId ? rows.filter(row => row.characterId.toString() === characterId) : rows;
    if (!visible.length) return null;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='ledger-journalator-title' sx={{ p: panelPadding }}>
            <Typography id='ledger-journalator-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.notIncluded}</Typography>
            <TableContainer>
                <Table size='small' aria-label={text.rowsAria} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {text.headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {visible.map(row => (
                            <TableRow key={row.key.toString()}>
                                <TableCell>{formatInstant(row.at)}</TableCell>
                                <TableCell>{characters.nameOf(row.characterId)}</TableCell>
                                <TableCell>{row.description}</TableCell>
                                <TableCell>{row.source}</TableCell>
                                <TableCell>{row.signedCopper != null ? formatSignedCopper(row.signedCopper, true, format.locale)
                                    : row.reportedDepositCopper != null ? format.fill(text.reportedDeposit, { amount: formatSignedCopper(row.reportedDepositCopper, false, format.locale) }) : '—'}</TableCell>
                                <TableCell>{row.isUnmatchedVendorOverlap ? text.unmatchedVendorOverlap : row.isVendorOverlap ? text.vendorOverlap : row.reason}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
            {total > rows.length && <Typography variant='caption' color='text.secondary'>{format.fill(text.showing, { shown: rows.length, total })}</Typography>}
        </Paper>
    );
};
