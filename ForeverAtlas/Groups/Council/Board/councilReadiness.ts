import { defineTranslations } from '@cratis/arc/localization';
import { fillTemplate } from '../../../Localization/fillTemplate.ts';
import type { CouncilBoard } from './CouncilBoard';

const soonDays = 7;

export const councilRequestText = defineTranslations('en', {
    request: 'Please send me a current loot profile for the loot council. In Forever Atlas, open Progression, choose Share loot profile for your character, and send me the file you save.',
    names: 'Missing or expired: {names}',
}, {
    nb: {
        request: 'Send meg en oppdatert bytteprofil til bytterådet. Åpne Fremdrift i Forever Atlas, velg Del bytteprofil for karakteren din, og send meg filen du lagrer.',
        names: 'Mangler eller er utløpt: {names}',
    },
});

/**
 * Places each member in exactly one state. The server decides what has expired; only the seven-day notice is worked
 * out here, in UTC days like the server's. A profile that expires soon is still ready.
 */
export const councilReadiness = ({ members, profiles }: Pick<CouncilBoard, 'members' | 'profiles'>, now: Date) => {
    const lastSoonDay = new Date(now.getTime() + soonDays * 86_400_000).toISOString().slice(0, 10);
    const withProfile = new Set(profiles.map(row => row.memberId.toString()));
    const ready = profiles.filter(row => !row.expired);
    return {
        missing: members.filter(row => !withProfile.has(row.id.toString())),
        expired: profiles.filter(row => row.expired),
        expiring: ready.filter(row => row.validUntil <= lastSoonDay),
        current: ready.filter(row => row.validUntil > lastSoonDay),
    };
};

/** The message to copy. Member labels are private, so they are only in it when the caller passes them. */
export const councilRequest = (locale: string, labels: string[] = []): string => {
    const text = councilRequestText.forLocale(locale);
    return labels.length ? `${text.request}\n${fillTemplate(text.names, { names: labels.join(', ') })}` : text.request;
};
