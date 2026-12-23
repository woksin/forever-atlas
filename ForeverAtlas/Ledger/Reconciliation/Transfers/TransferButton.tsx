// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ledgerText } from '../../ledgerText';
import { LedgerLine } from '../../Statement/Statement';
import { LedgerLineStatus } from '../../LedgerLineStatus';
import { MarkInternalTransfer } from './Transfers';
import { TransferButtonViewModel } from './TransferButtonViewModel';
import { UnmarkInternalTransfer } from '../Unmarking/Unmarking';
import { formatInstant } from '../../../Farming/money';
import '../../Ledger.css';

/** Marks a counted cash flow of a character as a transfer between your own characters, or takes the mark back. */
export const TransferButton = withViewModel<TransferButtonViewModel, { workspaceId: string; line: LedgerLine }>(TransferButtonViewModel, ({ viewModel: transfer, props: { workspaceId, line } }) => {
    const { transfer: text } = useTranslation(ledgerText);
    const [mark] = MarkInternalTransfer.use();
    const [unmark] = UnmarkInternalTransfer.use();
    const format = useMessageFormat();
    const error = transfer.feedback.errors.join(' ');
    const isTransfer = line.status === LedgerLineStatus.internalTransfer;
    if (line.isSample || (!isTransfer && (line.status !== LedgerLineStatus.counted || !line.characterId))) {
        return null;
    }

    return (
        <>
            <Button size='small' variant='ghost' aria-label={format.fill(text.lineAria, { action: isTransfer ? text.notTransfer : text.internal, line: `${formatInstant(line.at, undefined, format.locale)}${line.description ? `, ${line.description}` : ''}` })} disabled={transfer.feedback.busy} onClick={() => transfer.toggle(isTransfer, mark, unmark, workspaceId, line, text.failed)}>{isTransfer ? text.notTransfer : text.internal}</Button>
            {error && <div role='alert' className='ledger-caption ledger-caption--error'>{error}</div>}
        </>
    );
});
