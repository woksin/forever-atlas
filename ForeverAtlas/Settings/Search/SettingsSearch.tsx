// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsSearchText } from './settingsSearchText';
import { SettingsSectionLink } from './SettingsSectionLink';
import { useSettingsIndex } from './useSettingsIndex';
import './SettingsSearch.css';

export const SettingsSearch = () => {
    const text = useTranslation(settingsSearchText);
    const { locale } = useMessageFormat();
    const headingId = useId();
    const [input, setInput] = useState('');
    const index = useSettingsIndex();
    const normalize = (value: string) => value.normalize('NFC').toLocaleLowerCase(locale);
    const terms = normalize(input).trim().split(/\s+/).filter(Boolean);
    const matches = terms.length ? index.filter(entry => {
        const searchable = normalize(`${entry.name} ${entry.description}`);
        return terms.every(term => searchable.includes(term));
    }) : [];

    return (
        <section className='settings-search' aria-labelledby={headingId}>
            <h2 id={headingId} className='settings-search__title'>{text.title}</h2>
            <LabeledTextInput type='search' label={text.label} value={input} width='520px' onChange={setInput} />
            {!!terms.length && (matches.length === 0
                ? <p role='status' className='settings-search__status'>{text.noMatches}</p>
                : <ul className='settings-search__results'>
                    {matches.map(match => <li key={match.id} className='settings-search__result'>
                        <SettingsSectionLink path={match.path}>{match.name}</SettingsSectionLink>
                        <p className='settings-search__description'>{match.description}</p>
                    </li>)}
                </ul>)}
        </section>
    );
};
