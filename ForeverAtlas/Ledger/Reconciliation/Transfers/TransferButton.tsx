// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { ledgerText } from '../../ledgerText';
import { LedgerLine } from '../../Statement/Statement';
import { LedgerLineStatus } from '../../LedgerLineStatus';
import { MarkInternalTransfer, UnmarkInternalTransfer } from './Transfers';
import { useCommandRunner } from '../../../Farming/useCommandRunner';

/** Marks a counted cash flow of a character as a transfer between your own characters, or takes the mark back. */
export const TransferButton = ({ workspaceId, line }: { workspaceId: string; line: LedgerLine }) => {
    const { transfer: text } = useTranslation(ledgerText);
    const [mark] = MarkInternalTransfer.use();
    const [unmark] = UnmarkInternalTransfer.use();
    const runner = useCommandRunner();
    const isTransfer = line.status === LedgerLineStatus.internalTransfer;
    if (line.isSample || (!isTransfer && (line.status !== LedgerLineStatus.counted || !line.characterId))) {
        return null;
    }

    return (
        <>
            <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => {
                const command = isTransfer ? unmark : mark;
                command.workspaceId = Guid.parse(workspaceId) as never;
                command.lineKey = line.key;
                return command.execute();
            }, text.failed)}>{isTransfer ? text.notTransfer : text.internal}</Button>
            {runner.error && <Typography variant='caption' color='error' component='div'>{runner.error}</Typography>}
        </>
    );
};
