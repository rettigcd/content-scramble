# Log

Append-only working notes of the clean side. Newest entries at the bottom. See [CLAUDE.md](../CLAUDE.md) for the rules.

## 2026-11-30 13:41
- Read CLAUDE.md, docs/spec.md, the stubs and all spec tests.
- Stage 0.Given: ran it before changing anything; all 15 tests pass with the supplied contract types.
- Stage 1.UnlockErrors: wrote Unlock's session start (spec 5 step 1: on IOException end AGIDs 0..3 in turn, retrying StartSession after each,
	and rethrow the first failure if none works) and the "end the session and rethrow" wrapper around the later steps.
	The later steps stop after sending the host's challenge (in wire order) until stage 5. All 3 tests pass first time.

## 2026-11-30 13:42
- Stage 2.Unscramble: wrote Substitute (P, straight from the equations), Keystream (steps 2 and 3, with the register steps as
	internal helpers StepL/StepM for reuse in stage 3) and Unscramble (steps 1, 4, 5). All 31 tests pass first time, including the 12 vectors.
