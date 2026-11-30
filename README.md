# css-lib

A clean-room implementation of CSS (the DVD Content Scramble System) for LunaDR, written from a specification only.

- **What to build:** the stubs in `src/LunaDR.Core/Css/`: `Css.Unscramble`, `Css.AttackPattern`, `CssAuthentication.CryptKey`, `CssAuthentication.Unlock`,
	and the `CssParts` parts they are built from.
- **How it is specified:** [docs/spec.md](docs/spec.md) (behavior, from cited public sources) and the tests in `tests/LunaDR.Css.SpecTests`
	(Given / When / Then, with known-answer vectors in `Vectors/`). Done means every test passes.
- **Rules:** [CLAUDE.md](CLAUDE.md). The most important one: never look at an existing CSS implementation, or at anything outside this folder.
- **Working notes:** [docs/log.md](docs/log.md).

Build: `dotnet build css-lib.slnx`. Test: `dotnet test css-lib.slnx`, or one stage at a time, e.g. `dotnet test css-lib.slnx --filter Stage=2.Unscramble`.
