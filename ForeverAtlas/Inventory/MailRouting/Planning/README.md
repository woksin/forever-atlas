# Mail planning

`MailPlanForWorkspace` composes the live workspace mail plan and adds destination estimates from existing capacity and item observations. `MailPlanView` uses each recipient's server-assessed status to group the sender rows; `MailCapacitySummary` explains the evidence separately from sender inventory age. The shared routing rules still supply the manual addon export, which does not check destination capacity. See [ADR 0166](../../../../docs/decisions/0166-mail-routing-capacity-guard.md).
