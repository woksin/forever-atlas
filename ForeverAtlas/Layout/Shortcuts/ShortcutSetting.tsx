// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Switch } from '@cratis/components/Common';
import { layoutText } from '../layoutText';
import './ShortcutSetting.css';
import { setCharacterShortcuts, useCharacterShortcuts } from './shortcutPreference';

export const ShortcutSetting = () => {
    const { shortcuts } = useTranslation(layoutText);
    const enabled = useCharacterShortcuts();
    const helpId = useId();
    return (
        <div>
            <Switch label={shortcuts.setting} aria-describedby={helpId} checked={enabled} onChange={setCharacterShortcuts} />
            <p id={helpId} className='shortcut-setting__help'>{shortcuts.settingHelp}</p>
        </div>
    );
};
