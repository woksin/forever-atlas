// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { KnownRecipesInWorkspace } from './Observing';

/** The per-recipe projection can catch up after the roster, so watch it independently. */
export const useRecipeRevision = (workspaceId: Guid): string => {
    const [recipes] = KnownRecipesInWorkspace.use({ workspaceId });
    return recipes.data.map(recipe => `${recipe.id}:${new Date(recipe.observedAt).getTime()}`).join('|');
};
