using System;
using System.Linq;
using static Tilekin.PartType;

namespace Tilekin
{
    /// <summary>Preserve Classic's grid, shading and stamps as the first four editable layers.</summary>
    public static class ClassicTransfer
    {
        public static Blueprint Create(Recipe source, string title)
        {
            var result = new Blueprint {
                title = title, size = source.Size, seed = source.seed, seamless = false,
                fps = source.speed, frames = source.Frames, animate = source.animate, syncStart = source.syncStart,
                speedVariation = source.speedVariation,
                rules = source.rules?.Copy() ?? new RuleSettings(),
                collision = source.solid ? Collision.Grid : Collision.None,
                originalMotion = true
            };
            Part Layer(PartType type, int option, int ink, bool visible)
            {
                var layer = new Part {
                    type = type, choice = option, classic = true, visible = visible,
                    colors = Palette.Ramp(source, ink)
                };
                result.parts.Add(layer);
                return layer;
            }
            Layer(Base, source.ground, 3, source.backdrop);
            Layer(Surface, source.surface, 0, true);
            var edge = Layer(Edge, source.border, 1, source.trim);
            edge.width = source.depth;
            edge.roughness = source.roughness;
            Layer(Decoration, source.detail, 2, source.decorate).density = source.density;
            result.Accept();
            return result;
        }

        public static string[] Options(Part p)
        {
            if (!p.classic) return Library.Options(p.type);
            switch (p.type)
            {
                case Base: case Surface: return Recipe.Surfaces;
                case Edge: return Recipe.Borders;
                case Decoration: return Recipe.Details;
                default: throw new ArgumentException("Unknown Classic layer.");
            }
        }

        public static int[] DefaultColors(Part p)
        {
            if (!p.classic) return Library.New(p.type,p.choice).colors;
            if (p.type == Edge) return Palette.Ramp(new Recipe {border=p.choice},1);
            if (p.type == Decoration) return Palette.Ramp(new Recipe {detail=p.choice},2);
            return Palette.Ramp(new Recipe {surface=p.choice},0);
        }

        internal static void Validate(Blueprint d)
        {
            if (!d.parts.Any(p => p.classic)) return;
            var order = new[] { Base, Surface, Edge, Decoration };
            if (d.parts.Count < 4 || d.parts.Count(p=>p.classic)!=4 ||
                order.Where((type,i)=>!d.parts[i].classic || d.parts[i].type!=type).Any())
                throw new ArgumentException("A transferred set requires its four Classic layers in their original order.");
        }
    }
}
