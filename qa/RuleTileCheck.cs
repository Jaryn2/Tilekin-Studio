#if UNITY_EDITOR
// In a disposable Unity project put this script under Assets/Editor and run
// -batchmode -quit -executeMethod RuleTileCheck.Run.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Tilekin;
using Tilekin.Editor;
using Object=UnityEngine.Object;

public static class RuleTileCheck
{
    static void Require(bool value,string message)
    {
        if(!value)throw new InvalidOperationException("Rule Tile check failed • "+message);
    }
    static string Prefix(string dir)=>dir+"/"+Path.GetFileName(dir);
    static Tilemap Palette(string prefix)=>AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Palette.prefab").GetComponentInChildren<Tilemap>();
    static TilekinRuleTile Load(string prefix)=>AssetDatabase.LoadAssetAtPath<TilekinRuleTile>(prefix+" Rules.asset");
    public static void Run()
    {
        var parent=TilesetExport.Folder("Assets","Rule Tile tests");
        var studio=ScriptableObject.CreateInstance<StudioDesign>();
        var classic=ScriptableObject.CreateInstance<TilesetDesign>();
        var root=new GameObject("Grid",typeof(Grid));
        try
        {
            var node=new GameObject("Terrain");node.transform.SetParent(root.transform,false);
            var map=node.AddComponent<Tilemap>();
            var center=Vector3Int.zero;var slot=new Vector3Int(2,0);
            var positions=Enumerable.Range(0,8).Select(j=>new Vector3Int(Connections.Dx[j],Connections.Dy[j],0)).ToArray();
            void Test(TilekinRuleTile rule,RuleSettings settings,int count)
            {
                Require(rule&&rule.m_TilingRules.Count==count,"rule count");
                map.ClearAllTiles();
                map.SetTile(center,rule);
                for(int m=0;m<256;m++)
                {
                    map.SetTiles(positions,Enumerable.Range(0,8).Select(k=>(m&(1<<k))!=0?(TileBase)rule:null).ToArray());
                    int id=settings.Resolve(m,out _);
                    Require(rule.source.cells[id].frames.Contains(map.GetSprite(center)),settings.layout+" mask "+m+" expected "+id);
                }
                Debug.Log("RULE52 verified all 256 masks • "+settings.layout);
            }
            var d=studio.design=Library.Preset(0);
            d.title="Cove";d.animate=true;d.frames=4;
            var path=Prefix(TilesetExport.StudioBuild(studio,parent));
            var rule=Load(path);var brush=rule.source;
            var guid=AssetDatabase.AssetPathToGUID(path+" Rules.asset");
            Require(Palette(path).GetTile(slot)==rule,"third palette slot");
            Test(rule,d.rules,47);
            Require(map.GetAnimationFrameCount(center)==4,"animated default");
            d.rules.layout=RuleLayout.FourSides;
            d.rules.interior=RuleInterior.FixedFill;d.rules.fill=5;
            d.rules.freeze=true;
            TilesetExport.UpdateSet(studio,brush,true);
            Require(Load(path)==rule && guid==AssetDatabase.AssetPathToGUID(path+" Rules.asset"),"in-place update");
            Test(rule,d.rules,16);
            Require(map.GetAnimationFrameCount(center)<=1 && map.GetSprite(center)==brush.cells[51].frames[0],"still interior");
            d.rules.custom.Add(new TileCondition{required=4,excluded=1,piece=54,still=true,collision=RuleCollision.Grid});
            d.rules.custom.Add(new TileCondition{required=4,piece=16,muted=true});
            d.rules.custom.Add(new TileCondition{required=4,piece=18,collision=RuleCollision.None});
            d.rules.freeze=false;d.rules.layout=RuleLayout.CustomOnly;d.rules.fallback=20;
            TilesetExport.UpdateSet(studio,brush,true);
            Test(rule,d.rules,2);
            Require(map.GetAnimationFrameCount(center)==4&&map.GetColliderType(center)==Tile.ColliderType.None,"animated custom rule");
            map.SetTile(Vector3Int.up,null);
            Require(map.GetAnimationFrameCount(center)<=1 && map.GetColliderType(center)==Tile.ColliderType.Grid,"static custom rule");
            map.SetTile(Vector3Int.right,null);
            Require(map.GetSprite(center)==brush.cells[20].frames[0],"fallback after erase");
            d.rules.omit=true;bool blocked=false;
            try{TilesetExport.UpdateSet(studio,brush,true);}catch(InvalidOperationException){blocked=true;}
            Require(blocked && Load(path)==rule,"prevent deleting referenced tile");
            var off=Prefix(TilesetExport.StudioBuild(studio,parent));
            Require(!Load(off)&&!Palette(off).GetTile(slot)&&Palette(off).GetTile(center)&&Palette(off).GetTile(new Vector3Int(3,0)),"off palette and animation");
            TilesetExport.UpdateSet(studio,Palette(off).GetTile<TerrainBrush>(center),true);
            Require(!Load(off),"off update");
            classic.recipe.animate=false;classic.recipe.rules.interior=RuleInterior.RandomFills;classic.recipe.rules.noise=67;
            string fromClassic=Prefix(TilesetExport.Build(classic,parent));
            var classicTile=Load(fromClassic);
            Require(Palette(fromClassic).GetTile(slot)==classicTile&&classicTile,"Classic palette");
            var fill=classicTile.m_TilingRules.Last();
            Require(fill.m_Output==RuleTile.TilingRuleOutput.OutputSprite.Random&&fill.m_Sprites.Length==10&&Mathf.Abs(fill.m_PerlinScale-.67f)<.001f,"random fills");
            classic.recipe.rules.omit=true;
            string destination=fromClassic+" Palette.prefab";
            var noRules=Prefix(TilesetExport.Build(classic,parent,null,destination));
            Require(!Load(noRules)&&Palette(fromClassic).GetTile(slot)==classicTile&&
                Palette(fromClassic).GetUsedTilesCount()>Palette(off).GetUsedTilesCount(),"append without Rule Tile");
            Debug.Log("Rule Tile exports passed in "+parent);
        }
        finally{Object.DestroyImmediate(root);Object.DestroyImmediate(classic);Object.DestroyImmediate(studio);}
    }
}
#endif
