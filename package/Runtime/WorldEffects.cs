using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tilekin
{
    public interface ITerrainVisitor
    {
        void OnSurface(float movement,float damage,bool climbing,bool ice);
    }

    // Optional, local to one Tilemap. Generated visuals never mutate shared tiles.
    [RequireComponent(typeof(Tilemap))]
    public sealed class WorldEffects : MonoBehaviour
    {
        public StudioDesign source;
        public Transform visitor;
        public Vector3 footOffset;
        public float stepInterval=.16f;
        public int radius=9;
        public bool autoStep=true;
        public event Action<Vector3Int> Stepped;
        public event Action<Vector3Int> Broken;
        public float Movement => source ? source.design.movement : 1;
        public bool Climbable => source && source.design.tools.platform.ladder;
        public bool Frozen => source && Weather.enabled && Weather.freeze;
        Climate Weather=>source.design.tools.weather;
        Tilemap map;
        Transform visuals;
        float start,lastStep=-10,next;
        Vector3Int lastCell=new Vector3Int(int.MaxValue,0);
        readonly Dictionary<Vector3Int,float> contacts=new Dictionary<Vector3Int,float>();
        readonly Dictionary<Vector3Int,int> damage=new Dictionary<Vector3Int,int>();
        readonly List<Vector3Int> expire=new List<Vector3Int>();
        readonly Dictionary<int,Sprite> sprites=new Dictionary<int,Sprite>();
        readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();
        int used;
        PhysicsMaterial2D ice,previous;
        TilemapCollider2D surface;
        void Awake(){ map=GetComponent<Tilemap>(); }
        void OnEnable(){start=Time.time;}
        public bool Active(Vector3Int p)=>contacts.TryGetValue(p,out var t) && Time.time<t;
        bool Own(Vector3Int p)
        {
            var t=map.GetTile(p);
            if(t is TerrainBrush b) return b.profile==source || (b.settings!=null && b.settings==source.design.tools);
            if(t is TilekinAnimatedTile a)return a.source && a.source.profile==source;
            if(t is TilekinRuleTile r)return r.source && r.source.profile==source;
            return false;
        }
        public void Step(Vector3Int p)
        {
            if(!source || !Own(p))return;
            contacts[p]=Time.time+Mathf.Max(1,source.design.Timeline().Length/(float)source.design.fps);
            map.RefreshTile(p);
            Vector3 at=map.GetCellCenterWorld(p);
            if(source.stepSound) AudioSource.PlayClipAtPoint(source.stepSound,at);
            if(source.particles) Destroy(Instantiate(source.particles,at,Quaternion.identity,transform),3);
            if(visitor && visitor.TryGetComponent<ITerrainVisitor>(out var target))
                target.OnSurface(Movement,source.design.tools.damage,Climbable,Frozen);
            Stepped?.Invoke(p);
        }
        public void Hit(Vector3Int p,int amount=1)
        {
            if(!source || !Own(p) || !source.design.tools.platform.destructible || amount<=0)return;
            damage.TryGetValue(p,out int level);
            if(level+amount>=Weather.damageStages)
            {
                damage.Remove(p);contacts.Remove(p);map.SetTile(p,null);Broken?.Invoke(p);
            }
            else damage[p]=level+amount;
        }
        public void Repair(Vector3Int p)=>damage.Remove(p);
        void Update()
        {
            if(!source || !Application.isPlaying)return;
            if(autoStep && visitor)
            {
                var p=map.WorldToCell(visitor.position+footOffset);
                if(p!=lastCell && Time.time-lastStep>=stepInterval)
                {
                    lastCell=p; lastStep=Time.time; Step(p);
                }
            }
            if(Time.time<next)return;
            next=Time.time+.1f;
            expire.Clear();
            foreach(var pair in contacts) if(pair.Value<=Time.time) expire.Add(pair.Key);
            foreach(var p in expire){contacts.Remove(p);map.RefreshTile(p);}
            if(Frozen && !ice && TryGetComponent(out surface))
            {
                previous=surface.sharedMaterial;
                ice=new PhysicsMaterial2D("Tilekin ice"){friction=.01f};
                surface.sharedMaterial=ice;
            }
            if(!Frozen && ice)ClearIce();
            used=0;
            if(Weather.enabled || damage.Count>0 || source.design.tools.variants.stamp.Valid)
            {
                Vector3Int center=visitor ? map.WorldToCell(visitor.position) : Vector3Int.FloorToInt(map.cellBounds.center);
                int range=Mathf.Clamp(radius,1,24);
                for(int y=-range;y<=range;y++)for(int x=-range;x<=range;x++)
                {
                    var p=center+new Vector3Int(x,y);
                    if(Own(p))Draw(p,Time.time-start);
                }
            }
            for(int i=used;i<pool.Count;i++)if(pool[i].enabled)pool[i].enabled=false;
        }
        void ClearIce()
        {
            if(surface && surface.sharedMaterial==ice)surface.sharedMaterial=previous;
            if(ice)Destroy(ice);
            ice=null;
        }
        void Draw(Vector3Int p,float t)
        {
            var s=source.design.tools;
            var v=s.variants;
            int h=Connections.Hash(p.x,p.y,source.design.seed);
            if(v.stamp.Valid && v.Anchor(p.x,p.y,source.design.seed)) Show(p,20,0,Color.white,v.span);
            if(damage.TryGetValue(p,out var level))Show(p,18,level,new Color(.14f,.08f,.09f,.9f));
            var w=Weather;
            if(!w.enabled)return;
            int f=(int)(t*7+h%8)%8;
            float storm=Mathf.Clamp01((w.snow+t*w.buildup)*.01f);
            if(w.wet>0) Show(p,0,0,new Color(.07f,.18f,.33f,w.wet*.005f));
            if(w.rain>h%100)Show(p,1,f,new Color(.66f,.86f,1,.8f));
            if(storm>0)Show(p,2,0,new Color(.92f,.97f,1,storm));
            if(w.freeze)Show(p,3,0,new Color(.55f,.91f,1,.62f));
            float wave=Mathf.Sin(t*w.windSpeed+p.x*.48f)*w.wind*.001f;
            if(h%100<w.growth+t*w.growth*.01f)Show(p,4,0,new Color(.4f,.76f,.21f),1,wave);
            float spread=w.spread?Mathf.Max(0,t*2-new Vector2(p.x,p.y).magnitude):0;
            if(w.moss>0 && h%100<w.moss+spread)Show(p,5,h%4,new Color(.39f,.59f,.17f,.78f));
            if(w.corruption>0 && h/113%100<w.corruption+spread)Show(p,5,h%4,new Color(.38f,.08f,.57f,.83f));
            if(contacts.TryGetValue(p,out var until))
            {
                if(w.footprints)Show(p,6,0,new Color(.19f,.15f,.12f,.54f));
                if(w.ripples)Show(p,7,7-(int)((until-Time.time)*8)%8,new Color(.85f,.96f,1,.83f));
                if(w.bend)Show(p,4,0,new Color(.39f,.71f,.2f),1,.2f);
            }
            if(w.ambient!=Atmosphere.None && h%100<w.density)Show(p,8+(int)w.ambient-1,f,Ink(w.ambientColor,.83f),1,wave);
            if(w.glow>0)Show(p,19,f,Ink(w.glowInk,w.glow*.01f*(.7f+.3f*Mathf.Sin(t*3))));
        }
        static Color Ink(int rgb,float alpha)=>new Color((rgb>>16)/255f,(rgb>>8&255)/255f,(rgb&255)/255f,alpha);
        void Show(Vector3Int p,int kind,int frame,Color color,int span=1,float shift=0)
        {
            int id=kind*128+frame;
            if(!sprites.TryGetValue(id,out var sprite))
            {
                int n=kind==20?source.design.tools.variants.stamp.size:16;
                var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                var data=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    if(kind==20)
                    {
                        int c=source.design.tools.variants.stamp.Sample(x,n-1-y,n);
                        if(c>=0)data[y*n+x]=Ink(c,1);
                    }
                    else if(Mark(kind,x,y,frame))data[y*n+x]=Color.white;
                }
                tex.SetPixels32(data);tex.Apply(false,true);
                sprites[id]=sprite=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
            }
            if(!visuals)
            {
                visuals=new GameObject("Tilekin effects").transform;visuals.SetParent(transform,false);
            }
            if(used>=pool.Count)
            {
                var child=new GameObject("Detail");child.transform.SetParent(visuals,false);
                var render=child.AddComponent<SpriteRenderer>();
                if(TryGetComponent<TilemapRenderer>(out var parent))
                {render.sortingLayerID=parent.sortingLayerID;render.sortingOrder=parent.sortingOrder+1;}
                pool.Add(render);
            }
            var r=pool[used++];
            r.enabled=true;r.sprite=sprite;r.color=color;
            var size=map.layoutGrid.cellSize;
            r.transform.localScale=new Vector3(size.x*span,size.y*span,1);
            r.transform.localPosition=map.GetCellCenterLocal(p)+new Vector3(size.x*((span-1)*.5f+shift),size.y*(span-1)*.5f,-.0001f*kind);
            r.flipX=kind==4 && shift<0;
        }
        public static bool Mark(int k,int x,int y,int f)
        {
            int h=Connections.Hash(x,y,39);
            int dx=x-8,dy=y-8,r=dx*dx+dy*dy;
            int u=(x+f*2)%16,v=(y+f*2)%16;
            switch(k)
            {
                case 0:return true;
                case 1:return (x+y/3)%8==0&&v<4;
                case 2:return h%5!=0;
                case 3:return (x+y)%7==0 || h%6==0;
                case 4:return y<3+x%4 && (x+y/3)%3==0;
                case 5:return Connections.Hash(x/2,y/2,f)%4==0;
                case 6:return (x==5||x==10)&&y>5&&y<10;
                case 7:return Math.Abs(r-(f+1)*(f+1))<6;
                case 8:return v<2 && x==6+f/2;
                case 9:return v<3 && Math.Abs(u-7)<2;
                case 10:return x%6==1 && y==f*2;
                case 11:return Math.Abs((x-7)*(x-7)+(y-f*2)*(y-f*2)-4)<2;
                case 12:return y==f*2 && x==3+f%3;
                case 13:return u%7==0 && y==5+f/4;
                case 14:return r<(f<4?3:1);
                case 15:return y%5==0&&u<3;
                case 16:return x%7==1&&v==0;
                case 17:return y==f/3 && Math.Abs(dx)==f;
                case 18:return y<f*5 && x==8+y%3;
                default:return h%32==0;
            }
        }
        void OnDisable()
        {
            ClearIce();
            if(visuals)Destroy(visuals.gameObject);
            pool.Clear();
            foreach(var s in sprites.Values) if(s){Destroy(s.texture);Destroy(s);}
            sprites.Clear();
            var positions=new List<Vector3Int>(contacts.Keys);contacts.Clear();
            if(map)foreach(var p in positions)map.RefreshTile(p);
        }
    }
}
