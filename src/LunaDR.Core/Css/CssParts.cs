// To be written by the clean side, from docs/spec.md ("Parts" in sections 2 to 4).

namespace LunaDR.Core.Css;

/// <summary>
/// The parts that Css and CssAuthentication are built from, public so the spec tests can check each part on its own.
/// (They become internal once the work is finished.)
/// </summary>
public static class CssParts {
	// ---- Descrambling (spec 2) ----

	/// <summary>The substitution P applied to each scrambled byte.</summary>
	public static byte Substitute(byte b) {
		int a = b & 1, bb = (b >> 1) & 1, c = (b >> 2) & 1, d = (b >> 3) & 1;
		int e = (b >> 4) & 1, f = (b >> 5) & 1, g = (b >> 6) & 1, h = (b >> 7) & 1;
		int nab = 1 ^ (a & bb);
		int A = nab ^ d;
		int B = (1 ^ (e & f)) ^ g;
		int E = nab ^ c;
		int F = (1 ^ (e | f)) ^ h;
		int C = (1 ^ (A & B)) ^ f;
		int D = (1 ^ (A & B)) ^ bb;
		int G = (1 ^ (E & F)) ^ a;
		int H = (1 ^ (E | F)) ^ e;
		return (byte)(A | B << 1 | C << 2 | D << 3 | E << 4 | F << 5 | G << 6 | H << 7);
	}

	/// <summary>
	/// Fills <paramref name="keystream"/>[n] with the descrambling keystream byte for sector position 0x80 + n, for as many bytes as the span holds.
	/// <paramref name="seed"/> is the sector's 5 seed bytes (offsets 0x54..0x58).
	/// </summary>
	public static void Keystream(CssKey key, ReadOnlySpan<byte> seed, Span<byte> keystream) {
		// Step 2: mix the key with the seed bytes, bit-reversing each result.
		Span<int> k = stackalloc int[5];
		for (int n = 0; n < 5; n++) k[n] = ReverseBits((byte)(key[n] ^ seed[n]));

		// Step 3: the two registers.
		int l = k[1] | 1 << 8 | k[0] << 9;
		int m = k[4] | k[3] << 8 | (k[2] & 0x1F) << 16 | 1 << 21 | (k[2] & 0xE0) << 17;
		int x = 0;
		for (int n = 0; n < keystream.Length; n++) {
			l = StepL(l);
			m = StepM(m);
			x = (0xFF & ~(l >> 9)) + (m >> 17) + (x >> 8);
			keystream[n] = (byte)x;
		}
	}

	/// <summary>One step of the 17-bit register L (spec 2, step 3): shifts in 8 new bits; L's output byte is then bits 9..16.</summary>
	internal static int StepL(int l) {
		int t = l ^ (l >> 14);
		return ((l >> 8) ^ (t << 9) ^ (t << 12) ^ (t << 15)) & 0x1FFFF;
	}

	/// <summary>One step of the 25-bit register M (spec 2, step 3): shifts in 8 new bits; M's output byte is then bits 17..24.</summary>
	internal static int StepM(int m) {
		int t = m ^ (m >> 3) ^ (m >> 4) ^ (m >> 12);
		return ((m >> 8) ^ (t << 17)) & 0x1FFFFFF;
	}

	/// <summary>r(x): the byte with its 8 bits in reverse order (spec, Conventions).</summary>
	internal static byte ReverseBits(byte x) {
		int r = 0;
		for (int i = 0; i < 8; i++) r |= ((x >> i) & 1) << (7 - i);
		return (byte)r;
	}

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
