// To be written by the clean side, from docs/spec.md. SectorSize and IsScrambled are in Css.Sector.cs (supplied finished).

namespace LunaDR.Core.Css;

public static partial class Css {
	/// <summary>
	/// Descrambles one sector in place with the title key, and clears its scrambling bits (spec 2).
	/// A sector whose scrambling bits are already clear is left untouched.
	/// </summary>
	public static void Unscramble(CssKey key, Span<byte> sector) {
		if (sector.Length < SectorSize) throw new ArgumentException($"A sector is {SectorSize} bytes.", nameof(sector));
		if ((sector[0x14] & 0x30) == 0) return;
		Span<byte> keystream = stackalloc byte[SectorSize - 0x80];
		CssParts.Keystream(key, sector.Slice(0x54, 5), keystream);
		for (int n = 0x80; n < SectorSize; n++) sector[n] = (byte)(CssParts.Substitute(sector[n]) ^ keystream[n - 0x80]);
		sector[0x14] &= 0xCF;
	}

	/// <summary>
	/// Tries to find the title key from one scrambled sector alone, by guessing 10 bytes of its plaintext from a repeating pattern
	/// just before offset 0x80 (spec 3). Returns the key, or null.
	/// </summary>
	public static CssKey? AttackPattern(ReadOnlySpan<byte> sector) {
		if (CssParts.GuessPlaintextStart(sector) is not int start) return null;
		// The guess is the 10 sector bytes from start, even when they run past 0x7F into the scrambled bytes (spec 3, read literally; confirmed
		// by the owner, see docs/log.md).
		// So very short patterns usually give no key, which is expected.
		return CssParts.RecoverKey(sector.Slice(0x80, 10), sector.Slice(start, 10), sector.Slice(0x54, 5));
	}
}
