// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { VerifyContentFact } from './Verifying';
import { FactCommandForm } from '../FactCommandForm';
import { FactUtcField } from '../FactUtcField';
import { parseUtcInput } from '../../labels';
import { contentText } from '../../contentText';

export interface VerifyFactFormProps {
    factId: string;
    reviewer: string;
    /** Proposed effective instant as a `datetime-local` value, used unless the reviewer corrects it. */
    proposedEffectiveAt: string;
}

/** Human verification of a tentative fact; the reviewer may correct the effective instant. */
export const VerifyFactForm = ({ factId, reviewer, proposedEffectiveAt }: VerifyFactFormProps) => {
    const { verify } = useTranslation(contentText);

    return (
        <FactCommandForm<VerifyContentFact> command={VerifyContentFact} layout='review' initialValues={{ effectiveAt: parseUtcInput(proposedEffectiveAt) }}
            canSubmit={() => !!reviewer.trim()} prepare={() => ({ factId: Guid.parse(factId), verifier: reviewer })}
            caption={verify.submit} failure={verify.failed} tone='positive'>
            <FactUtcField<VerifyContentFact> value={command => command.effectiveAt} title={verify.effectiveAt} />
        </FactCommandForm>
    );
};
