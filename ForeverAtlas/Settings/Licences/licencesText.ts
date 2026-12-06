// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const licencesText = defineTranslations('en', {
    title: 'Licences',
    back: 'Back to settings',
    libraries: 'Bundled libraries',
    libraryNote: 'App libraries and assets. See the dependency inventories shipped with each release for transitive dependencies. The Forever Atlas addon bundles no third-party Lua libraries.',
    upstream: 'Data sources and upstream addons',
    upstreamNote: 'These projects are credited for file formats, player observations or optional interfaces. Their addon code, assets and databases are not bundled. The MIT licence for AllTheThings code does not establish redistribution rights for the ATT item-source database, which is not shipped.',
    unknown: 'Licence not verified',
}, {
    nb: {
        title: 'Lisenser',
        back: 'Tilbake til innstillinger',
        libraries: 'Medfølgende biblioteker',
        libraryNote: 'Biblioteker og ressurser i appen. Se avhengighetsoversikten som følger med hver utgivelse for indirekte avhengigheter. Forever Atlas-tillegget leveres uten tredjepartsbiblioteker for Lua.',
        upstream: 'Datakilder og tillegg fra andre utviklere',
        upstreamNote: 'Disse prosjektene krediteres for filformater, spillerobservasjoner eller valgfrie grensesnitt. Tilleggskode, ressurser og databaser fra prosjektene følger ikke med. MIT-lisensen for AllTheThings-koden avklarer ikke retten til å distribuere ATT-databasen over gjenstandskilder. Databasen følger ikke med.',
        unknown: 'Lisens ikke verifisert',
    },
});
