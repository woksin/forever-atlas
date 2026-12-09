// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Dropdown } from '@cratis/components/Dropdown';
import { useId } from 'react';
import { onboardingText } from '../../Onboarding/onboardingText';
import { charactersText } from '../charactersText';
import './RulesetFilterSelect.css';

export const RulesetFilterSelect = ({ ruleset, set }: { ruleset?: string; set: (ruleset?: string) => void }) => {
    const { mapping: text } = useTranslation(onboardingText);
    const { filter } = useTranslation(charactersText);
    const id = useId();
    return (
        <div className='ruleset-filter-select'>
            <label id={`${id}-label`} htmlFor={id}>{text.ruleset}</label>
            <Dropdown<string | null> id={id} aria-labelledby={`${id}-label`} placeholder='' value={ruleset ?? ''}
                onChange={value => { if (value != null) set(value || undefined); }}
                options={[{ value: '', label: filter.allRulesets }, ...Object.entries(text.rulesetLabels).map(([key, label]) => ({ value: key, label }))]} />
        </div>
    );
};
