// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Dropdown } from '@cratis/components/Dropdown';
import { useId } from 'react';
import { LocalePreference } from '../../Localization/LocalePreference';
import { useLocalePreference } from '../../Localization/LocalePreferenceContext';
import { displayText } from './displayText';
import './LocaleSetting.css';

export const LocaleSetting = () => {
    const id = useId();
    const { preference, select } = useLocalePreference();
    const text = useTranslation(displayText);
    const options = [
        { value: LocalePreference.System, label: text.system },
        { value: LocalePreference.English, label: text.english },
        { value: LocalePreference.NorwegianBokmal, label: text.norwegianBokmal },
    ];

    return (
        <div className='locale-setting'>
            <label htmlFor={id}>{text.language}</label>
            <Dropdown id={id} value={preference} options={options} optionLabel='label' optionValue='value' onChange={select} />
        </div>
    );
};
