# ADR 0300: Private character and session journal

**Status:** Implemented, unverified ([B-499](../product/BACKLOG.md)).

## Decision

Store up to 500 current notes per workspace on the workspace event stream. Each note has a stable ID, a character, text, and creation time; edits and pins have their own timestamps. Text is literal plain text, not Markdown or HTML, and capped at 4,000 characters. A note may have up to 10 tags of 32 characters each, a short activity label, and a reference to a recorded, non-sample farm session owned by the same character in the same workspace. Do not copy or edit the existing farm-session notes. A missing session does not make the journal note unreadable. Load Demo seeds one labelled synthetic note for the walkthrough; it is not game or Advisor evidence.

Record added, edited, deleted, pin-changed and restored events. The live workspace book supports the local character filter and text, tag, activity and character-name search. Show the most recently pinned note on the character detail page, the local Since last visit digest and the visual recap. The pin is independent of the recap period and never enters the copyable recap blocks. Record private before/after state for undo with the existing time window and newer-change guards. Recent changes shows the action and character, not private content. Undo restores the prior timestamps, tags and pin state, including for a deleted note.

## Privacy and portability

Only the private, loopback workspace backup endpoint opts in to `journalNotes`. A standalone restore rebinds the owner through the exported character mapping and rebinds a session when it is available in that same backup. Keep note text, activity and tags if a session cannot be restored. Selective merge reports the journal as omitted rather than copying private notes into another workspace. Backup/restore does not transfer edit history. Erasure registers all five note events as workspace-owned and workspace deletion clears the note and undo projections.

The note command payload is not audited. Do not register the journal in Advisor `Egress` or `ToolCatalog` (which supplies MCP capability names); do not add it to shared character, workspace search or digest evidence DTOs. The support bundle uses an allowlist of metadata and redacted log summaries, not workspace backups or event payloads. The only public presentation added is inside the local app; no new public or shareable export endpoint is introduced.
