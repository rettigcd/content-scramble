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

## 2026-11-30 13:44
- Spec 4.1, the challenge orders: wrote a throwaway console program (in my scratchpad, not in the repo) referencing LunaDR.Core.
	For each key type it reads that key type's 64 vectors from cryptkey.txt, tries all 10! orderings (parallel over the first position,
	in-place swap permutation of the other nine), shuffles each challenge with s[i] = challenge[order[i]], runs CssParts.CryptKeyFromShuffled,
	and keeps an ordering only if every vector gives its recorded key (stopping at the first mismatch). Took about 6 s in Release.
	Result, exactly one order per key type, as the spec says:
	- key type 0 (key 1): 1, 3, 0, 7, 5, 2, 9, 6, 4, 8
	- key type 1 (key 2): 6, 1, 9, 3, 8, 5, 7, 4, 0, 2
	- key type 2 (bus key): 4, 0, 3, 5, 7, 2, 8, 6, 1, 9
- Built them into CryptKey. All 225 tests of stage 4 pass, including CryptKey_KeyTypeMatchesAllItsVectors and the 192 vectors.

## 2026-11-30 13:45
- Stage 5.Unlock: wrote Unlock steps 2 to 7 (wire order reversed at every ICssDrive call; IOException when key 1 matches no variant;
	the existing wrapper ends the session on any failure). All 5 handshake tests pass first time.
- Full run: dotnet build is clean (no warnings) and all 296 spec tests pass.
- Open for the owner: the stage 3 question above about whether the plaintext guess may run past 0x7F.

## 2026-11-30 13:52
- Owner's answer to the stage 3 question: the literal reading is intended. The guess is the 10 bytes starting at 0x80 - (R/p)*p,
	even when that includes bytes from 0x80 on, so very short patterns usually give no key; that is expected. No code change;
	added a comment in Css.AttackPattern saying so. The question is closed.

## 2026-11-30 14:11
- Owner ran /code-review (5 nits) and asked me to fix 1, 2 and 3, and to leave 4 (only IOException is ignored from EndSession, as spec 5 says)
	and 5 (comment width) as they are. Fixes, all input checks the spec does not describe, added at the owner's request:
	1. Css.Unscramble throws ArgumentException for a sector shorter than 2048 bytes, before changing any byte.
	2. Unlock throws IOException (and so ends the session) if ReadKey1 does not return 5 bytes or ReadChallenge does not return 10.
	3. CssParts.VariantByte (and so CryptKeyFromShuffled and CryptKey) throws ArgumentOutOfRangeException for a variant outside 0..31.
- Checked each with a throwaway program (scratchpad, not in the repo): each throws the expected exception, the short sector is left
	untouched, and the session is ended. All 296 spec tests still pass.

## 2026-11-30 14:26
- Speed, at the owner's request: Substitute now looks up a 256-byte table, built on first use from the same equations.
	Compared with commit 7b6552e (scratchpad program): same for all 256 bytes and for 5000 random sectors; all 296 tests pass.
	Unscramble went from about 13.1 to 5.5 us per sector (Release).
- Tried in a prototype and left out: merging the keystream and substitution loops (about 4.8 us), since it would duplicate the cipher.

## 2026-11-30 14:27
- Speed, at the owner's request: RecoverKey now uses two tables, each built on first use: L's first 5 output bytes for all 2^16 starting values
	(512 KB), and the M solver as 5 x 256 entries to XOR together (10 KB), in place of 40 parity calculations per candidate.
	The byte-by-byte subtraction with carry became one 40-bit subtraction, which is the same thing.
- Compared with commit 7b6552e (scratchpad program): same result on 1000 inputs (500 with a key, 500 random with none); all 296 tests pass.
	A full search with no key went from about 2045 to 96 us (Release).
	In fresh processes, prototype builds of these two tables took about 0.9 ms each, including JIT (median of 15).

## 2026-11-30 16:13
- At the owner's request, before anything was pushed, changed the author and committer email of all 11 commits, and the tagger email of the
	handover tag, to the owner's personal address. This gave every commit a new hash.
	Nothing else changed: the file trees, names, dates, messages and order were compared before and after and are identical.
- Earlier entries and notes use the old hashes. Old -> new, oldest first:
	- 0487f03 -> 98a4c0e
	- 87f05ac -> 5326444
	- 52ff68f -> bd18dd9
	- 31f69a7 -> b31892a
	- a6faa37 -> 72dfed0
	- fb77552 -> 7f6bb37
	- d13d524 -> e7961ba
	- 8301f58 -> 321a977
	- 7b6552e -> 24ab229
	- 74fd1e8 -> 86bb628
	- 6542e82 -> 4597f67

## 2026-11-30 16:36
- At the owner's request, added the search program of spec 4.1 as evidence, in docs/evidence/ordersearch (not part of css-lib.slnx).
	The original scratchpad file was overwritten when its folder was reused for a later check, so this is a restored copy:
	Program.cs is the source as written in the working session at the time; the project file was rewritten with a relative path.
- Reran it on the current code and at commit 72dfed0 (the stage 4 parts, when CryptKey was still a stub with no orders in it).
	Both runs found exactly one order per key type, the same three as recorded above.
- To run it: dotnet run -c Release --project docs/evidence/ordersearch -- tests/LunaDR.Css.SpecTests/Vectors/cryptkey.txt
