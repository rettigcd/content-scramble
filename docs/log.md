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

## 2026-11-30 13:43
- Stage 3.AttackPattern: wrote GuessPlaintextStart (R(p) as defined, p = 2..47, ties to the smallest p), RecoverKey and AttackPattern.
	All 17 tests pass first time, including the 10 vectors.
- RecoverKey: undo P to get 10 keystream bytes; for each of the 2^16 starting values of L (bit 8 fixed at 1), subtract L's output bytes
	with carry to get 5 of M's output bytes. M is linear over GF(2), so instead of deriving the inversion by hand, a Gauss-Jordan elimination
	(built once, from StepM applied to each of the 25 unit vectors) solves M's starting value from those 40 output bits, or rejects them
	as inconsistent. A candidate must have M bit 21 set, and the key from reversing step 2 must reproduce all 10 keystream bytes.
	I did not read [S]: the outline in spec 3 was enough.
- Question for the owner (not blocking): spec 3 says the guess is "the 10 bytes starting at 0x80 - (R/p)*p", which can be as late as 0x7C,
	so read literally the guess includes scrambled bytes from 0x80 on (e.g. the GuessPlaintextStart test that gives 0x7A).
	I implemented the literal wording and all vectors pass. Continuing the pattern instead (guess[i] = guess[i - period] past 0x7F) may be
	what was meant; please confirm which you want.

## 2026-11-30 13:44
- Stage 4 parts: wrote VariantByte, AuthKeystream, AuthF/AuthG/AuthH, AuthRound and CryptKeyFromShuffled from spec 4.2 to 4.4.
	All 29 part tests of stage 4 pass first time. Next: the search for the challenge orders (4.1).
