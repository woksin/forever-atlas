namespace ForeverAtlas.Workshop.Production;

/// <summary>The recipe inputs captured when the associated plan revision was computed.</summary>
[EventType("production-plan-step-inputs-recorded")]
public record ProductionPlanStepInputsRecorded(Guid Revision, PlanStepInput[] Inputs);

/// <summary>Units of one reagent consumed by a craft at its zero-based checklist index.</summary>
public record PlanStepInput(int StepIndex, int ItemId, long Quantity);
