using System;
using UnityEngine;

namespace Tilekin.Editor
{
    // With different speeds, a map no longer repeats after one sheet cycle.
    // Reuse one texture and the same work buffers for the entire preview.
    internal sealed class VariableSpeedPreview
    {
        readonly float[] speeds = new float[Patch.Width * Patch.Height];
        readonly int[] starts = new int[Patch.Width * Patch.Height];
        readonly int[][] cells = new int[Patch.Width * Patch.Height][];
        readonly int[] lengths=new int[Patch.Width * Patch.Height];
        readonly int[] sequence;
        readonly Func<int,int[]> sheet;
        readonly Patch patch;
        readonly Blueprint design;
        readonly int seed;
        int[] pixels;
        Color32[] colors;
        bool changed;
        double next;
        Texture2D texture;

        public VariableSpeedPreview(Patch patch, Func<int,int[]> sheet, int[] sequence,
            int seed, int fps, int variation, bool syncStart, Blueprint design = null)
        {
            this.patch = patch;
            this.sheet = sheet;
            this.sequence = sequence;
            this.seed = seed;
            this.design = design;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = i % Patch.Width, y = i / Patch.Width;
                speeds[i] = MotionCells.Rate(fps, variation, x, y, 0, seed);
                var timing=design?.tools;
                lengths[i]=sequence.Length+(timing?.Pause(x,y,seed,sequence.Length)??0);
                starts[i] = timing!=null ? timing.Start(x,y,0,seed,lengths[i],syncStart) :
                    syncStart ? 0 : MotionCells.Offset(x, y, 0, seed, sequence.Length);
                if(timing!=null && Connections.Hash(x,y,seed^411)%100>=timing.chance)
                {starts[i]=0;speeds[i]=0;}
            }
            Advance(0);
        }

        public bool Advance(double seconds)
        {
            if (seconds < next) return false;
            next = seconds + 1.0 / 30;
            for (int i = 0; i < cells.Length; i++)
            {
                int tick = ((int)(seconds * speeds[i] % lengths[i]) + starts[i]) % lengths[i];
                var source = sheet(sequence[tick<sequence.Length?tick:0]);
                if (cells[i] == source) continue;
                cells[i] = source;
                changed = true;
            }
            return changed;
        }

        int[] At(int x, int y) => cells[y * Patch.Width + x];

        public Texture2D Draw()
        {
            if (!changed && texture) return texture;
            int width = Patch.Width * 16;
            pixels = design == null ? patch.Render(cells[0], seed, At, pixels) :
                Loom.Preview(design, patch, cells[0], out width, At, pixels);
            if (!texture)
            {
                texture = TilesetExport.Texture(pixels, width);
                colors = new Color32[pixels.Length];
            }
            else
            {
                for (int y = 0; y < texture.height; y++)
                {
                    int dst = pixels.Length - (y + 1) * width;
                    for (int x = 0; x < width; x++)
                        colors[dst + x] = TilesetExport.ColorOf(pixels[y * width + x]);
                }
                texture.SetPixels32(colors);
                texture.Apply(false);
            }
            changed = false;
            return texture;
        }

        public void Release() { if (texture) UnityEngine.Object.DestroyImmediate(texture); }
    }
}
