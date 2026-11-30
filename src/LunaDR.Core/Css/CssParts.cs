// To be written by the clean side, from docs/spec.md ("Parts" in sections 2 to 4).

namespace LunaDR.Core.Css;

/// <summary>
/// The parts that Css and CssAuthentication are built from, public so the spec tests can check each part on its own.
/// (They become internal once the work is finished.)
/// </summary>
public static class CssParts {
	// ---- Descrambling (spec 2) ----

	/// <summary>The substitution P applied to each scrambled byte.</summary>
	public static byte Substitute(byte b) => throw new NotImplementedException();

	/// <summary>
	/// Fills <paramref name="keystream"/>[n] with the descrambling keystream byte for sector position 0x80 + n, for as many bytes as the span holds.
	/// <paramref name="seed"/> is the sector's 5 seed bytes (offsets 0x54..0x58).
	/// </summary>
	public static void Keystream(CssKey key, ReadOnlySpan<byte> seed, Span<byte> keystream) => throw new NotImplementedException();

	// ---- Title-key recovery (spec 3) ----

	/// <summary>The offset of the 10 bytes guessed to be the plaintext of 0x80..0x89, or null if the clear part has no usable pattern.</summary>
	public static int? GuessPlaintextStart(ReadOnlySpan<byte> sector) => throw new NotImplementedException();

	/// <summary>
	/// The key that descrambles the 10 <paramref name="scrambled"/> bytes (sector positions 0x80..0x89) to <paramref name="plain"/>,
	/// with the sector's 5 <paramref name="seed"/> bytes; null if no key does.
	/// </summary>
	public static CssKey? RecoverKey(ReadOnlySpan<byte> scrambled, ReadOnlySpan<byte> plain, ReadOnlySpan<byte> seed) => throw new NotImplementedException();

	// ---- The authentication cipher (spec 4) ----

	/// <summary>CryptKey after the challenge has been shuffled into the key type's order (spec 4.2 to 4.4); <paramref name="shuffled"/> is 10 bytes.</summary>
	public static void CryptKeyFromShuffled(int keyType, int variant, ReadOnlySpan<byte> shuffled, Span<byte> key) => throw new NotImplementedException();

	/// <summary>The variant byte c for a key type and a variant 0..31 (spec 4.2).</summary>
	public static byte VariantByte(int keyType, int variant) => throw new NotImplementedException();

	/// <summary>
	/// The 30-byte authentication keystream (spec 4.3) from the 5 <paramref name="seed"/> bytes (the second half of the shuffled challenge).
	/// <paramref name="keystream"/>[29] is the first byte made, [0] the last.
	/// </summary>
	public static void AuthKeystream(ReadOnlySpan<byte> seed, Span<byte> keystream) => throw new NotImplementedException();

	/// <summary>The byte function F (spec 4.4).</summary>
	public static byte AuthF(byte x) => throw new NotImplementedException();

	/// <summary>The byte function G (spec 4.4).</summary>
	public static byte AuthG(byte x) => throw new NotImplementedException();

	/// <summary>The byte function H (spec 4.4).</summary>
	public static byte AuthH(byte x) => throw new NotImplementedException();

	/// <summary>
	/// One round (spec 4.4): 5 <paramref name="input"/> bytes and that round's 5 <paramref name="keystream"/> bytes make 5 <paramref name="output"/> bytes.
	/// <paramref name="doubled"/>: the round applies H. <paramref name="fold"/>: finish with out[4] ^= out[0]. Output must not overlap input.
	/// </summary>
	public static void AuthRound(ReadOnlySpan<byte> input, ReadOnlySpan<byte> keystream, byte variantByte, bool doubled, bool fold, Span<byte> output)
		=> throw new NotImplementedException();
}
