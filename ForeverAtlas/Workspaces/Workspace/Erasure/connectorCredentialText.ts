import { defineTranslations } from '@cratis/arc/localization';

export const connectorCredentialText = defineTranslations('en', {
    heading: 'Connector erasure cleanup',
    help: 'Create a key so the Connector can clean up its own files when you erase this workspace. A new key replaces the previous one for this workspace.',
    create: 'Create cleanup key',
    revoke: 'Revoke cleanup key',
    key: 'Cleanup key',
    keyHelp: 'Copy this key to erasureCleanupCredential in your private connector.json, then restart Connector sync. Keep the key private; the app shows it only here.',
    hide: 'Hide key',
    revoked: 'Cleanup key revoked.',
    failed: 'The cleanup key could not be changed.',
}, {
    nb: {
        heading: 'Opprydding med Connector',
        help: 'Opprett en nøkkel slik at Connector kan rydde opp i sine egne filer når du sletter dette arbeidsområdet permanent. En ny nøkkel erstatter den forrige for dette arbeidsområdet.',
        create: 'Opprett oppryddingsnøkkel',
        revoke: 'Tilbakekall oppryddingsnøkkel',
        key: 'Oppryddingsnøkkel',
        keyHelp: 'Kopier nøkkelen til erasureCleanupCredential i din private connector.json, og start synkroniseringen med Connector på nytt. Hold nøkkelen privat. Appen viser den bare her.',
        hide: 'Skjul nøkkel',
        revoked: 'Oppryddingsnøkkelen er tilbakekalt.',
        failed: 'Oppryddingsnøkkelen kunne ikke endres.',
    },
});
