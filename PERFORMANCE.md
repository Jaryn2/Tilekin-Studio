# Classic sprite sheet performance

I tested the Classic C# generator that draws 64 tiles on each 128 × 128 sheet. A batch renders frame zero of all 12 built-in presets. These figures cover the generator alone. They exclude Unity startup, the editor UI, file exports and the Advanced renderer.

| Per batch of 12 sheets | Original (d154ca2) | Optimized | Reduction |
| --- | ---: | ---: | ---: |
| Median elapsed time | 7.386 ms | 5.044 ms | 31.7% |
| Managed bytes allocated on the rendering thread | 2,295,840 | 811,872 | 64.6% |

## What changed

Each sheet now reuses a pair of pixel buffers as it draws tiles. A full tile can skip its hidden background. I also precomputed the distances to edges and the spacing between vents in the animated rock patterns. These tables use a small amount of memory once per process. They hold geometry only, so a change to a seed, palette or frame still changes the generated artwork. Each public call returns its own pixel array.

## Reproduce the measurement

Run the following from the repository root with a .NET SDK that supports the net8.0 target. For the baseline, copy the benchmarks directory into a clean checkout of [d154ca2](https://github.com/Jaryn2/Tilekin-Studio/commit/d154ca23bfe3177ae3eec6a90d2b6bf47e4ee7eb) before running the same command. Use the same runtime for both versions.

    dotnet run --project benchmarks -c Release

I used Windows x64, SDK 10.0.401 and runtime 10.0.12 with DOTNET_ROLL_FORWARD=Major and DOTNET_TieredCompilation=0. I warmed up each process with 10 batches, then took 31 samples of 10 batches each. The table reports the median of three process medians. I ran the original first, reversed the order for the second pair and ran the original first for the third.

| Run | Original median | Optimized median |
| --- | ---: | ---: |
| 1 | 7.387 ms | 5.045 ms |
| 2 | 7.381 ms | 5.032 ms |
| 3 | 7.386 ms | 5.044 ms |

## Pixel checks

Outside the timed section, the benchmark renders every frame of the 12 presets and 768 extra configurations with different surfaces, borders, backdrops and trim. It checks each sheet against its 64 individual tiles, then compares a digest of all 1,878 sheets against the original output. The original and optimized versions matched. The existing tests and QA runs produced 747 identical files across both revisions.

These measurements describe steady-state work on this machine. Allocated bytes measure allocation traffic, not peak memory. Run the Unity editor tests separately before shipping a release.
