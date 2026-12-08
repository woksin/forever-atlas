import { defineTranslations } from '@cratis/arc/localization';

export const sightingText = defineTranslations('en', {
    empty: 'No rare or elite sightings observed yet.',
    rare: 'Rare', rareelite: 'Rare elite', elite: 'Elite', worldboss: 'World boss',
    lastSeen: '{character} last saw this in {zone} at {time}.',
    respawnUnknown: 'Respawn window unknown: no supported personal kill evidence.',
}, {
    nb: {
        empty: 'Ingen sjeldne fiender eller elitefiender er observert ennå.',
        rare: 'Sjelden', rareelite: 'Sjelden elite', elite: 'Elite', worldboss: 'Verdensboss',
        lastSeen: '{character} så denne sist i {zone} kl. {time}.',
        respawnUnknown: 'Ukjent tid for gjenoppståelse: ingen støttede data om egne drap.',
    },
});
