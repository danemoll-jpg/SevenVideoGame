using UnityEngine;

namespace Seven
{
    /// <summary>QF46 (7): runs the airlock's level data just before 7's own update (the curved ledge's tangent where she is, and which
    /// walkable places are on: the raised ones only while she is up there, the floor below only while she is not standing up there).</summary>
    [DefaultExecutionOrder(-60)]
    public class BiavehLockDriver : MonoBehaviour
    {
        public BiavehDirector Director;
        void Update() { if (Director != null && Director.isActiveAndEnabled) Director.LockTick(); }
    }
}
