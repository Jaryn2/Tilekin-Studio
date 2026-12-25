using UnityEngine;

namespace Tilekin
{
    /// <summary>Snapshot of all editable layers and the preview painting.</summary>
    [CreateAssetMenu(fileName = "New Tileset", menuName = "Tilekin/Tileset Design")]
    public sealed class TilesetDesign : ScriptableObject
    {
        [HideInInspector] public Recipe recipe = Recipe.Preset(0);
        [HideInInspector] public Patch patch = new Patch();
        [HideInInspector] public string title = Recipe.Presets[0];
    }
}
