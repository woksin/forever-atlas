// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { DropdownField } from '@cratis/components/CommandForm';
import { Guid } from '@cratis/fundamentals';
import { RejectContentFact } from './Rejecting';
import { FactCommandForm } from '../FactCommandForm';
import { FactRejectionReason } from '../../FactRejectionReason';
import { rejectionReasonLabels } from '../../labels';
import { contentText } from '../../contentText';

/** Rejects a tentative fact with a reason; the fact stays on the timeline as rejected. */
export const RejectFactForm = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const { labels, reject } = useTranslation(contentText);
    const reasons = Object.entries(rejectionReasonLabels(labels.rejectionReason)).map(([value, label]) => ({ value: Number(value), label }));

    return (
        <FactCommandForm<RejectContentFact> command={RejectContentFact} layout='review' initialValues={{ reason: FactRejectionReason.notSupportedBySource }}
            canSubmit={() => !!reviewer.trim()} prepare={() => ({ factId: Guid.parse(factId), reviewer })}
            caption={reject.submit} failure={reject.failed} tone='critical' variant='outline'>
            <DropdownField<RejectContentFact> value={command => command.reason} title={reject.reason}
                options={reasons} optionValue='value' optionLabel='label' />
        </FactCommandForm>
    );
};
