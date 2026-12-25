using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        string filter = "";
        int page;
        int browserLayer = -1;
        Texture2D Sample(PartType type, int choice)
        {
            int key = 2000 + ((int)type * 1000) + choice;
            if (tiles.TryGetValue(key, out var result)) return result;
            var bp = Library.Preset(0); bp.animate = false; bp.size = 32;
            if (type == PartType.Decoration)
            {
                bp.parts.Clear(); var part = Library.New(type, choice); part.density = 100; part.scale = 92;
                part.placement = Placement.Center; part.variation = 0; bp.parts.Add(part);
            }
            else if (type == PartType.Edge)
            {
                bp.parts.RemoveAll(p => p.type == PartType.Decoration || p.type == PartType.Edge || p.type == PartType.Wall);
                var edge = Library.New(type, choice); edge.width = 5; edge.colors = Pigment.Ramp(0xd39747); bp.parts.Add(edge);
            }
            else
            {
                bp.parts.Clear(); bp.parts.Add(Library.New(PartType.Surface, choice)); bp.parts.Add(Library.New(PartType.Texture));
            }
            result = Texture(new Loom(bp).Tile(type == PartType.Edge ? 0 : 46, 0), 32);
            tiles.Add(key, result); return result;
        }
        int Browse(Part p, string[] options)
        {
            int value = p.choice;
            if (browserLayer != active) { page = value / 12; filter = ""; browserLayer = active; }
            Row(); string next = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField, Width(209));
            if (Btn("Clear", Width(64))) next = ""; End();
            if (next != filter) { filter = next; page = 0; }
            int[] ids = Enumerable.Range(0, options.Length).Where(i => options[i].IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            page = Mathf.Clamp(page, 0, Math.Max(0, (ids.Length - 1) / 12));
            int start = page * 12;
            for (int row = 0; row < 2; row++)
            {
                Row();
                for (int j = 0; j < 6; j++)
                {
                    int pos = start + row * 6 + j; if (pos >= ids.Length) break;
                    int id = ids[pos]; var old = GUI.backgroundColor;
                    if (value == id) GUI.backgroundColor = Mint;
                    if (GUILayout.Button(new GUIContent(Sample(p.type, id), options[id]), Width(47), Height(42))) value = id;
                    GUI.backgroundColor = old;
                }
                End();
            }
            Row(); if (Btn("‹", Width(38))) page = Math.Max(0, page - 1);
            GUILayout.Label(ids.Length == 0 ? "No matches" : (start + 1) + " – " + Math.Min(start + 12, ids.Length) + " of " + ids.Length, EditorStyles.centeredGreyMiniLabel, Width(183));
            if (Btn("›", Width(38)) && start + 12 < ids.Length) page++; End();
            return Choose("Variant", value, options);
        }
    }
}
