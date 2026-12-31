// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const weaponSkillsText = defineTranslations('en', {
    title: 'Weapon, defense and other skills',
    method: 'Only visible lines outside recognized profession headings are shown. Skill reporting is unverified on WoW Forever.',
    synthetic: 'Synthetic observations — not game data. Try tracking “Sample axes”.',
    noSkills: 'No skill ranks observed yet. Import a fresh addon export with the skill groups open.',
    age: 'Observed {age}',
    line: '{name} — {rank} · {header}',
    track: 'Track weapon type',
    trackHelp: 'Use its trainer service name. Leave blank to stop tracking.',
    save: 'Save',
    failed: 'Could not save the tracked weapon type. Refresh the character and try again.',
    untrained: '{name} was listed as untrained by {trainer} {age}. This may have changed since the visit.',
    unknown: 'No retained trainer visit identifies {name} as untrained.',
}, {
    nb: {
        title: 'Våpen, forsvar og andre ferdigheter',
        method: 'Bare synlige ferdigheter utenfor gjenkjente yrkesgrupper vises. Ferdighetsdata er ikke verifisert på WoW Forever.',
        synthetic: 'Syntetiske observasjoner – ikke spilldata. Prøv å følge «Sample axes».',
        noSkills: 'Ingen ferdighetsnivåer er observert ennå. Importer en ny eksport fra tillegget med ferdighetsgruppene åpne.',
        age: 'Observert {age}',
        line: '{name} – {rank} · {header}',
        track: 'Følg våpentype',
        trackHelp: 'Bruk navnet fra trenerens liste. La feltet stå tomt for å slutte å følge våpentypen.',
        save: 'Lagre',
        failed: 'Kunne ikke lagre våpentypen. Oppdater karakteren og prøv igjen.',
        untrained: '{trainer} oppførte {name} som ikke lært {age}. Dette kan ha endret seg siden besøket.',
        unknown: 'Ingen lagrede trenerbesøk viser at {name} ikke er lært.',
    },
});
