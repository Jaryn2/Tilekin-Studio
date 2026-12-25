using UnityEngine;

namespace Tilekin
{
    [CreateAssetMenu(fileName = "Studio Design", menuName = "Tilekin/Studio design")]
    public sealed class StudioDesign : ScriptableObject
    {
        [HideInInspector] public Blueprint design = Library.Preset(0);
        [HideInInspector] public Patch map = new Patch();
        public PhysicsMaterial2D physicsMaterial;
        public AudioClip stepSound;
        public GameObject particles, prop;
        public int propChance=20,propSpacing=3;
    }
}
