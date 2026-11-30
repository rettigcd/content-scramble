# css-lib: working instructions (clean side)

This repository is the clean side of a clean-room rewrite: you write CSS (the DVD Content Scramble System) code from a specification,
without ever seeing an existing implementation. Read this file first; the rules below matter more than finishing quickly.

## The task
Implement the stubs in `src/LunaDR.Core/Css/` (`Css.cs`, `CssAuthentication.cs`, `CssParts.cs`) so that every test in `tests/LunaDR.Css.SpecTests` passes.
- [docs/spec.md](docs/spec.md) says what each function and part does. It is the only description you get.
- Build in the order of spec.md's "Build order", one stage at a time: `dotnet test css-lib.slnx --filter Stage=2.Unscramble`, and so on.
- `CssKey.cs`, `ICssDrive.cs` and `Css.Sector.cs` are supplied finished: do not change them. Do not change the tests or the vector files either;
	if one looks wrong, write down why in `docs/log.md` and stop for the owner.
- Public signatures must stay exactly as in the stubs (the finished files are copied into another program).

## The wall (do not break it)
- **Do not open, read or search anything outside this folder**, in particular the sibling folders next to it (such as `../LunaDR`).
- **Do not look at any existing CSS implementation**, in any language or form: no libdvdcss, css-auth, DeCSS, DeCSSplus, VobDec, libdvdread/libdvdnav
	CSS code, VLC, HandBrake, MakeMKV, or any other. Do not search the web or code sites for them, and do not use what you may remember of them.
- **Only these outside pages may be read**, as cited in spec.md: Hannum's "A Mathematical Description of the CSS Cipher" page,
	Stevenson's "Cryptanalysis of Contents Scrambling System" page, and the Crypto-IT CSS page.
	Do not browse the rest of Touretzky's Gallery: it also hosts implementations.
- If you are unsure whether something is allowed, do not use it; write the question in `docs/log.md` and ask the owner.

## How work is done
- Everything is C# / .NET. Build: `dotnet build css-lib.slnx`. Tests: `dotnet test css-lib.slnx`.
- **Commit often**, with clear messages: each part as it starts passing its tests, and your working notes. Never squash, rebase, amend pushed work or force-push:
	this repository's history is the record that the code was written from the spec.
- Keep `docs/log.md` as an append-only log: each entry starts with `## yyyy-MM-dd HH:mm` (local time) and says what you did, what you tried
	that did not work, and how you found each answer (for example, the search for the challenge orders of spec 4.1).

## Formatting (owner's rules)
- Windows line endings (CRLF). Indent with tabs (tab width 4).
- Open braces go at the end of the line that starts the block (`if (x) {`, `class Foo {`, `} else {`), never on a line by themselves.
	The rules are in [.editorconfig](.editorconfig); after editing, run `dotnet format whitespace css-lib.slnx`.
- Comments and `<summary>` docs: wrap at up to ~140 characters, and start each new sentence on a new line.
