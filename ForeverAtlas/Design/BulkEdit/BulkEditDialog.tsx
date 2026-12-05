// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { BulkOutcome, BulkPreviewRow, maxBulkChanges } from './bulkEdit';
import { bulkEditText } from './bulkEditText';

interface BulkEditDialogProps {
    title: string;
    rows: readonly BulkPreviewRow[];
    /** Whether one Undo will reverse the whole step. When false the dialog says so before anything is saved. */
    undoable: boolean;
    /** Most rows this action changes in one step; fewer when a row takes more than one save. */
    maxRows?: number;
    /** False while the action still needs a choice, such as the character to move to. */
    ready?: boolean;
    /** Runs the single-row commands for the rows that change. */
    onApply: () => Promise<BulkOutcome<unknown>>;
    /** `applied` tells whether anything was saved, so the screen can drop its selection. */
    onClose: (applied: boolean) => void;
    /** The choices of the action, above the preview. */
    children?: ReactNode;
}

/** The before/after preview of a bulk change. Nothing is saved until the player applies it. */
export const BulkEditDialog = ({ title, rows, undoable, maxRows = maxBulkChanges, ready = true, onApply, onClose, children }: BulkEditDialogProps) => {
    const text = useTranslation(bulkEditText);
    const { fill } = useMessageFormat();
    const [busy, setBusy] = useState(false);
    const [outcome, setOutcome] = useState<BulkOutcome<unknown>>();
    const changing = rows.filter(row => !row.skip).length;
    const tooMany = changing > maxRows;

    const apply = async () => {
        setBusy(true);
        try {
            const result = await onApply();
            if (result.error) setOutcome(result);
            else onClose(true);
        } finally {
            setBusy(false);
        }
    };
    const close = () => { if (!busy) onClose((outcome?.applied ?? 0) > 0); };

    return (
        <Dialog open onClose={close} fullWidth maxWidth='md' aria-labelledby='bulk-edit-title'>
            <DialogTitle id='bulk-edit-title'>{title}</DialogTitle>
            <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                {!outcome && children}
                <Alert severity={undoable ? 'info' : 'warning'} variant='outlined'>{undoable ? text.undoable : text.notUndoable}</Alert>
                {outcome
                    ? <Alert severity='error'>{fill(text.stopped, { applied: outcome.applied, total: outcome.total, label: outcome.failedLabel ?? '', error: outcome.error ?? text.failed })}</Alert>
                    : <>
                        <Typography role='status'>
                            {!ready ? '' : changing === 0 ? text.nothingToChange : fill(text.willChange, { count: changing, total: rows.length })}
                        </Typography>
                        {tooMany && <Alert severity='warning'>{fill(text.tooMany, { max: maxRows })}</Alert>}
                        <TableContainer>
                            <Table size='small' aria-label={text.previewLabel}>
                                <TableHead>
                                    <TableRow>
                                        <TableCell>{text.row}</TableCell>
                                        <TableCell>{text.before}</TableCell>
                                        <TableCell>{text.after}</TableCell>
                                    </TableRow>
                                </TableHead>
                                <TableBody>
                                    {rows.map(row => (
                                        <TableRow key={row.key}>
                                            <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>{row.label}</TableCell>
                                            <TableCell sx={{ overflowWrap: 'anywhere' }}>{row.before}</TableCell>
                                            <TableCell sx={{ overflowWrap: 'anywhere', color: row.skip ? 'text.secondary' : undefined }}>
                                                {row.skip ? fill(text.notChanged, { reason: row.skip }) : row.after}
                                            </TableCell>
                                        </TableRow>
                                    ))}
                                </TableBody>
                            </Table>
                        </TableContainer>
                    </>}
            </DialogContent>
            <DialogActions>
                <Button onClick={close} disabled={busy}>{outcome ? text.close : text.cancel}</Button>
                {!outcome && (
                    <Button variant='contained' disabled={busy || !ready || changing === 0 || tooMany} onClick={() => { void apply(); }}>
                        {busy ? text.applying : fill(text.apply, { count: changing })}
                    </Button>
                )}
            </DialogActions>
        </Dialog>
    );
};
