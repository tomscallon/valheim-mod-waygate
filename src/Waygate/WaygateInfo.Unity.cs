using UnityEngine;

namespace Waygate
{
    /// <summary>
    /// Unity-side view of WaygateInfo. Storage stays X/Y/Z in
    /// WaygateCore.cs so the core rules (and their tests) need no Unity
    /// reference; this partial adds Vector3 ergonomics for game code.
    /// DistanceTo in the core is the same math as Vector3.Distance.
    /// </summary>
    public partial struct WaygateInfo
    {
        public Vector3 Position
        {
            get { return new Vector3(X, Y, Z); }
            set
            {
                X = value.x;
                Y = value.y;
                Z = value.z;
            }
        }
    }
}
