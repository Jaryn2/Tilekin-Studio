using System;
using System.Collections.Generic;
using System.Linq;
using static Tilekin.Connections;
namespace Tilekin
{
    public sealed partial class Loom
    {
        // Indexed silhouettes. Dots are transparent, digits pick ramp stops and letters pick leaf or bark tones.
        static readonly string[][] Glyphs = new[]{
            "..55../.5355./..55.b/a.bba./.aba../..a...",
            ".4.44./45334./.322../..a.b./baaab./..a...",
            "4.5.4/54443/43332/.222./..a.b/b.aa./.aa..",
            "4.5.4/33433/.545./.232./b.a.b/.bab./..a..",
            ".44../45544/45234/.334./..ab./.aa..",
            "5...5/44.44/.353./44344/3.a.3/.bab.",
            ".343./45343/43243/.232./b.a../.aaa./..a..",
            "...4.../.43534./..454../bbabaac/abccaaa/.aaaaa.",
            "...5../.4.435/..434./44.3.4/.4333./..32../.22...",
            "..5.../4.4.4./3.3.4./343.3./.333../.232../..2...",
            ".44.5./.4344./54.3../43a34./..a.2./.a....",
            "..454../.34343./..232../b..a..c/.abaac./..aaa../...a...",
            "...5.../.4.4.4./..34.3./4.23.34/.32332./..111..",
            "....45/...443/.44332/45332./3322../21....",
            ".....54/44..543/433.32./.232.../...2.../..11...",
            "..44../.543../.432.4/4432.3/233232/.2322./..32../.1111.",
            "..333../.45334./3523532/1111111/..454../..343../.11111.",
            "..43../.4323./.3242./.4323./.2232./..54../..43../.1111.",
            "...4433/.454332/433222./.12244./443332./.1222..",
            "..4.5../4.3.4.4/333.333/.33232./..322../.21112.",
            "......../..444.../.43332../.32221../..111...",
            "...444.../..45543../.4433332./.4333322./332222221/111111110",
            "....44../..44333./.4333222/3322221./11111...",
            "..444../.45253./4354422/3422321/2211111",
            "...5.../..542../..532.4/.452232/4353221/2242110/.11110.",
            "..111../.13432./1542542/1321431/1243431/.11111.",
            "...4.../...3.../..43.../..432.4/.4432.3/.432232/3322211",
            ".4..5../454.542/4534532/2434532/.23232./..211..",
            "44...45/544.444/.24442./.24542./452.245/44...44",
            ".5555./544443/401103/401103/.4223./.2121.",
            "..444../.54334./5432223/3322211/.21111./..111..",
            "...5.../..54.../4433344/.34332./..323../.3..23./2....2.",
            "....5..../...443.../..44332../...332.../..44322../.3443322./..33322../.3443322./332222211/...ttt.../...tut...",
            "...444.../..45544../.4544333./454433332/443334332/233333222/.2222211./..t.t.t../...tut.../...tut.../..ttutt..",
            "...454.../.454443../443333332/432332332/32a3t2321/3.atut.31/2.a.ut.2./..a.tu.../...ttu...",
            ".443.443./44.343.33/3.43t34.2/.32.t.22./.2..u..2./...tu..../...ut..../..tu...../..ut.....",
            "..454../.45443./.44333./4433332/3333322/.22222./...5.../...2.../...5.../...25..",
            "...4.../..443../..433../.44332./.43332./.43332./.33322./..222../...t.../...u...",
            "...454.../.4455433./454434433/.4433432./443343322/.3323322./..22t22../...tut.../...tut.../..ttutt..",
            "..t..u.../t.t..t.t./.tu.t..u./..t.tuu../..uttu.../....u...t/...tuttt./...tut.../..ttutt..",
            "...44.../.445443./45544332/44333332/23333221/.111111.",
            "...bb.../.bb4bcb./b4bc4baa/ccbcbb4a/abb4baaa/.aaaaaa.",
            "...2..3./4.434.2./.323.32./3.3422.3/.232223./..2112..",
            "....b.../..44a43./.4534332/43323232/33223221/.222221.",
            "..5.4../4.4.4.5/3434344/.34343./..232../...2.3./..32...",
            ".b.b.b./..bbb../.45443./.43332./..432../..32.../...2...",
            "...44.../.443344./43345443/34243432/23323232/.222221.",
            "...5.../.b454b./.b343b./b.343.b/bb232bb/.bbabb./..aaa..",
            "..111../...1.../.12221./.15451./.14541./.15451./.12221./..111..",
            "1444441/1433321/1343231/1334331/1323431/1233341/1111111",
            ".44444./4333332/1111111/4323232/4323232/1111111/3323222/.11111.",
            "1444441/4313132/4313132/4313132/4313132/4313132/1222221"
        }.Select(g => g.Split('/')).ToArray();

