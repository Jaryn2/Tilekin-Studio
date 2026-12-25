using System;
using System.Collections.Generic;
using System.Linq;

namespace Tilekin
{
    public static class PixelTools
    {
        public static Bitmap Blank(int n) => new Bitmap(n, Enumerable.Repeat(-1, n * n).ToArray());
        static int Index(int x, int y, int n, bool wrap)
        {
            if (wrap) return ((x % n + n) % n) + ((y % n + n) % n) * n;
            return (uint)x < n && (uint)y < n ? x + y * n : -1;
        }
        public static void Dab(Bitmap canvas, int x, int y, int rgb, int size, bool wrap, bool mx, bool my, Bitmap stamp = null)
        {
            int n = canvas.size;
            for (int i = 0; i < size; i++) for (int j = 0; j < size; j++)
                {
                    int c = stamp == null ? rgb : stamp.Sample(i, j, size);
                    if (stamp != null && c < 0) continue;
                    int u = x + i - size / 2, v = y + j - size / 2;
                    for (int a = 0; a <= (mx ? 1 : 0); a++) for (int b = 0; b <= (my ? 1 : 0); b++)
                        {
                            int k = Index(a == 0 ? u : n - 1 - u, b == 0 ? v : n - 1 - v, n, wrap);
                            if (k >= 0) canvas.pixels[k] = c;
                        }
                }
        }
        public static void Fill(Bitmap b, int x, int y, int c, bool wrap, bool replace)
        {
            int k = x + b.size * y; int old = b.pixels[k]; if (c == old) return;
            if (replace) { for (int i = 0; i < b.pixels.Length; i++) if (b.pixels[i] == old) b.pixels[i] = c; return; }
            var stack = new Stack<int>(); stack.Push(k);
            while (stack.Count > 0)
            {
                k = stack.Pop(); if (k < 0 || b.pixels[k] != old) continue;
                b.pixels[k] = c; x = k % b.size; y = k / b.size;
                stack.Push(Index(x - 1, y, b.size, wrap)); stack.Push(Index(x + 1, y, b.size, wrap));
                stack.Push(Index(x, y - 1, b.size, wrap)); stack.Push(Index(x, y + 1, b.size, wrap));
            }
        }
        public static void Transform(Bitmap b, bool horizontal, bool vertical, bool rotate)
        {
            var src = b.Copy(); int n = b.size;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int u = horizontal ? n - 1 - x : x, v = vertical ? n - 1 - y : y;
                    b.pixels[rotate ? n - 1 - v + u * n : u + v * n] = src.pixels[x + y * n];
                }
        }
        public static void Move(Bitmap b, int left, int top, int right, int bottom, int dx, int dy, bool wrap)
        {
            var src = b.Copy(); int n = b.size;
            for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++) b.pixels[x + y * n] = -1;
            for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++)
                {
                    int k = Index(x + dx, y + dy, n, wrap);
                    if (k >= 0) b.pixels[k] = src.pixels[x + n * y];
                }
        }
    }
}
