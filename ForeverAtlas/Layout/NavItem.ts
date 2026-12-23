// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { IconType } from 'react-icons';
import { NavGroup } from './NavGroup';

export interface NavItem {
    path: string;
    label: string;
    group: NavGroup;
    icon: IconType;
    /** Optional second key for the global go-to-page sequence. */
    shortcutKey?: string;
    /** Path of the sidebar item that contains this page; absent for the sidebar items themselves. */
    parent?: string;
    /** Milestone (spec §20) in which the screen ships; absent for screens that exist today. */
    milestone?: string;
    /** One honest line describing the planned scope (spec §15.3/§15.4). Required with milestone. */
    description?: string;
    /** Small muted tag shown at the end of the nav row. */
    tag?: string;
}
