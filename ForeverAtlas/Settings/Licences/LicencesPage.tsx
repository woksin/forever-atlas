// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { AtlasLink } from '../../Design/AtlasLink';
import { bundledLibraries, upstreamAddons, type LicenceEntry } from './licenceInventory';
import { licencesText } from './licencesText';
import './LicencesPage.css';

export const licencesPath = '/settings/licences';

const LicenceList = ({ entries }: { entries: readonly LicenceEntry[] }) => {
    const text = useTranslation(licencesText);
    return <ul className='licences-page__list'>
        {entries.map(({ name, licence, href }) => <li key={name}>
            <AtlasLink href={href} target='_blank' rel='noopener noreferrer'>{name}</AtlasLink>{' — '}{licence ?? text.unknown}
        </li>)}
    </ul>;
};

export const LicencesPage = () => {
    const text = useTranslation(licencesText);
    return <div className='licences-page'>
        <div>
            <AtlasLink to='/settings#versions-updates'>{text.back}</AtlasLink>
            <h1 className='licences-page__title'>{text.title}</h1>
        </div>
        <section className='licences-page__section' aria-labelledby='bundled-licences'>
            <h2 className='licences-page__heading' id='bundled-licences'>{text.libraries}</h2>
            <p className='licences-page__note'>{text.libraryNote}</p>
            <LicenceList entries={bundledLibraries} />
        </section>
        <section className='licences-page__section' aria-labelledby='upstream-licences'>
            <h2 className='licences-page__heading' id='upstream-licences'>{text.upstream}</h2>
            <p className='licences-page__note'>{text.upstreamNote}</p>
            <LicenceList entries={upstreamAddons} />
        </section>
    </div>;
};
