// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { LabeledTextInput } from '../Design/LabeledTextInput';
import { companionText } from './companionText';
import { readSessionTarget, sessionTargetCopper, sessionTargetReached, writeSessionTarget } from './sessionTargetPreference';

interface CompanionSessionTargetProps {
    storageKey: string;
    gainedCopper: number | null | undefined;
}

export const CompanionSessionTarget = ({ storageKey, gainedCopper }: CompanionSessionTargetProps) => {
    const text = useTranslation(companionText);
    const [input, setInput] = useState(() => readSessionTarget(storageKey));
    const target = sessionTargetCopper(input);
    return <>
        <LabeledTextInput
            label={text.sessionTarget}
            value={input}
            inputMode='decimal'
            width='12rem'
            error={input.trim() && target === undefined ? text.invalidSessionTarget : undefined}
            onChange={value => {
                setInput(value);
                writeSessionTarget(storageKey, value);
            }}
        />
        <p role='status' className='companion-strip__detail'>
            {sessionTargetReached(gainedCopper, target) && text.sessionTargetReached}
        </p>
    </>;
};
