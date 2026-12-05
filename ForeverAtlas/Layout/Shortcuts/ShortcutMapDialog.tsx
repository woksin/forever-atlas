// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { layoutText } from '../layoutText';
import { ShortcutList } from './ShortcutList';

export const ShortcutMapDialog = ({ onClose }: { onClose: () => void }) => {
    const { search, shortcuts } = useTranslation(layoutText);
    return (
        <Dialog title={shortcuts.title} buttons={null} dismissable initialFocus={DialogInitialFocus.Content}
            closeAriaLabel={search.close} onClose={onClose}>
            <ShortcutList />
        </Dialog>
    );
};
