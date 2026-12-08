// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { MatrixRecipe } from '../../Matrix/Overview/Overview';
import type { MarkRecipeKnown } from './MarkKnown';

/** Which recipe has its sources open, and the outcome of marking a recipe as known. */
export class RecipeTableViewModel {
    sourceRecipeId: number | undefined = undefined;
    feedback = idleFeedback();

    toggleSources(recipeId: number) {
        this.sourceRecipeId = this.sourceRecipeId === recipeId ? undefined : recipeId;
    }

    mark(command: MarkRecipeKnown, recipe: MatrixRecipe, failure: string) {
        return performCommand(this.feedback, () => {
            command.characterId = recipe.characterId;
            command.recipeId = recipe.recipeId;
            return command.execute();
        }, failure);
    }
}
