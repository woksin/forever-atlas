// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { Link, type To } from 'react-router-dom';
import './SectionNav.css';
import { useCurrentInView } from './useCurrentInView';

export interface SectionLink {
    key: string;
    label: ReactNode;
    to: To;
}

/** The bar of links between the sections of one page. */
export const SectionNav = ({ label, active, sections }: { label: string; active: string; sections: SectionLink[] }) => {
    const menu = useCurrentInView();
    return (
        <nav ref={menu} className='section-nav-bar' aria-label={label}>
            <ul className='section-nav atlas-scroll-menu'>
                {sections.map(section => (
                    <li key={section.key}>
                        <Link to={section.to} className='section-nav__link' aria-current={section.key === active ? 'page' : undefined}>{section.label}</Link>
                    </li>
                ))}
            </ul>
        </nav>
    );
};
