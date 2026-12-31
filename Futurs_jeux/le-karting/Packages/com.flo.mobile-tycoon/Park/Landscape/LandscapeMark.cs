using UnityEngine;

namespace MobileTycoon.Park
{
    // Written on the objects opened by « Mobile Tycoon/Paysage/Ouvrir le paysage dans la scène », so that the tool can tell
    // what the hand has moved. Never part of a game scene.
    [AddComponentMenu("")]
    public sealed class LandscapeMark : MonoBehaviour
    {
        public string group = "", recipe = "";
        public int member = -2, seed;       // -2 the whole sheet, -1 a group, 0 and up one of its plants
        public float radius;
        public bool hand;
        public Vector3 from;                // x, z, turn when it was opened
    }
}
