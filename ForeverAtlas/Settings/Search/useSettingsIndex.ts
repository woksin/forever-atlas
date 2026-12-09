// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { welcomeBackSettingPath } from '../../Today/WelcomeBack/Preferences/WelcomeBackThresholdPanel';
import { welcomeBackText } from '../../Today/WelcomeBack/welcomeBackText';
import { useTranslation } from '@cratis/arc.react';
import { evidenceSources } from '../../Design/evidence';
import { layoutText } from '../../Layout/layoutText';
import { notificationsText } from '../../Notifications/notificationsText';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { hasDirectLoopbackSession } from '../../Security/localSession';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { displayText } from '../Display/displayText';
import { licencesPath } from '../Licences/LicencesPage';
import { licencesText } from '../Licences/licencesText';
import { updatesText } from '../Updates/updatesText';
import { settingsText } from '../settingsText';
import { setupVaultText } from '../SetupVault/Listing/setupVaultText';
import { retentionText } from '../Storage/Pruning/retentionText';
import { workspaceSettingsText } from '../workspaceSettingsText';
import { settingsSearchText } from './settingsSearchText';

interface SettingLink {
    id: string;
    path: string;
    name: string;
    description: string;
}

export const useSettingsIndex = (): SettingLink[] => {
    const { selected } = useSelectedWorkspace();
    const local = hasDirectLoopbackSession();
    const { setting: welcomeBack } = useTranslation(welcomeBackText);
    const text = useTranslation(settingsSearchText);
    const { accessibility } = useTranslation(settingsText);
    const { age, equipment } = useTranslation(workspaceSettingsText);
    const display = useTranslation(displayText);
    const updates = useTranslation(updatesText);
    const licences = useTranslation(licencesText);
    const { shortcuts } = useTranslation(layoutText);
    const { settings: notifications, categories, delivery, goalDeadlines } = useTranslation(notificationsText);
    const retention = useTranslation(retentionText);
    const setupVault = useTranslation(setupVaultText);
    const sections = Object.entries(text.sections)
        .filter(([id]) => local || (id !== 'ai-advisor' && id !== 'device-pairing'))
        .map(([id, copy]): SettingLink => {
            const path = id === 'storage' || id === 'diagnostics' ? `/settings/${id}` : `/settings#${id}`;
            return { id, path, ...copy };
        });
    const link = (id: string, path: string, name: string, description: string): SettingLink => ({ id, path, name, description });
    const access = '/settings/accessibility#workspace-display';
    const alerts = '/settings#browser-notifications';
    const evidence = '/settings#evidence-age-limits';
    const warnings = '/settings#group-run-equipment-warnings';

    return [
        ...sections,
        ...(local && selected && !selected.isDemo ? [link('addon-setup-vault', '/settings#addon-setup-vault', setupVault.title, setupVault.description)] : []),
        ...(selected && !selected.isDemo ? [link('welcome-back', welcomeBackSettingPath, welcomeBack.title, welcomeBack.description)] : []),
        link('versions-updates', '/settings#versions-updates', updates.title, text.versionsDescription),
        link('release-channel', '/settings#versions-updates', updates.channel, updates.channelHelp),
        link('licences', licencesPath, licences.title, text.licencesDescription),
        link('language', '/settings#display', display.language, text.languageDescription),
        link('shortcuts', '/settings#display', shortcuts.setting, shortcuts.settingHelp),
        link('accessibility', '/settings/accessibility', accessibility.title, accessibility.intro),
        link('device-display', '/settings/accessibility#device-display', accessibility.device.title, accessibility.device.intro),
        link('retention', '/settings/storage#retention', retention.settings, text.sections.storage.description),
        ...(selected ? [
            link('reduced-motion', access, accessibility.motion, accessibility.motionHelp),
            link('contrast', access, accessibility.contrast, accessibility.contrastHelp),
            link('text-size', access, accessibility.textSize, accessibility.textSizeHelp),
            link('time-format', access, accessibility.timeFormat, text.timeDescription),
            link('row-density', access, accessibility.device.density, accessibility.device.densityHelp),
            link('chip-icons', access, accessibility.device.chipIcons, accessibility.device.chipIconsHelp),
            link('evidence', evidence, age.title, text.evidenceDescription),
            ...evidenceSources.map(source => link(source, evidence, age[source], text.evidence[source])),
            link('equipment', warnings, equipment.title, equipment.intro),
            link('repair', warnings, equipment.repair, text.repairDescription),
            link('enchants', warnings, equipment.enchants, equipment.enchantsHelp),
        ] : []),
        ...(selected && !selected.isDemo ? [
            ...Object.values(NotificationCategory).map(category => link(category, alerts, categories[category], notifications.title)),
            link('delivery', alerts, delivery.title, delivery.description),
            link('goal-deadlines', alerts, goalDeadlines.title, goalDeadlines.hint),
        ] : []),
    ];
};
