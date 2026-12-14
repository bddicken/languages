using System.Runtime.CompilerServices;
using System.Text;

[module: SkipLocalsInit]

var runMs = int.Parse(args[0]);
var warmupMs = int.Parse(args[1]);
var inputPath = args[2];

var lines = File.ReadAllLines(inputPath);
var words = new byte[lines.Length][];
for (var i = 0; i < lines.Length; i++)
    words[i] = Encoding.UTF8.GetBytes(lines[i]);

Benchmark<int[]>.Run(() => Levenshtein(words), warmupMs);

var result = Benchmark<int[]>.Run(() => Levenshtein(words), runMs);

long sum = 0;
var arr = result!.Result;
for (var i = 0; i < arr.Length; i++)
    sum += arr[i];

var summedResult = new BenchmarkResult<long>(
    result.MeanMs,
    result.StdDevMs,
    result.MinMs,
    result.MaxMs,
    result.Runs,
    sum);

Console.WriteLine(summedResult);

return;

static int[] Levenshtein(byte[][] words)
{
    int n = words.Length;
    var distances = new int[(n * (n - 1)) / 2];
    int idx = 0;
    for (int i = 0; i < n; i++)
    {
        var wi = words[i];
        for (int j = i + 1; j < n; j++)
            distances[idx++] = LevenshteinDistance(wi, words[j]);
    }
    return distances;
}

// Strict O(min(m, n)) scalar Wagner-Fischer (no cross-call pre-allocation):
// Transformed score S(i, j) = i + j - D(i, j), 4-row register tiling.
[MethodImpl(MethodImplOptions.AggressiveOptimization)]
static unsafe int LevenshteinDistance(byte[] a, byte[] b)
{
    int m = a.Length, n = b.Length;
    if (m == 0) return n;
    if (n == 0) return m;
    if (m > n) { var t = a; a = b; b = t; int k = m; m = n; n = k; }

    int* row = stackalloc int[m + 1];
    new Span<int>(row, m + 1).Clear();
    fixed (byte* s1 = a)
    fixed (byte* s2 = b)
    {
        int i = 0;
        for (; i + 4 <= n; i += 4)
        {
            uint pack = *(uint*)(s2 + i);
            int c0 = (int)(pack & 0xFF);
            int c1 = (int)((pack >> 8) & 0xFF);
            int c2 = (int)((pack >> 16) & 0xFF);
            int c3 = (int)(pack >> 24);
            int d0 = 0, d1 = 0, d2 = 0, d3 = 0;
            int l0 = 0, l1 = 0, l2 = 0, l3 = 0;
            byte* p1 = s1;
            int* rp = row + 1, rEnd = row + m + 1;
            while (rp < rEnd)
            {
                int ch = *p1++;
                int u0 = *rp;

                int t0 = d0 + (ch == c0 ? 2 : 1);
                t0 = u0 > t0 ? u0 : t0;
                t0 = l0 > t0 ? l0 : t0;
                d0 = u0; l0 = t0;

                int t1 = d1 + (ch == c1 ? 2 : 1);
                t1 = t0 > t1 ? t0 : t1;
                t1 = l1 > t1 ? l1 : t1;
                d1 = t0; l1 = t1;

                int t2 = d2 + (ch == c2 ? 2 : 1);
                t2 = t1 > t2 ? t1 : t2;
                t2 = l2 > t2 ? l2 : t2;
                d2 = t1; l2 = t2;

                int t3 = d3 + (ch == c3 ? 2 : 1);
                t3 = t2 > t3 ? t2 : t3;
                t3 = l3 > t3 ? l3 : t3;
                d3 = t2; l3 = t3;

                *rp++ = t3;
            }
        }
        for (; i < n; i++)
        {
            int c0 = s2[i], d0 = 0, l0 = 0;
            for (int j = 1; j <= m; j++)
            {
                int u0 = row[j];
                int t0 = d0 + (s1[j - 1] == c0 ? 2 : 1);
                t0 = u0 > t0 ? u0 : t0;
                t0 = l0 > t0 ? l0 : t0;
                d0 = u0; l0 = t0;
                row[j] = t0;
            }
        }
    }
    return n + m - row[m];
}
