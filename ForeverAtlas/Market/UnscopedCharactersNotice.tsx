// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { Link } from 'react-router-dom';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { isMissingContext } from '../Onboarding/Setup/Mapping/needsCharacterMapping';
import { marketText } from './marketText';

export const UnscopedCharactersNotice = ({ workspaceId }: { workspaceId?: Guid }) => {
    const { unscoped: text } = useTranslation(marketText);
    const format = useMessageFormat();
    const [roster] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    // The directory query already excludes archived and linked-away characters.
    const count = roster.data.filter(character => !character.isDemo && isMissingContext(character.ruleset)).length;
    return workspaceId && count > 0 ? (
        <div role='alert'><Message severity='info' live={false}>
            {format.fill(text.notice, { count })} <Link to={`/settings?workspace=${workspaceId}#sources`}>{text.mapping}</Link>
        </Message></div>
    ) : null;
};
