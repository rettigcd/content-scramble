// To be written by the clean side, from docs/spec.md. ICssDrive is in ICssDrive.cs (supplied finished).

namespace LunaDR.Core.Css;

public static class CssAuthentication {
	/// <summary>
	/// Runs the CSS handshake with a drive, then reads the disc key, which makes the drive allow reading scrambled sectors (spec 5).
	/// Returns the 5-byte bus key. Throws <see cref="IOException"/> if the drive refuses.
	/// </summary>
	public static byte[] Unlock(ICssDrive drive) => throw new NotImplementedException();

	/// <summary>
	/// The authentication cipher (spec 4): turns a 10-byte <paramref name="challenge"/> into a 5-byte key, written to <paramref name="key"/>.
	/// <paramref name="keyType"/>: 0 = key 1, 1 = key 2, 2 = bus key. <paramref name="variant"/>: 0..31.
	/// </summary>
	public static void CryptKey(int keyType, int variant, ReadOnlySpan<byte> challenge, Span<byte> key) => throw new NotImplementedException();
}
