// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Menu } from '@cratis/components/Menu';
import { AtlasLink } from '../Design/AtlasLink';
import { GlossaryTermKey } from './glossaryTerms';
import { glossaryText } from './glossaryText';
import './Glossary.css';

/** A small "?" button that opens the glossary definition of an evidence label. */
export const GlossaryHint = ({ term }: { term: GlossaryTermKey }) => {
    const text = useTranslation(glossaryText);
    const entry = text.terms[term];
    return (
        <Menu
            role='dialog'
            label={entry.name}
            trigger={(props, open) => (
                <Button
                    {...props}
                    variant='outline'
                    size='small'
                    className='glossary-hint__trigger'
                    aria-label={text.helpLabel.replace('{term}', entry.name)}
                    aria-expanded={open}
                    onClick={event => { event.stopPropagation(); props.onClick(event); }}
                    label='?'
                />
            )}
        >
            {close => (
                <div className='glossary-hint__panel'>
                    <h3 className='glossary-hint__name'>{entry.name}</h3>
                    <p className='glossary-hint__meaning'>{entry.meaning}</p>
                    <AtlasLink to={`/glossary#${term}`} onClick={() => close(false)}>{text.openGlossary}</AtlasLink>
                </div>
            )}
        </Menu>
    );
};

/** Places a glossary hint right after a chip without changing the chip itself. */
export const WithGlossary = ({ term, children }: { term: GlossaryTermKey; children: ReactNode }) => (
    <span className='glossary-hint__scope'>
        {children}
        <GlossaryHint term={term} />
    </span>
);
