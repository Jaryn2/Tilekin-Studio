using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tilekin
{
    /// <summary>Generates transient sprites without modifying the source assets. Call Apply on the main thread.</summary>
    [RequireComponent(typeof(Tilemap))]
    public sealed class SeasonPlayer : MonoBehaviour
    {
        public StudioDesign source;
        public TerrainBrush terrain, ground;
        public Season season = Season.Summer;
        public LightPhase lightPhase = LightPhase.Day;
        public bool automatic;
        [Min(4)] public float secondsPerDay = 120;
        public bool cycleSeasons;
        readonly List<Object> resources = new List<Object>();
        TerrainBrush current, under;
        float timer, blendTime, duration;
        sealed class Fade { public Texture2D tex; public Color32[] from,to,pixels; }
        readonly List<Fade> fades=new List<Fade>();
        void Blend(float alpha)
        {
            foreach(var fade in fades)
            {
                for(int i=0;i<fade.pixels.Length;i++)fade.pixels[i]=Color32.Lerp(fade.from[i],fade.to[i],alpha);
                fade.tex.SetPixels32(fade.pixels);fade.tex.Apply(false,alpha>=1);
            }
            if(alpha>=1)fades.Clear();
        }
        Season appliedSeason = Season.Summer;
        LightPhase appliedLight = LightPhase.Day;
        public TerrainBrush CurrentTerrain => current ? current : terrain;
        public TerrainBrush CurrentBase => under ? under : ground;
        public TerrainBrush At(Vector3 worldPosition)
        {
            var map = GetComponent<Tilemap>();
            return map.GetTile<TerrainBrush>(map.WorldToCell(worldPosition));
        }
        void Start() { if (source && terrain && (season != Season.Summer || lightPhase != LightPhase.Day)) Apply(season, lightPhase); }
        void Update()
        {
            if (!source || !terrain) return;
            if (appliedSeason != season || appliedLight != lightPhase) Apply(season, lightPhase);
            if(fades.Count>0) Blend(Mathf.Clamp01((Time.time-blendTime)/duration));
            if (!automatic) return;
            timer += Time.deltaTime; if (timer < secondsPerDay / 4) return;
            timer = 0;
            var next = (LightPhase)(((int)lightPhase + 1) % 4);
            Apply(cycleSeasons && next == LightPhase.Day ? (Season)(((int)season + 1) % 4) : season, next);
        }
        public static Tile.ColliderType Collider(Blueprint d) => d.collision == Collision.None ? Tile.ColliderType.None :
            d.collision == Collision.Polygon ? Tile.ColliderType.Sprite : Tile.ColliderType.Grid;

        public static List<Vector2[]> Trace(int[] pixels,int size)
        {
            // Coalesce identical horizontal spans. Multiple paths preserve
            // separate solids, holes and transparent corners without a hull.
            var paths=new List<Vector2[]>();
            var open=new Dictionary<int,Vector2[]>();
            float half=size*.5f;
            for(int y=0;y<size;y++)
            {
                var next=new Dictionary<int,Vector2[]>();
                for(int x=0;x<size;)
                {
                    if(pixels[x+y*size]<0){x++;continue;}
                    int left=x;while(x<size && pixels[x+y*size]>=0)x++;
                    int key=left*(size+1)+x;
                    if(!open.TryGetValue(key,out var path))
                    {
                        path=new[]{new Vector2(left-half,half-y),new Vector2(x-half,half-y),Vector2.zero,Vector2.zero};
                        paths.Add(path);
                    }
                    path[2]=new Vector2(x-half,half-y-1);path[3]=new Vector2(left-half,half-y-1);
                    next[key]=path;
                }
                open=next;
            }
            return paths;
        }
        public static Vector2[] Shape(Blueprint d, float unit)
        {
            var v = new Vector2[d.polygon.Length / 2];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector2(d.polygon[i * 2] - .5f, d.polygon[i * 2 + 1] - .5f) * unit;
            return v;
        }

        public static TerrainBrush Create(Blueprint d, bool background, TerrainBrush.Cell[] cells, PhysicsMaterial2D material = null)
        {
            var tile = ScriptableObject.CreateInstance<TerrainBrush>();
            tile.name = d.title + (background ? " Base" : " Brush");
            tile.cells = cells; tile.seed = d.seed; tile.syncStart = d.syncStart;
            tile.speedVariation = d.speedVariation; tile.background = background; tile.framesPerSecond = d.fps;
            tile.settings=d.tools; tile.randomFill = d.randomFill; tile.footstep = d.footstep; tile.movement = d.movement;
            tile.physicsMaterial = material; tile.level = d.elevation;
            tile.sprite = cells[background ? 56 : 0].frames[0];
            tile.colliderType = background ? Tile.ColliderType.None : d.tools?.platform.autoCollider==true?Tile.ColliderType.Sprite:d.tools?.platform.oneWay==true?Tile.ColliderType.Grid:Collider(d); tile.flags = TileFlags.LockTransform;
            return tile;
        }
        public static TerrainBrush.Cell[] Order(Blueprint d, Sprite[][] sprites)
        {
            int[] sequence = d.Timeline();
            return sprites.Select(row => new TerrainBrush.Cell { frames = row.Length == 0 ? row : sequence.Select(f => row[f]).ToArray() }).ToArray();
        }

        public void Apply(Season next, LightPhase light)
        {
            if (!Application.isPlaying || !source || !terrain) return;
            var map = GetComponent<Tilemap>();
            var old = resources.ToArray(); resources.Clear();
            var d = source.design; d.tools??=new Workshop(); int n = d.size, w = n * 8;
            var loom = new Loom(d, next, light);
            duration=d.tools?.weather?.seasonSeconds??0;
            blendTime=Time.time;fades.Clear();
            var previous=duration>0?new Loom(d,appliedSeason,appliedLight):null;
            var sprites = Enumerable.Range(0, 64).Select(i => new Sprite[d.Frames]).ToArray();
            for (int f = 0; f < d.Frames; f++)
            {
                var sheet = loom.Sheet(f); var pixels = new Color32[w * w];
                for (int j = 0; j < pixels.Length; j++)
                {
                    int c = sheet[j]; pixels[(w - 1 - j / w) * w + j % w] = c < 0 ? new Color32() : new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
                var tex = new Texture2D(w, w, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                resources.Add(tex);
                if(previous!=null)
                {
                    var raw=previous.Sheet(f);var start=new Color32[pixels.Length];
                    for(int i=0;i<start.Length;i++)
                    {
                        int c=raw[i];start[(w-1-i/w)*w+i%w]=c<0?default:new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                    }
                    fades.Add(new Fade{tex=tex,from=start,to=pixels,pixels=new Color32[pixels.Length]});
                    tex.SetPixels32(start);tex.Apply(false);
                }
                else {tex.SetPixels32(pixels);tex.Apply(false,true);}
                for (int i = 0; i < 64; i++)
                {
                    var s = Sprite.Create(tex, new Rect(i % 8 * n, (7 - i / 8) * n, n, n), Vector2.one * .5f, d.Ppu, 0, SpriteMeshType.FullRect);
                    bool trace=i<56 && (d.tools.platform.shapes[i]==ShapeCollision.Silhouette ||
                        d.tools.platform.autoCollider && d.tools.platform.shapes[i]==ShapeCollision.Inherit);
                    if (i < 56 && (d.collision == Collision.Polygon || trace))
                    {
                        var polygon = new List<Vector2[]>();
                        if(trace)
                        {
                            int[] cell=new int[n*n];
                            for(int y=0;y<n;y++)System.Array.Copy(sheet,((i/8*n+y)*8+i%8)*n,cell,y*n,n);
                            polygon=Trace(cell,n);
                            foreach(var path in polygon)for(int j=0;j<path.Length;j++)path[j]/=d.Ppu;
                        }
                        else polygon.Add(Shape(d, (float)n / d.Ppu));
                        if(polygon.Count>0)
                        {
#if UNITY_6000_7_OR_NEWER
                        s.OverridePhysicsOutline(polygon);
#else
                        s.OverridePhysicsShape(polygon);
#endif
                        }
                    }
                    resources.Add(s); sprites[i][f] = s;
                }
            }
            var cells = Order(d, sprites);
            var brush = Create(d, false, cells, source.physicsMaterial); resources.Add(brush);
            map.SwapTile(current ? current : terrain, brush); current = brush;
            if (ground) { var bg = Create(d, true, cells); resources.Add(bg); map.SwapTile(under ? under : ground, bg); under = bg; }
            map.RefreshAllTiles(); appliedSeason = season = next; appliedLight = lightPhase = light;
            foreach (var item in old) if (item) Destroy(item);
        }
        void OnDestroy()
        {
            if (!Application.isPlaying) return;
            var map = GetComponent<Tilemap>();
            if (map && current && terrain) map.SwapTile(current, terrain);
            if (map && under && ground) map.SwapTile(under, ground);
            foreach (var item in resources) if (item) Destroy(item);
        }
    }
}
