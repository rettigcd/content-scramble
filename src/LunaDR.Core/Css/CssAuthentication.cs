// Written by the clean side, from docs/spec.md. ICssDrive is in ICssDrive.cs (supplied finished).

namespace LunaDR.Core.Css;

public static class CssAuthentication {
	/// <summary>
	/// Runs the CSS handshake with a drive, then reads the disc key, which makes the drive allow reading scrambled sectors (spec 5).
	/// Returns the 5-byte bus key. Throws <see cref="IOException"/> if the drive refuses.
	/// </summary>
	public static byte[] Unlock(ICssDrive drive) {
		int agid = StartSession(drive);
		try {
			// Step 2: the host's challenge, sent in wire order (reversed).
			byte[] hostChallenge = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9];
			drive.SendChallenge(agid, Reversed(hostChallenge));
			throw new NotImplementedException("Unlock steps 2 to 7 come in stage 5.");
		} catch {
			try {
				drive.EndSession(agid);
			} catch (IOException) {
			}
			throw;
		}
	}

	/// <summary>
	/// The authentication cipher (spec 4): turns a 10-byte <paramref name="challenge"/> into a 5-byte key, written to <paramref name="key"/>.
	/// <paramref name="keyType"/>: 0 = key 1, 1 = key 2, 2 = bus key. <paramref name="variant"/>: 0..31.
	/// </summary>
	public static void CryptKey(int keyType, int variant, ReadOnlySpan<byte> challenge, Span<byte> key) {
		ReadOnlySpan<byte> order = keyType switch {
			0 => Key1Order,
			1 => Key2Order,
			2 => BusKeyOrder,
			_ => throw new ArgumentOutOfRangeException(nameof(keyType)),
		};
		Span<byte> shuffled = stackalloc byte[10];
		for (int i = 0; i < 10; i++) shuffled[i] = challenge[order[i]];
		CssParts.CryptKeyFromShuffled(keyType, variant, shuffled, key);
	}

	// Spec 4.1: the challenge orders, s[i] = challenge[order[i]].
	// Each was found by trying all 10! orderings against that key type's 64 CryptKey vectors; exactly one fits each (see docs/log.md).
	private static ReadOnlySpan<byte> Key1Order => [1, 3, 0, 7, 5, 2, 9, 6, 4, 8];
	private static ReadOnlySpan<byte> Key2Order => [6, 1, 9, 3, 8, 5, 7, 4, 0, 2];
	private static ReadOnlySpan<byte> BusKeyOrder => [4, 0, 3, 5, 7, 2, 8, 6, 1, 9];

	/// <summary>
	/// Spec 5, step 1: starts a session.
	/// If no AGID is free, ends sessions 0..3 in turn, retrying after each, and rethrows the first failure if none frees one.
	/// </summary>
	private static int StartSession(ICssDrive drive) {
		try {
			return drive.StartSession();
		} catch (IOException) {
			for (int agid = 0; agid < 4; agid++) {
				try {
					drive.EndSession(agid);
				} catch (IOException) {
				}
				try {
					return drive.StartSession();
				} catch (IOException) {
				}
			}
			throw;   // the original IOException from the first StartSession
		}
	}

	/// <summary>A copy of <paramref name="bytes"/> in reverse order (host order to wire order and back, spec 5).</summary>
	private static byte[] Reversed(ReadOnlySpan<byte> bytes) {
		var copy = bytes.ToArray();
		Array.Reverse(copy);
		return copy;
	}
}
