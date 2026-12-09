// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AnchorHTMLAttributes, ReactNode, forwardRef } from 'react';
import { Link, LinkProps } from 'react-router-dom';
import './AtlasLink.css';

/** Visual treatment of an `AtlasLinkButton`; the values are the Components `Button` ones. */
export type AtlasLinkVariant = 'solid' | 'outline' | 'ghost' | 'link';

/** Semantic colour of an `AtlasLinkButton`; the values are the Components `Button` ones. */
export type AtlasLinkTone = 'neutral' | 'accent' | 'positive' | 'caution' | 'critical';

const joinClassNames = (...classNames: (string | undefined)[]) => classNames.filter(Boolean).join(' ') || undefined;

/**
 * Props of `AtlasLink`: either a router destination (`to`, with `state`, `replace` and the other react-router link
 * props) or an external `href`.
 */
export type AtlasLinkProps =
    | (LinkProps & { href?: undefined })
    | (Omit<AnchorHTMLAttributes<HTMLAnchorElement>, 'href'> & { href: string; to?: undefined });

const isExternal = (props: AtlasLinkProps): props is Omit<AnchorHTMLAttributes<HTMLAnchorElement>, 'href'> & { href: string; to?: undefined } =>
    props.href !== undefined;

/**
 * A link that navigates inside the app through the router (client-side, `state` and `onClick` intact), or leaves it
 * for an external `href`, rendered as `<a rel="noreferrer">`. Styled from the Components tokens.
 */
export const AtlasLink = forwardRef<HTMLAnchorElement, AtlasLinkProps>(function AtlasLink(props, ref) {
    if (isExternal(props)) {
        const { href, className, rel, ...anchor } = props;
        return <a {...anchor} ref={ref} href={href} rel={rel ?? 'noreferrer'} className={joinClassNames('atlas-link', className)} />;
    }

    const { className, ...link } = props;
    return <Link {...link} ref={ref} className={joinClassNames('atlas-link', className)} />;
});

/** Props of `AtlasLinkButton`: those of `AtlasLink` plus the Components button treatment. */
export type AtlasLinkButtonProps = AtlasLinkProps & {
    /** Visual treatment. Defaults to `solid`. */
    variant?: AtlasLinkVariant;
    /** Semantic colour. Omit for the familiar primary action. */
    tone?: AtlasLinkTone;
    /** Sizes the button. */
    size?: 'small' | 'normal' | 'large';
    /** Rendered before the label. */
    icon?: ReactNode;
};

/** A link that looks like a Components `Button` (it uses the button's classes and `data-*` presentation hooks). */
export const AtlasLinkButton = forwardRef<HTMLAnchorElement, AtlasLinkButtonProps>(function AtlasLinkButton(
    { variant = 'solid', tone, size = 'normal', icon, children, className, ...link }, ref) {
    const presentation = {
        className: joinClassNames('cratis-button', 'atlas-link-button', className),
        'data-variant': variant,
        'data-tone': tone,
        'data-size': size,
    };
    const content = <>
        {icon && <span className='cratis-button__icon' aria-hidden='true'>{icon}</span>}
        <span className='cratis-button__label'>{children}</span>
    </>;

    if (link.href !== undefined) {
        const { href, rel, ...anchor } = link as Extract<AtlasLinkProps, { href: string }>;
        return <a {...anchor} {...presentation} ref={ref} href={href} rel={rel ?? 'noreferrer'}>{content}</a>;
    }
    return <Link {...(link as LinkProps)} {...presentation} ref={ref}>{content}</Link>;
});
