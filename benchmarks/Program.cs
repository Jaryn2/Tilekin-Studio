using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Tilekin;

// Run outside Unity. Each batch renders one 128 x 128 sheet per Classic preset.
var forges = Enumerable.Range(0, Recipe.Presets.Length)
    .Select(i => new PixelForge(Recipe.Preset(i))).ToArray();
int Render()
{
    int sample = 0;
    foreach (var forge in forges) sample ^= forge.Sheet(0)[0];
    return sample;
}
int witness = 0;
for (int i = 0; i < 10; ++i) witness ^= Render();
const int batches = 10, samples = 31;
double[] times = new double[samples];
long[] bytes = new long[samples];
for (int i = 0; i < samples; ++i)
{
    long start = Stopwatch.GetTimestamp();
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int j = 0; j < batches; ++j) witness ^= Render();
    bytes[i] = (GC.GetAllocatedBytesForCurrentThread() - before) / batches;
    times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds / batches;
}
Array.Sort(times);
Array.Sort(bytes);
Console.WriteLine($"{forges.Length} sheets: {times[samples/2]:F3} ms, {bytes[samples/2]} bytes (median, {samples} samples)");
GC.KeepAlive(witness);

// Compare the entire output against a reference revision, independent of timing.
using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
int count = 0;
void Verify(Recipe recipe)
{
    var forge = new PixelForge(recipe);
    for (int frame = 0; frame < recipe.Frames; frame++)
    {
        var sheet = forge.Sheet(frame);
        hash.AppendData(MemoryMarshal.AsBytes(sheet.AsSpan()));
        count++;
        for (int cell = 0; cell < 64; ++cell)
        {
            var tile = forge.Tile(cell, frame);
            for (int y = 0; y < 16; ++y)
            {
                int offset = (cell / 8 * 16 + y) * 128 + cell % 8 * 16;
                if (!tile.AsSpan(y * 16, 16).SequenceEqual(sheet.AsSpan(offset, 16)))
                    throw new Exception($"Tile mismatch at cell {cell}, row {y}, frame {frame}");
            }
        }
    }
}
for (int i = 0; i < forges.Length; i++) Verify(Recipe.Preset(i));
for (int i = 0; i < 24; ++i)
for (int j = 0; j < 8; ++j)
for (int flags = 0; flags < 4; ++flags)
    Verify(new Recipe { surface = i, ground = 23 - i, border = j, seed = int.MinValue + 8 * i + j,
        backdrop = (flags & 1) != 0, trim = (flags & 2) != 0, detail = (i + j) % 12,
        density = 100, roughness = 100, depth = 1 + j % 5, animate = true });
string digest = Convert.ToHexString(hash.GetHashAndReset());
Console.WriteLine($"{count} sheets: {digest}");
// Original generator at d154ca2, little-endian 32-bit RGB and transparency values.
if (BitConverter.IsLittleEndian && digest != "E2C3E28297740FF37411F849680E789F53F53850DBA4322765EF237E5526C854")
    throw new Exception("Classic output differs from the reference. Check any intentional artwork edits.");
