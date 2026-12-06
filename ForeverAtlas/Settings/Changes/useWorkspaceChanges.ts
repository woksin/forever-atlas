// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { defaultEquipmentAuditPreferences } from '../../Characters/Equipment/Audit/equipmentPreferences';
import { defaultAgeHours, evidenceSources } from '../../Design/evidence';
import { SetWelcomeBackThreshold } from '../../Today/WelcomeBack/Preferences/Preferences';
import { defaultWelcomeBackDays, welcomeBackSettingPath } from '../../Today/WelcomeBack/Preferences/WelcomeBackThresholdPanel';
import { welcomeBackText } from '../../Today/WelcomeBack/welcomeBackText';
import { AccessibilityForWorkspace } from '../Accessibility/Preferences/Preferences';
import { ResetAccessibilityPreferences } from '../Accessibility/Resetting/Resetting';
import { EquipmentWarningsInWorkspace, SetEquipmentWarnings } from '../EquipmentWarnings/Preferences/Preferences';
import { EvidenceAgeLimitsInWorkspace, SetEvidenceAgeLimits } from '../Evidence/Preferences/Preferences';
import { workspaceSettingsText } from '../workspaceSettingsText';
import { settingsChangesText } from './settingsChangesText';
import { type SettingChangeGroup, settingReadStatus, workspaceSetting } from './settingChanges';

const useDisplayChanges = (workspaceId?: Guid): SettingChangeGroup => {
    const text = useTranslation(settingsChangesText);
    const [query] = AccessibilityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [reset] = ResetAccessibilityPreferences.use();
    const status = workspaceId ? settingReadStatus(query) : undefined;
    const stored = status === 'ready' && workspaceSetting(query.data, workspaceId);
    return {
        id: 'workspace-display', scope: 'workspace', status,
        // A saved display policy overrides OS contrast even when the saved values look like the defaults.
        rows: workspaceId && stored ? [{
            id: 'workspace-display', name: text.workspaceDisplay, path: '/settings/accessibility#workspace-display',
            reset: () => { reset.workspaceId = workspaceId; return reset.execute(); },
        }] : [],
    };
};

const useEvidenceChanges = (workspaceId?: Guid): SettingChangeGroup => {
    const { setting: welcomeBack } = useTranslation(welcomeBackText);
    const [threshold] = SetWelcomeBackThreshold.use();
    const { age } = useTranslation(workspaceSettingsText);
    const [query] = EvidenceAgeLimitsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [command] = SetEvidenceAgeLimits.use();
    const status = workspaceId ? settingReadStatus(query) : undefined;
    const stored = status === 'ready' && workspaceSetting(query.data, workspaceId);
    const rows: SettingChangeGroup['rows'] = !workspaceId || !stored ? [] : evidenceSources.filter(source => stored.limits[source] !== defaultAgeHours[source]).map(source => ({
        id: source, name: age[source], path: '/settings#evidence-age-limits',
        reset: () => {
            command.workspaceId = workspaceId;
            for (const field of evidenceSources) command[field] = field === source ? defaultAgeHours[field] : stored.limits[field];
            return command.execute();
        },
    }));
    if (workspaceId && stored && (stored.limits.welcomeBackDays ?? defaultWelcomeBackDays) !== defaultWelcomeBackDays)
        rows.push({ id: 'welcome-back', name: welcomeBack.title, path: welcomeBackSettingPath, reset: () => {
            threshold.workspaceId = workspaceId;
            threshold.days = defaultWelcomeBackDays;
            return threshold.execute();
        } });
    return { id: 'evidence', scope: 'workspace', status, rows };
};

const useEquipmentChanges = (workspaceId?: Guid): SettingChangeGroup => {
    const { equipment } = useTranslation(workspaceSettingsText);
    const [query] = EquipmentWarningsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [command] = SetEquipmentWarnings.use();
    const status = workspaceId ? settingReadStatus(query) : undefined;
    const stored = status === 'ready' && workspaceSetting(query.data, workspaceId);
    const group: SettingChangeGroup = { id: 'equipment', scope: 'workspace', status, rows: [] };
    if (!workspaceId || !stored) return group;

    const path = '/settings#group-run-equipment-warnings';
    const defaults = defaultEquipmentAuditPreferences;
    const save = (repairThreshold: number, enchantSlots: number[]) => {
        command.workspaceId = workspaceId;
        command.repairThreshold = repairThreshold;
        command.enchantSlots = enchantSlots;
        command.onlyIfUnset = false;
        return command.execute();
    };
    if (stored.repairThreshold !== defaults.repairThreshold) group.rows.push({
        id: 'repair', name: equipment.repair, path, reset: () => save(defaults.repairThreshold, stored.enchantSlots),
    });
    if (stored.enchantSlots.length > 0) group.rows.push({
        id: 'enchants', name: equipment.enchants, path, reset: () => save(stored.repairThreshold, [...defaults.enchantSlots]),
    });
    return group;
};

export const useWorkspaceChanges = (workspaceId?: Guid): SettingChangeGroup[] => [
    useDisplayChanges(workspaceId), useEvidenceChanges(workspaceId), useEquipmentChanges(workspaceId),
];
