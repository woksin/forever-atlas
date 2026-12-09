// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { ImportConflictsInInbox } from '../../Accounts/Import/Conflicts/ImportConflictsPanel';
import { useDataQuality } from './DataQualityContext';
import { dataQualityText } from './dataQualityText';
import { ObserverErrorsInInbox } from '../Coverage/ObserverErrors/ObserverErrorLedger';
import './DataQualityPage.css';

export const DataQualityPage = () => {
    const text = useTranslation(dataQualityText);
    const { issues, state } = useDataQuality();
    return (
        <section className='data-quality-page'>
            <h1 className='data-quality-page__title'>{text.title}</h1>
            <p className='data-quality-page__text data-quality-page__intro'>{text.intro}</p>
            {state === 'unavailable' && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
            {state === 'ready' && issues.length === 0 && <p className='data-quality-page__text'>{text.empty}</p>}
            <ObserverErrorsInInbox />
            <ImportConflictsInInbox />
            {(state === 'loading' || state === 'noWorkspace' || state === 'demo') &&
                <p role='status' className='data-quality-page__status'>{text[state]}</p>}
            {issues.length > 0 && <ul className='data-quality-page__issues'>
                {issues.map(issue => <li key={issue.id} className='data-quality-page__issue'>
                    <h2 className='data-quality-page__issue-title'>{issue.title}</h2>
                    <p className='data-quality-page__description'>{issue.description}</p>
                    <div className='data-quality-page__action'><AtlasLinkButton variant='ghost' size='small' to={issue.path}>{issue.action}</AtlasLinkButton></div>
                </li>)}
            </ul>}
        </section>
    );
};
