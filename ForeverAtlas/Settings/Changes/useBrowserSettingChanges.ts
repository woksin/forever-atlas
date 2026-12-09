// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { ThemeMode } from '../../Design/ThemeMode';
import { useThemeMode } from '../../Design/useThemeMode';
import { layoutText } from '../../Layout/layoutText';
import { setCharacterShortcuts, useCharacterShortcuts } from '../../Layout/Shortcuts/shortcutPreference';
import { defaultLocalePreference } from '../../Localization/LocalePreference';
import { useLocalePreference } from '../../Localization/LocalePreferenceContext';
import { displayText } from '../Display/displayText';
import { settingsText } from '../settingsText';
import { defaultReleaseChannel, setReleaseChannel, useReleaseChannel } from '../Updates/releaseChannelPreference';
import { updatesText } from '../Updates/updatesText';
import { type SettingChangeGroup } from './settingChanges';
import { settingsSearchText } from '../Search/settingsSearchText';

export const useBrowserSettingChanges = (): SettingChangeGroup => {
    const display = useTranslation(displayText);
    const { sections } = useTranslation(settingsSearchText);
    const { accessibility } = useTranslation(settingsText);
    const { shortcuts } = useTranslation(layoutText);
    const { preference, select } = useLocalePreference();
    const { device, setDevice } = useAccessibility();
    const { mode, toggle } = useThemeMode();
    const showShortcuts = useCharacterShortcuts();
    const releaseChannel = useReleaseChannel();
    const updates = useTranslation(updatesText);
    const group: SettingChangeGroup = { id: 'browser', scope: 'browser', rows: [] };
    if (preference !== defaultLocalePreference) group.rows.push({
        id: 'language', name: display.language, path: '/settings#display', reset: () => select(defaultLocalePreference),
    });
    if (!showShortcuts) group.rows.push({
        id: 'shortcuts', name: shortcuts.setting, path: '/settings#display', reset: () => setCharacterShortcuts(true),
    });
    if (mode === ThemeMode.Light) group.rows.push({
        id: 'theme', name: sections.theme.name, path: '/settings#theme', reset: toggle,
    });
    if (device !== undefined) group.rows.push({
        id: 'device-display', name: accessibility.device.title, path: '/settings/accessibility#device-display', reset: () => setDevice(undefined),
    });
    if (releaseChannel !== defaultReleaseChannel) group.rows.push({
        id: 'release-channel', name: updates.channel, path: '/settings#versions-updates', reset: () => setReleaseChannel(defaultReleaseChannel),
    });
    return group;
};
