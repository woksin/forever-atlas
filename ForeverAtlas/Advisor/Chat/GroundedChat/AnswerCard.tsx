// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Answer, Evidence } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import '../../advisor.css';

export const AnswerCard = ({ question, result, onEvidence }: { question: string; result: Answer; onEvidence: (item: Evidence) => void }) => {
    const { chat: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    return <Surface as='div' className='advisor-card advisor-card--compact'>
        <p className='advisor-text advisor-text--wrap advisor-text--strong'>{question}</p>
        <p className='advisor-text advisor-text--secondary advisor-text--caption'>{text.interpretation}</p>
        <p className='advisor-text advisor-text--multiline'>{result.answer}</p>
        {result.inputTokens != null && result.outputTokens != null && <p className='advisor-text advisor-text--secondary advisor-text--caption'>
            {format.fill(text.usage, { input: result.inputTokens, output: result.outputTokens })}
        </p>}
        {result.unsupported && <div role='alert'><Message severity='warn' live={false}>{text.unsupported}
            {result.discardedCitations > 0 && format.fill(text.discarded, { count: result.discardedCitations })}</Message></div>}
        {result.assumptions.length > 0 && <p className='advisor-text advisor-text--wrap'>{format.fill(text.assumptions, { items: result.assumptions.join(' · ') })}</p>}
        {result.uncertainties.length > 0 && <p className='advisor-text advisor-text--wrap'>{format.fill(text.uncertainties, { items: result.uncertainties.join(' · ') })}</p>}
        <div className='advisor-row'>
            {result.evidence.map(item => <Button key={item.id} size='small' variant='outline' onClick={() => onEvidence(item)}>{format.fill(text.evidenceChip, { id: item.id })}</Button>)}
        </div>
    </Surface>;
};
