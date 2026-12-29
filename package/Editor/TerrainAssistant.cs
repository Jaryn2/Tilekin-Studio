using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Tilekin.Editor
{
    [Serializable]
    internal sealed class TerrainRequest
    {
        public const int Unset=-1000;
        public string wall="",name="",kind="",material="",color="",layer="",style="",season="",prompt="",rules="",starts="",decoration="",match="",mode="";
        public int size=0,biome=0,brightness=Unset,saturation=Unset,contrast=Unset,frames=0,fps=0,variation=Unset,
            seed=Unset,count=3,frame=0,opacity=Unset;

        // Only flat objects with the documented string and integer fields are accepted.
        // JsonUtility otherwise ignores unknown fields and substitutes defaults on type mismatches.
        static readonly Regex Field=new Regex(
            @"\G\s*""([a-z]+)""\s*:\s*(?:(-?(?:0|[1-9][0-9]*))|""(?:[^""\\\x00-\x1f]|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*"")\s*([,}])",
            RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
        internal static TerrainRequest Parse(string json,string action)
        {
            var request=new TerrainRequest();
            string allowed;
            const string changes="wall name material color layer style season prompt rules starts decoration match size brightness saturation contrast frames fps variation seed opacity";
            switch(action)
            {
                case "generate":allowed=changes+" kind biome";break;
                case "edit":allowed=changes;break;
                case "variants":allowed="mode count";break;
                case "preview":allowed="frame";break;
                default:allowed="";break;
            }
            var names=new HashSet<string>(allowed.Split(' '));
            if(string.IsNullOrWhiteSpace(json))return request;
            json=json.Trim();
            if(json.Length>=2&&json[0]=='{'&&json[json.Length-1]=='}'&&string.IsNullOrWhiteSpace(json.Substring(1,json.Length-2)))return request;
            if(json[0]!='{')throw new ArgumentException("Use a JSON object.");
            int position=1;
            while(true)
            {
                var field=Field.Match(json,position);
                if(!field.Success)throw new ArgumentException("Use a flat JSON object with settings from the API guide.");
                string key=field.Groups[1].Value;
                if(!names.Remove(key))throw new ArgumentException("Unexpected or repeated setting. Check the API guide.");
                bool isNumber=typeof(TerrainRequest).GetField(key).FieldType==typeof(int);
                if(isNumber!=field.Groups[2].Success)throw new ArgumentException("Incorrect value type for "+key+".");
                if(isNumber)
                {
                    if(!int.TryParse(field.Groups[2].Value,out int value)||value==Unset||
                        value==0&&(key=="size"||key=="fps"||key=="frames"))throw new ArgumentException("Invalid number for "+key+".");
                }
                position+=field.Length;
                if(field.Groups[3].Value=="}")break;
            }
            if(position!=json.Length)throw new ArgumentException("Remove extra content after the JSON object.");
            JsonUtility.FromJsonOverwrite(json,request);
            if(request.prompt==null||request.prompt.Length>360||request.name==null||request.name.Length>64)
                throw new ArgumentException("Use a name up to 64 characters and a prompt up to 360.");
            return request;
        }
        internal TerrainKind Layout()
        {
            string type=kind;
            if(string.IsNullOrEmpty(type))
            {
                var text=prompt.ToLowerInvariant();
                type=text.Contains("platform")?"Platformer":text.Contains("isometric")?"Isometric":
                    text.Contains("road")||text.Contains("path")?"Roads":"Adventure";
            }
            return (TerrainKind)TerrainBuilder.Lookup(Enum.GetNames(typeof(TerrainKind)),type);
        }
        internal TerrainBuilder Apply(TerrainBuilder set,bool fresh)
        {
            Blueprint d=set.Design;
            string words=prompt.ToLowerInvariant();
            if(words.Length>0)Interpret(words,d,fresh);
            if(!string.IsNullOrEmpty(name))set.Named(name);
            if(size!=0)set.Size(size);
            if(seed!=Unset)d.seed=Range(seed,0,999999);
            if(!string.IsNullOrEmpty(material))set.Material(material);
            if(!string.IsNullOrEmpty(wall))set.Layer(PartType.Wall,p=>{
                if(p.classic)throw new ArgumentException("Choose a Studio terrain to change the wall material.");
                p.choice=TerrainBuilder.Lookup(Library.Walls,wall);p.visible=true;
            });
            if(!string.IsNullOrEmpty(style))set.Style(style);
            if(!string.IsNullOrEmpty(decoration))
            {
                int index=TerrainBuilder.Lookup(Library.Motifs,decoration)*6;
                set.Layer(PartType.Decoration,p=>{
                    p.visible=true;
                    if(p.classic)
                    {
                        p.choice=TerrainBuilder.Lookup(Recipe.Details,decoration.Equals("Mushroom",StringComparison.OrdinalIgnoreCase)?"Toadstools":decoration);
                        p.colors=ClassicTransfer.DefaultColors(p);
                    }
                    else {p.choice=index;p.colors=Pigment.Ramp(Library.MotifColor(index));}
                    if(words.Contains("glow")){p.colors=Pigment.Ramp(0xffc875);p.blend=LayerBlend.Screen;}
                });
            }
            if(!string.IsNullOrEmpty(color)||opacity!=Unset||!string.IsNullOrEmpty(layer))
            {
                var type=string.IsNullOrEmpty(layer)?PartType.Surface:(PartType)TerrainBuilder.Lookup(Enum.GetNames(typeof(PartType)),layer);
                set.Layer(type,p=>{
                    if(!string.IsNullOrEmpty(color))
                    {
                        if(!Regex.IsMatch(color,"^#[A-Fa-f0-9]{6}$"))throw new ArgumentException("Use a six-digit color such as #826AC5.");
                        p.colors=Pigment.Ramp(Convert.ToInt32(color.Substring(1),16));
                    }
                    if(opacity!=Unset)p.opacity=Range(opacity,0,100);
                    if(!string.IsNullOrEmpty(layer))Adjust(p);
                });
            }
            if(string.IsNullOrEmpty(layer))
            {
                if(brightness!=Unset)d.brightness=Range(brightness,-100,100);
                if(saturation!=Unset)d.saturation=Range(saturation,-100,100);
                if(contrast!=Unset)d.contrast=Range(contrast,-100,100);
            }
            if(!string.IsNullOrEmpty(rules))
            {
                if(rules=="off")d.rules.omit=true;
                else if(rules=="on")d.rules.omit=false;
                else if(rules=="four"||rules=="eight")set.Rules(true,rules=="four"?RuleLayout.FourSides:RuleLayout.EightNeighbors);
                else throw new ArgumentException("Use on, off, four or eight for rules.");
            }
            if(!string.IsNullOrEmpty(starts)&&starts!="random"&&starts!="sync")throw new ArgumentException("Use random or sync for starts.");
            if(frames!=0||fps!=0||variation!=Unset||!string.IsNullOrEmpty(starts))
                set.Animation(frames==0?d.frames:frames,fps==0?d.fps:fps,string.IsNullOrEmpty(starts)?!d.syncStart:starts=="random",
                    variation==Unset?d.speedVariation:variation);
            if(!string.IsNullOrEmpty(season))set=set.Seasonal((Season)TerrainBuilder.Lookup(Enum.GetNames(typeof(Season)),season));
            return set.Validate();
        }
        static int Range(int n,int lo,int hi)
        {
            if(n<lo||n>hi)throw new ArgumentException("Use a value between "+lo+" and "+hi+".");
            return n;
        }
        void Adjust(Part p)
        {
            if(brightness!=Unset)p.brightness=Range(brightness,-100,100);
            if(contrast!=Unset)p.contrast=Range(contrast,-100,100);
            if(saturation!=Unset)p.saturation=Range(saturation,-100,100);
        }
        void Interpret(string words,Blueprint d,bool fresh)
        {
            bool recognized=false;
            bool explicitFrames=frames!=0,explicitStart=!string.IsNullOrEmpty(starts);
            bool Has(string term)
            {
                bool found=Regex.IsMatch(words,@"\b"+Regex.Escape(term)+@"s?\b",RegexOptions.IgnoreCase);
                recognized|=found;return found;
            }
            var pixels=Regex.Match(words,@"\b(\d{1,3})\s*(?:px|pixel|[x×]\d+)");
            if(pixels.Success&&size==0){size=int.Parse(pixels.Groups[1].Value);if(size==0)throw new ArgumentException("Choose a size from 8 to 64 pixels.");recognized=true;}
            if(fresh&&(Has("platformer")||Has("isometric")||Has("road")||Has("path")||Has("adventure")))recognized=true;
            if(string.IsNullOrEmpty(season))season=Enum.GetNames(typeof(Season)).FirstOrDefault(Has);
            if(string.IsNullOrEmpty(style))style=ArtDirection.Names.FirstOrDefault(Has);
            if(string.IsNullOrEmpty(wall))wall=Library.Walls.FirstOrDefault(Has);
            if(string.IsNullOrEmpty(decoration))decoration=Library.Motifs.FirstOrDefault(Has);
            if(string.IsNullOrEmpty(material))material=Library.Families.FirstOrDefault(m=>!(m=="Water"&&words.Contains("animated water"))&&Has(m));
            var colors=new Dictionary<string,string>{{"purple","#8864c8"},{"blue","#468aca"},{"mossy","#639452"},{"pink","#e381ab"},
                {"red","#cd5048"},{"green","#61a84c"},{"gold","#eeba51"},{"orange","#ea8744"},{"teal","#3dacab"}};
            if(string.IsNullOrEmpty(color))foreach(var pair in colors)if(Has(pair.Key)){color=pair.Value;break;}
            if(brightness==Unset)
            {
                int light=string.IsNullOrEmpty(layer)?d.brightness:0;
                if(Has("darker")||Has("darken"))brightness=Math.Max(-100,light-18);
                else if(Has("brighter")||Has("lighter"))brightness=Math.Min(100,light+18);
            }
            if(Has("weathered"))
            {
                var part=d.Find(PartType.Texture);
                if(part!=null&&!part.locked&&(part.protectedSettings&(1<<13))==0){part.visible=true;part.wear=55;part.grain=26;}
            }
            if(Has("warmer"))d.temperature=Math.Min(100,d.temperature+20);
            if(Has("cooler"))d.temperature=Math.Max(-100,d.temperature-20);
            if(Has("vivid")&&saturation==Unset)saturation=30;
            if(Has("slower")&&fps==0)fps=Math.Max(1,d.fps-2);
            if(Has("faster")&&fps==0)fps=Math.Min(60,d.fps+2);
            if(Has("animate")||Has("animated"))
            {
                if(frames==0)frames=Math.Max(d.frames,4);
                if(words.Contains("water")&&d.Find(PartType.Base) is Part back&&!back.locked)
                {
                    back.visible=true;d.effect=0;
                    if((back.protectedSettings&4)==0)back.choice=back.classic?18:13*6;
                    if(!back.lockColor&&(back.protectedSettings&1)==0)back.colors=Pigment.Ramp(Library.Mid[13]);
                }
            }
            if(Has("static")&&!explicitFrames)frames=1;
            if(Has("random starts")&&!explicitStart)starts="random";
            if(Has("synchronized")&&!explicitStart)starts="sync";
            if(Has("rule tile")&&string.IsNullOrEmpty(rules))rules=words.Contains("no rule")||words.Contains("disable")?"off":"on";
            if(!recognized&&string.IsNullOrEmpty(decoration)&&string.IsNullOrEmpty(material)&&string.IsNullOrEmpty(color)&&string.IsNullOrEmpty(style)&&string.IsNullOrEmpty(wall)&&!explicitFrames)throw new ArgumentException("Try “darker”, “purple grass”, “winter”, “animated water” or “slower”. Use an MCP client for open-ended requests.");
        }
    }

    [Serializable]
    internal sealed class TerrainReview
    {
        public string[] palette,notes;
        public string complement,lesson;
        public int edgeDifferences,comparedPairs,suggestedFps;
        internal static TerrainReview Inspect(TerrainBuilder item)
        {
            var d=item.Validate().Design;
            var loom=new Loom(d);int n=d.size;
            var tile=loom.Tile(46,0);
            var report=new TerrainReview{comparedPairs=2*n};
            var notes=new List<string>();
            for(int i=0;i<n;i++)
            {
                if(tile[i]!=tile[(n-1)*n+i])report.edgeDifferences++;
                if(tile[i*n]!=tile[i*n+n-1])report.edgeDifferences++;
            }
            var sheet=loom.Sheet(0);
            var source=tile.Any(c=>c>=0)?tile:sheet;
            if(!source.Any(c=>c>=0))throw new ArgumentException("Artwork is transparent. Turn on a surface or base layer.");
            int[] colors=Pigment.Spread(Pigment.Extract(source,32),6);
            report.palette=colors.Select(c=>"#"+c.ToString("X6")).ToArray();
            report.complement="#"+Pigment.Grade(colors[3],180,0,0,0,0).ToString("X6");
            if(report.edgeDifferences>0)notes.Add(report.edgeDifferences+" of "+report.comparedPairs+" opposite fill pixels differ. Inspect repeated fills in Map. Texture variation may be intentional.");
            if(d.rules.omit)notes.Add("Rule Tiles are off. Enable them in Build if you want a rule brush in the palette.");
            report.suggestedFps=d.effect/3==2?10:d.effect/3==0?5:7;
            bool still=d.Frames==1||Enumerable.Range(1,d.Frames-1).All(f=>sheet.SequenceEqual(loom.Sheet(f)));
            if(still)notes.Add(d.Frames==1?"Animation is off. Choose at least two frames.":"Frames match. Select a moving material or add a Timeline effect.");
            notes.Add("Try "+report.suggestedFps+" fps. In Unity, paint the palette tile and enable Preview animations in Scene to watch while editing.");
            report.lesson=d.rules.omit?"Build a Rule Tile":still?"Animate water":d.view==View.Platformer?"Make platformer tiles":"Unity Tile Palette";
            report.notes=notes.ToArray();
            return report;
        }
    }
}
