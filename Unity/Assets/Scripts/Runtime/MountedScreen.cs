using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (5): marks a screen / monitor that must be mounted on something and out of the walking space (front = its
    /// +z). <see cref="QF45Watch"/> checks every one at the start of each scene: `SCREEN MOUNT (QF45 5)`.</summary>
    public class MountedScreen : MonoBehaviour
    {
        public string What;
        /// <summary>Which of its own axes it faces along.</summary>
        public Vector3 Front = Vector3.forward;
        /// <summary>How deep what it is mounted on may be (a cabinet, a stand).</summary>
        public float Behind = 0.6f;
        /// <summary>It stands on its own post in the open: the floor under its whole width must be blocked.</summary>
        public bool Standing;
    }
}
