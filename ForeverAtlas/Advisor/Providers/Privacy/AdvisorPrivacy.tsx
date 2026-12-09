// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { dataClasses } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import '../../advisor.css';

export const DataClassOptions = ({ offered, selected, disabled, onSelect }: {
    offered: number; selected: number; disabled: boolean; onSelect: (value: number) => void;
}) => {
    const { dataClasses: labels } = useTranslation(advisorText);
    return <div className='advisor-group'>
        {dataClasses.filter(({ bit }) => (offered & bit) !== 0).map(({ bit, key }) =>
            <Checkbox key={bit} label={labels[key]} disabled={disabled} checked={(selected & bit) !== 0}
                onChange={() => onSelect(selected ^ bit)} />)}
    </div>;
};

export const AdvisorPrivacy = ({ allowed, busy, onSave }: { allowed: number; busy: boolean; onSave: (value: number) => void }) => {
    const { privacy: text } = useTranslation(advisorText);
    const [draft, setDraft] = useState(allowed);
    return <div className='advisor-stack'>
        <h3 className='advisor-subheading'>{text.title}</h3>
        <p className='advisor-text advisor-text--secondary'>{text.intro}</p>
        <DataClassOptions offered={63} selected={draft} disabled={busy} onSelect={setDraft} />
        <p className='advisor-text advisor-text--secondary advisor-text--caption'>{text.namesWarning}</p>
        <Button className='advisor-start' variant='outline' disabled={busy || draft === allowed} onClick={() => onSave(draft)}>{text.save}</Button>
    </div>;
};
