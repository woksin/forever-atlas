// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { GoalPreset } from './GoalPreset';

export const goalPresets = {
    [GoalPreset.LevelAlt]: {
        objective: 'progress',
        preferredKinds: ['collect-data', 'instance-cap'],
        steps: ['altImport', 'leveling'],
    },
    [GoalPreset.EarnGold]: {
        objective: 'liquid-gold',
        preferredKinds: ['sell', 'farm', 'market-deal'],
        steps: ['goldImport', 'auctionator', 'journalator'],
    },
    [GoalPreset.LevelProfessions]: {
        objective: 'progress',
        preferredKinds: ['profession-training', 'craft', 'cooldown'],
        steps: ['professionImport', 'professionMatrix', 'materialPrices'],
    },
    [GoalPreset.RaidReadiness]: {
        objective: 'progress',
        preferredKinds: ['gear-upgrade', 'timer', 'reminder'],
        steps: ['raidImport', 'lockoutImport', 'raidPrep'],
    },
    [GoalPreset.Collect]: {
        objective: 'balanced',
        preferredKinds: ['collect-data', 'farm', 'watch-alert'],
        steps: ['mountImport', 'collectionGuide'],
    },
} as const;

export const presetStepPaths = {
    altImport: '/settings#import-atlas',
    leveling: '/progression?tab=leveling',
    goldImport: '/settings#import-atlas',
    auctionator: '/market?tab=sources',
    journalator: '/settings#import-journalator',
    professionImport: '/settings#import-atlas',
    professionMatrix: '/professions',
    materialPrices: '/market?tab=sources',
    raidImport: '/settings#import-atlas',
    lockoutImport: '/settings#import-atlas',
    raidPrep: '/raid-prep',
    mountImport: '/settings#import-atlas',
    collectionGuide: '/guide',
} as const satisfies Record<(typeof goalPresets)[GoalPreset]['steps'][number], string>;