        void Scatter(int[] dst, Part p, int[] ramp, int key, int mask, int time)
        {
            int id = p.choice / 6, form = p.choice % 6;
            var glyph = Glyphs[id]; int used = 0;
            var centers = new List<int>();
            for (int attempt = 0; attempt < p.count * 6 && used < p.count; attempt++)
            {
                int h = Hash(key, attempt, p.seed);
                if (attempt == 0 && h % 100 >= p.density) return;
                int scale = Math.Max(3, n * (p.scale + (h / 103 % 21 - 10) * p.variation / 100) / 100);
                scale = Math.Min(n, scale);
                int x = scale / 2 + (h / 191) % Math.Max(1, n - scale + 1), y = scale / 2 + (h / 3209) % Math.Max(1, n - scale + 1);
                if (p.placement == Placement.Center) { x = y = n / 2; }
                if (p.placement == Placement.Top) y = scale / 2;
                if (p.placement == Placement.Bottom) y = n - 1 - (scale - 1) / 2;
                float distance = Distance(mask, x, y, out _, out _);
                if (p.placement == Placement.Interior && distance < scale / 2 + 1) continue;
                if (p.placement == Placement.Rim && distance > scale / 2 + 2) continue;
                if (d.road && distance < 1) continue;
                if (centers.Any(q => Math.Abs(q % n - x) < scale + p.spacing && Math.Abs(q / n - y) < scale + p.spacing)) continue;
                centers.Add(y * n + x); used++;
                int many = form == 1 ? 2 : form == 2 ? 3 : 1;
                for (int j = 0; j < many; j++)
                {
                    int w = Math.Max(2, many > 1 ? scale * 2 / 3 : form == 3 ? scale * 2 / 3 : scale);
                    int ht = Math.Max(2, many > 1 ? scale * 2 / 3 : form == 4 ? scale * 2 / 3 : scale);
                    int cx = x + (many == 1 ? 0 : j == 0 ? -scale / 5 : j == 1 ? scale / 5 : 0), cy = y + (many == 1 ? 0 : j == 2 ? -scale / 4 : scale / 7);
                    int angle = p.rotation + (form == 5 ? (h % 51) - 25 : 0);
                    double rad = angle * Math.PI / 180, cs = Math.Cos(rad), sn = Math.Sin(rad);
                    for (int b = -ht / 2; b < (ht + 1) / 2; b++)
                        for (int a = -w / 2; a < (w + 1) / 2; a++)
                        {
                            int u = (int)Math.Floor((a + (.5 - w % 2 * .5)) * cs + (b + (.5 - ht % 2 * .5)) * sn + w * .5);
                            int v = (int)Math.Floor((b + (.5 - ht % 2 * .5)) * cs - (a + (.5 - w % 2 * .5)) * sn + ht * .5);
                            if ((uint)u >= w || (uint)v >= ht) continue;
                            if (p.flip ^ (form == 5)) u = w - 1 - u;
                            string row = glyph[v * glyph.Length / ht];
                            char c = row[u * row.Length / w]; if (c == '.') continue;
                            int rgb = c == 'a' ? 0x245446 : c == 'b' ? 0x57ac46 : c == 'c' ? 0x9ad859 : c == 't' ? 0x5b3536 : c == 'u' ? 0xb77841 : ramp[c - '0'];
                            if (c > '9') rgb = Local(p, rgb);
                            if (form == 5) rgb = Palette.Mix(rgb, ramp[4], .17f);
                            int sway = d.animate && d.effect / 3 == 4 ? (int)Math.Round(Math.Sin(Phase(time) + cx) * d.amplitude * (1.0 - v / (double)ht)) : 0;
                            int xx = cx + a + sway, yy = cy + b;
                            if (xx >= 0 && xx < n && yy >= 0 && yy < n) Blend(dst, xx + yy * n, rgb, p.opacity);
                        }
                }
            }
        }
    }
}
