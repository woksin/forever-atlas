import { defineTranslations } from '@cratis/arc/localization';

export const syncedFolderText = defineTranslations('en', {
    warning: 'This workspace database is in a folder that appears to sync files. This setup is unsupported: file syncing can corrupt the database. Use workspace export and merge instead.',
    open: 'Open workspace export and merge',
    dismiss: 'Dismiss warning',
    routine: 'To work on another computer, export the workspace here and move just the JSON file. On the other computer, restore it if there is no copy, or preview and merge it into the existing workspace. Export again when switching back. Do not share the database itself.',
}, {
    nb: {
        warning: 'Arbeidsområdets database ligger i en mappe som ser ut til å synkronisere filer. Dette oppsettet støttes ikke: synkronisering kan skade databasen. Bruk eksport og fletting i stedet.',
        open: 'Åpne eksport og fletting av arbeidsområde',
        dismiss: 'Lukk advarselen',
        routine: 'Eksporter arbeidsområdet her og flytt bare JSON-filen når du skal bruke en annen datamaskin. Der kan du gjenopprette filen hvis det ikke finnes en kopi, eller forhåndsvise og flette den inn i det eksisterende arbeidsområdet. Eksporter på nytt når du bytter tilbake. Ikke del selve databasen.',
    },
});
