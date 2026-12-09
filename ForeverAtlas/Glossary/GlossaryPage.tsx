// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { useLocation } from 'react-router-dom';
import { glossaryTermKeys } from './glossaryTerms';
import { glossaryText } from './glossaryText';
import './Glossary.css';

/** Lists every evidence term with its meaning. */
export const GlossaryPage = () => {
    const text = useTranslation(glossaryText);
    const { hash } = useLocation();
    useEffect(() => {
        if (hash) document.getElementById(hash.slice(1))?.scrollIntoView();
    }, [hash]);
    return (
        <div className='glossary-page'>
            <h1 className='glossary-page__title'>{text.title}</h1>
            <p className='glossary-page__intro'>{text.intro}</p>
            <dl className='glossary-page__terms'>
                {glossaryTermKeys.map(key => (
                    <Surface key={key} id={key} className='glossary-page__term'>
                        <dt className='glossary-page__name'>{text.terms[key].name}</dt>
                        <dd className='glossary-page__meaning'>{text.terms[key].meaning}</dd>
                    </Surface>
                ))}
            </dl>
        </div>
    );
};
