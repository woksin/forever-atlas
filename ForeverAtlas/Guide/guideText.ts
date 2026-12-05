// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const guideText = defineTranslations('en', {
    page: {
        title: 'Guide',
        demoPrefix: 'Demo workspace. ',
        goalsNotice: 'These goals belong to this workspace. Goal IDs have no verified mapping to mount journal IDs. Matching numbers, including fixture IDs, do not confirm or contradict manual progress.',
        loadingWorkspaces: 'Loading workspaces…',
        workspacesFailed: 'Workspaces could not be loaded.',
        chooseWorkspace: 'Choose or create a workspace to track goals.',
    },
}, {
    nb: {
        page: {
            title: 'Veiledning',
            demoPrefix: 'Demoarbeidsområde. ',
            goalsNotice: 'Disse målene tilhører dette arbeidsområdet. Mål-ID-er har ingen verifisert kobling til mount-journalens ID-er. Like tall, også fixture-ID-er, bekrefter eller motsier ikke manuell fremgang.',
            loadingWorkspaces: 'Laster inn arbeidsområder…',
            workspacesFailed: 'Arbeidsområdene kunne ikke lastes inn.',
            chooseWorkspace: 'Velg eller opprett et arbeidsområde for å følge mål.',
        },
    },
});
