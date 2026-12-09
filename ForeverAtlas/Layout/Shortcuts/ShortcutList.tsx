// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { layoutText } from '../layoutText';
import { useCharacterShortcuts } from './shortcutPreference';
import { useShortcutRows } from './shortcutRegistry';
import './ShortcutList.css';

export const ShortcutList = () => {
    const { shortcuts } = useTranslation(layoutText);
    const enabled = useCharacterShortcuts();
    const rows = useShortcutRows();

    return (
        <>
            <p className='shortcut-list__intro'>{enabled ? shortcuts.sequence : shortcuts.disabled}</p>
            <dl className='shortcut-list__rows'>
                {rows.map(({ label, keys }) => (
                    <div key={keys.join(' ')} className='shortcut-list__row'>
                        <dt className='shortcut-list__label'>{label}</dt>
                        <dd className='shortcut-list__keys'>
                            {keys.map(key => <kbd key={key} className='shortcut-list__key'>{key}</kbd>)}
                        </dd>
                    </div>
                ))}
            </dl>
        </>
    );
};

export const ShortcutDisclosure = () => {
    const { shortcuts } = useTranslation(layoutText);
    return (
        <details className='shortcut-disclosure'>
            <summary className='shortcut-disclosure__summary'>{shortcuts.title}</summary>
            <ShortcutList />
        </details>
    );
};
