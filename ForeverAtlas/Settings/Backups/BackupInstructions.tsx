// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsText } from '../settingsText';
import './BackupInstructions.css';

export const BackupInstructions = () => {
    const { backups: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    return (
    <>
        <p className='backup-instructions__text'>{text.intro}</p>
        <p className='backup-instructions__text'>
            {format.parts(text.configure, {
                connectorJson: <code>connector.json</code>,
                directory: <code>wtfBackup.directory</code>,
                install: <code>wtfBackup.install</code>,
                root: <code>root</code>,
                wowRoots: <code>wowRoots</code>,
                path: <code>path</code>,
                account: <code>wtfBackup.account</code>,
                accountFolder: <code>WTF/Account</code>,
            })}
        </p>
        <ol className='backup-instructions__steps'>
            <li className='backup-instructions__step'>
                <p className='backup-instructions__step-text'>{format.parts(text.backup, { flag: <code>--include-settings</code>, configCache: <code>config-cache.wtf</code>, addOns: <code>AddOns.txt</code> })}</p>
                <code>ForeverAtlas.Connector backup</code>
            </li>
            <li className='backup-instructions__step'>
                <p className='backup-instructions__step-text'>{text.verify}</p>
                <code>ForeverAtlas.Connector verify &lt;backup-id&gt;</code>
            </li>
            <li className='backup-instructions__step'>
                <p className='backup-instructions__step-text'>{format.parts(text.restore, { flag: <code>--only &lt;AddonName&gt;</code> })}</p>
                <code>ForeverAtlas.Connector restore &lt;backup-id&gt; --confirm --game-closed</code>
            </li>
        </ol>
        <p className='backup-instructions__text'>{text.outro}</p>
    </>
    );
};
