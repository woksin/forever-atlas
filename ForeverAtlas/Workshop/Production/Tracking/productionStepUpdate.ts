// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { SetProductionPlanStep } from './Tracking';

type StepCommand = Pick<SetProductionPlanStep, 'execute'>;
type StepValues = (values: { workspaceId: Guid; planId: Guid; revision: Guid; stepIndex: number; isCompleted: boolean }) => void;

/** Binds the step-completion command to one saved plan revision; the result sends a step's new completion state. */
export const productionStepUpdate = (command: StepCommand, setValues: StepValues,
    plan: { workspaceId: Guid; planId: Guid; revision: Guid }) =>
    (stepIndex: number, isCompleted: boolean) => {
        setValues({ ...plan, stepIndex, isCompleted });
        return command.execute();
    };
