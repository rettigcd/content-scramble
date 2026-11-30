// To be written by the clean side, from docs/spec.md ("Parts" in sections 2 to 4).

namespace LunaDR.Core.Css;

/// <summary>
/// The parts that Css and CssAuthentication are built from, public so the spec tests can check each part on its own.
/// (They become internal once the work is finished.)
/// </summary>
public static class CssParts {
	// ---- Descrambling (spec 2) ----

	/// <summary>The substitution P applied to each scrambled byte.</summary>
	public static byte Substitute(byte b) => SubstituteTable.P[b];

	/// <summary>P for all 256 byte values. In its own class so that it is built on first use.</summary>
	private static class SubstituteTable {
		public static readonly byte[] P = Build();

		private static byte[] Build() {
			var p = new byte[256];
			for (int b = 0; b < 256; b++) p[b] = ComputeSubstitute((byte)b);
			return p;
		}
	}

	/// <summary>P from its equations (spec 2).</summary>
	private static byte ComputeSubstitute(byte b) {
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
	public static int? GuessPlaintextStart(ReadOnlySpan<byte> sector) {
		int bestRun = 0, bestPeriod = 0;
		for (int p = 2; p <= 47; p++) {
			int run = 0;
			for (int i = p + 1; i < 128 && sector[0x7F - i] == sector[0x7F - i % p]; i++) run = i;
			if (run > bestRun) {
				bestRun = run;
				bestPeriod = p;
			}
		}
		if (bestRun <= 3 || bestRun / bestPeriod < 2) return null;
		return 0x80 - bestRun / bestPeriod * bestPeriod;
	}

	/// <summary>
	/// The key that descrambles the 10 <paramref name="scrambled"/> bytes (sector positions 0x80..0x89) to <paramref name="plain"/>,
	/// with the sector's 5 <paramref name="seed"/> bytes; null if no key does.
	/// </summary>
	public static CssKey? RecoverKey(ReadOnlySpan<byte> scrambled, ReadOnlySpan<byte> plain, ReadOnlySpan<byte> seed) {
		// Undo P: the ten keystream bytes.
		Span<byte> known = stackalloc byte[10];
		for (int i = 0; i < 10; i++) known[i] = (byte)(Substitute(scrambled[i]) ^ plain[i]);

		Span<byte> check = stackalloc byte[10];
		for (int free = 0; free < 1 << 16; free++) {
			// L's starting value: 16 free bits around the fixed 1 in bit 8.
			int l0 = (free & 0xFF) | 1 << 8 | (free >> 8) << 9;

			// Subtract L's output bytes (with carry) from the keystream: what is left are M's output bytes.
			ulong mOut = 0;
			int l = l0, carry = 0;
			for (int n = 0; n < MOutputBytes; n++) {
				l = StepL(l);
				int lOut = 0xFF & ~(l >> 9);
				int mByte = (known[n] - lOut - carry) & 0xFF;
				carry = (lOut + mByte + carry) >> 8;
				mOut |= (ulong)mByte << (8 * n);
			}

			// M follows from its output bytes; it must keep its fixed 1 in bit 21.
			if (SolveM(mOut) is not int m0 || (m0 & 1 << 21) == 0) continue;

			// Turn the starting values back into a key (reverse step 2), and check it against all ten keystream bytes.
			byte[] kPrime = [
				(byte)(l0 >> 9), (byte)l0,
				(byte)((m0 >> 16 & 0x1F) | (m0 >> 17 & 0xE0)), (byte)(m0 >> 8), (byte)m0,
			];
			var key = new CssKey(
				(byte)(ReverseBits(kPrime[0]) ^ seed[0]), (byte)(ReverseBits(kPrime[1]) ^ seed[1]), (byte)(ReverseBits(kPrime[2]) ^ seed[2]),
				(byte)(ReverseBits(kPrime[3]) ^ seed[3]), (byte)(ReverseBits(kPrime[4]) ^ seed[4]));
			Keystream(key, seed, check);
			if (check.SequenceEqual(known)) return key;
		}
		return null;
	}

	/// <summary>How many of M's output bytes are used to solve for M's 25-bit starting value.</summary>
	private const int MOutputBytes = 5;

	/// <summary>
	/// M is a linear register over GF(2), so its first <see cref="MOutputBytes"/> output bytes are a linear function of its starting value.
	/// This is that system of equations after Gauss-Jordan elimination: row r is solved by the parity of (outputs AND RowCombination[r]);
	/// if RowVariable[r] is a variable number (0..24), that parity is the variable's value, and if it is -1, the parity must be 0.
	/// </summary>
	private static readonly (ulong RowCombination, int RowVariable)[] MSolver = BuildMSolver();

	private static (ulong, int)[] BuildMSolver() {
		const int rows = 8 * MOutputBytes, vars = 25;
		var coef = new uint[rows];
		var combination = new ulong[rows];
		for (int j = 0; j < vars; j++) {
			int m = 1 << j;
			for (int n = 0; n < MOutputBytes; n++) {
				m = StepM(m);
				int outByte = m >> 17;
				for (int t = 0; t < 8; t++)
					if ((outByte >> t & 1) != 0) coef[8 * n + t] |= 1u << j;
			}
		}
		for (int r = 0; r < rows; r++) combination[r] = 1ul << r;

		var variable = new int[rows];
		Array.Fill(variable, -1);
		int pivotRow = 0;
		for (int j = 0; j < vars; j++) {
			int found = -1;
			for (int r = pivotRow; r < rows && found < 0; r++)
				if ((coef[r] >> j & 1) != 0) found = r;
			if (found < 0) throw new InvalidOperationException($"M's output bytes do not determine bit {j} of its starting value.");
			(coef[found], coef[pivotRow]) = (coef[pivotRow], coef[found]);
			(combination[found], combination[pivotRow]) = (combination[pivotRow], combination[found]);
			for (int r = 0; r < rows; r++) {
				if (r != pivotRow && (coef[r] >> j & 1) != 0) {
					coef[r] ^= coef[pivotRow];
					combination[r] ^= combination[pivotRow];
				}
			}
			variable[pivotRow] = j;
			pivotRow++;
		}
		var solver = new (ulong, int)[rows];
		for (int r = 0; r < rows; r++) solver[r] = (combination[r], variable[r]);
		return solver;
	}

	/// <summary>M's starting value from its first output bytes (byte n in bits 8n..8n+7), or null if no starting value gives them.</summary>
	private static int? SolveM(ulong outputs) {
		int m = 0;
		foreach (var (combination, variable) in MSolver) {
			int parity = System.Numerics.BitOperations.PopCount(outputs & combination) & 1;
			if (variable >= 0) m |= parity << variable;
			else if (parity != 0) return null;
		}
		return m;
	}

	// ---- The authentication cipher (spec 4) ----

	/// <summary>CryptKey after the challenge has been shuffled into the key type's order (spec 4.2 to 4.4); <paramref name="shuffled"/> is 10 bytes.</summary>
	public static void CryptKeyFromShuffled(int keyType, int variant, ReadOnlySpan<byte> shuffled, Span<byte> key) {
		byte c = VariantByte(keyType, variant);
		Span<byte> k = stackalloc byte[30];
		AuthKeystream(shuffled.Slice(5, 5), k);

		// Six rounds (spec 4.4, table): offsets 25, 20, ..., 0; rounds 3 and 4 are doubled; all but the last fold.
		Span<byte> a = stackalloc byte[5], b = stackalloc byte[5];
		shuffled[..5].CopyTo(a);
		for (int round = 1; round <= 6; round++) {
			int offset = 30 - 5 * round;
			AuthRound(a, k.Slice(offset, 5), c, doubled: round is 3 or 4, fold: round != 6, b);
			b.CopyTo(a);
		}
		a.CopyTo(key);
	}

	/// <summary>The variant byte c for a key type and a variant 0..31 (spec 4.2).</summary>
	public static byte VariantByte(int keyType, int variant) {
		ArgumentOutOfRangeException.ThrowIfNegative(variant);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(variant, 31);
		int v = keyType switch {
			0 => variant,
			1 => MoveBits(variant, [1, 2, 0, 4, 3]) ^ 0x0A,
			2 => MoveBits(variant, [3, 2, 4, 1, 0]) ^ 0x12,
			_ => throw new ArgumentOutOfRangeException(nameof(keyType)),
		};
		return (byte)MoveBits(v, [0, 2, 4, 5, 7]);
	}

	/// <summary>Moves bit i of <paramref name="value"/> to bit <paramref name="to"/>[i], for each i; other bits are dropped.</summary>
	private static int MoveBits(int value, ReadOnlySpan<int> to) {
		int result = 0;
		for (int i = 0; i < to.Length; i++) result |= ((value >> i) & 1) << to[i];
		return result;
	}

	/// <summary>
	/// The 30-byte authentication keystream (spec 4.3) from the 5 <paramref name="seed"/> bytes (the second half of the shuffled challenge).
	/// <paramref name="keystream"/>[29] is the first byte made, [0] the last.
	/// </summary>
	public static void AuthKeystream(ReadOnlySpan<byte> seed, Span<byte> keystream) {
		ReadOnlySpan<byte> authKey = [0xE2, 0xA3, 0x45, 0x10, 0xF4];
		Span<int> u = stackalloc int[5];
		for (int i = 0; i < 5; i++) u[i] = seed[i] ^ authKey[i];

		int regA = u[0] << 17 | u[1] << 9 | (u[2] & 0xF8) << 1 | 8 | (u[2] & 7);
		int regB = u[3] << 9 | 1 << 8 | u[4];
		int carry = 0;
		for (int n = 29; n >= 0; n--) {
			int value = 0;
			for (int bit = 0; bit < 8; bit++) {
				int a = (regA >> 24 ^ regA >> 21 ^ regA >> 20 ^ regA >> 12) & 1;
				regA = (regA << 1 | a) & 0x1FFFFFF;
				int b = (regB >> 16 ^ regB >> 2) & 1;
				regB = (regB << 1 | b) & 0x1FFFF;
				int t = (1 - b) + carry + (1 - a);
				value |= (t & 1) << bit;
				carry = t >> 1;
			}
			keystream[n] = (byte)value;
		}
	}

	/// <summary>The byte function F (spec 4.4).</summary>
	public static byte AuthF(byte x) {
		int x0 = x & 1, x1 = (x >> 1) & 1, x2 = (x >> 2) & 1, x3 = (x >> 3) & 1;
		int x4 = (x >> 4) & 1, x5 = (x >> 5) & 1, x6 = (x >> 6) & 1, x7 = (x >> 7) & 1;
		int y2 = (1 ^ (x0 & x1)) ^ x2;
		int y3 = (x0 | x1 | x2) ^ x3;
		int y6 = (1 ^ (x4 | x5)) ^ x6;
		int y7 = y6 ^ x7;
		return (byte)(x0 | x1 << 1 | y2 << 2 | y3 << 3 | x4 << 4 | x5 << 5 | y6 << 6 | y7 << 7);
	}

	/// <summary>The byte function G (spec 4.4).</summary>
	public static byte AuthG(byte x) {
		// z's bits 0..7 are x's bits 3, 2, 7, 6, 1, 0, 5, 4.
		ReadOnlySpan<int> from = [3, 2, 7, 6, 1, 0, 5, 4];
		int z = 0;
		for (int i = 0; i < 8; i++) z |= ((x >> from[i]) & 1) << i;
		return AuthF((byte)z);
	}

	/// <summary>The byte function H (spec 4.4).</summary>
	public static byte AuthH(byte x) => (byte)(x ^ (x >> 1 | x << 7));

	/// <summary>
	/// One round (spec 4.4): 5 <paramref name="input"/> bytes and that round's 5 <paramref name="keystream"/> bytes make 5 <paramref name="output"/> bytes.
	/// <paramref name="doubled"/>: the round applies H. <paramref name="fold"/>: finish with out[4] ^= out[0]. Output must not overlap input.
	/// </summary>
	public static void AuthRound(ReadOnlySpan<byte> input, ReadOnlySpan<byte> keystream, byte variantByte, bool doubled, bool fold, Span<byte> output) {
		for (int i = 0; i < 5; i++) {
			byte w = (byte)(AuthF((byte)(keystream[i] ^ input[i])) ^ variantByte);
			byte next = i < 4 ? input[i + 1] : (byte)0;
			byte o = (byte)(AuthG(w) ^ next);
			output[i] = doubled ? AuthH(o) : o;
		}
		if (fold) output[4] ^= output[0];
	}
}
