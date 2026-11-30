// Spec 4.1: for each key type, try all 10! orderings and keep those that reproduce all 64 vectors.
using LunaDR.Core.Css;
var vectors = File.ReadLines(args[0]).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'))
	.Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
for (int kt = 0; kt < 3; kt++) {
	var vs = vectors.Where(v => int.Parse(v[0]) == kt)
		.Select(v => (Variant: int.Parse(v[1]), Challenge: Convert.FromHexString(v[2]), Key: Convert.FromHexString(v[3]))).ToArray();
	var found = new System.Collections.Concurrent.ConcurrentBag<string>();
	// Parallel over the first position; permute the remaining nine.
	Parallel.For(0, 10, first => {
		var order = new int[10]; order[0] = first;
		var rest = Enumerable.Range(0, 10).Where(i => i != first).ToArray();
		var s = new byte[10]; var key = new byte[5];
		void Permute(int k) {
			if (k == rest.Length) {
				for (int i = 0; i < 9; i++) order[i + 1] = rest[i];
				foreach (var v in vs) {
					for (int i = 0; i < 10; i++) s[i] = v.Challenge[order[i]];
					CssParts.CryptKeyFromShuffled(kt, v.Variant, s, key);
					if (!key.AsSpan().SequenceEqual(v.Key)) return;
				}
				found.Add(string.Join(", ", order));
				return;
			}
			for (int i = k; i < rest.Length; i++) {
				(rest[k], rest[i]) = (rest[i], rest[k]);
				Permute(k + 1);
				(rest[k], rest[i]) = (rest[i], rest[k]);
			}
		}
		Permute(0);
	});
	Console.WriteLine($"key type {kt}: {vs.Length} vectors, {found.Count} order(s): {string.Join(" | ", found)}");
}
