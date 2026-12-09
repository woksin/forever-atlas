// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SetCommandValues } from '@cratis/arc.react/commands';
import { trackCommandMessages } from '../commandRun';
import type { CreatePrepWindow, ICreatePrepWindow } from './Creating/Creating';
import type { EditPrepWindow, IEditPrepWindow } from './Editing/Editing';

/** Owns the busy and refused state of creating or editing a prep window. */
export class PrepWindowFormViewModel {
    busy = false;
    errors: string[] = [];

    /** Edits the window when `editing`, otherwise creates it. Returns whether the command succeeded. */
    save(editing: boolean, values: ICreatePrepWindow & IEditPrepWindow,
        create: CreatePrepWindow, setCreate: SetCommandValues<ICreatePrepWindow>,
        edit: EditPrepWindow, setEdit: SetCommandValues<IEditPrepWindow>, failure: string) {
        return trackCommandMessages(this, () => {
            if (editing) {
                setEdit(values);
                return edit.execute();
            }
            setCreate(values);
            return create.execute();
        }, failure);
    }
}
