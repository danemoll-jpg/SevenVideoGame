using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (5): marks a screen / monitor that must be mounted on something and out of the walking space (front = its
    /// +z). <see cref="QF45Watch"/> checks every one at the start of each scene, <see cref="ScreenMountCheck"/> looks at it from behind
    /// and from the sides along every route past it: `SCREEN MOUNT (QF45 5)` / `(QF46 1)`.
    /// QF46 (1): a screen on a wall goes with its wall. The Europa base's camera CUTS AWAY walls between it and her (QF13 / QF14): on
    /// the way back from the window hall it stands behind the control room's north wall, cut that wall away and left the screen bank
    /// standing there, its back to the camera. With <see cref="HideFromBehind"/> the whole assembly is not drawn while the camera is
    /// behind its wall's face.</summary>
    [DefaultExecutionOrder(31000)]
    public class MountedScreen : MonoBehaviour
    {
        public string What;
        /// <summary>Which of its own axes it faces along.</summary>
        public Vector3 Front = Vector3.forward;
        /// <summary>How deep what it is mounted on may be (a cabinet, a stand).</summary>
        public float Behind = 0.6f;
        /// <summary>It stands on its own post in the open: the floor under its whole width must be blocked.</summary>
        public bool Standing;
        /// <summary>QF46: everything that belongs to it (frame, housing, brackets, cables, side monitors); null = found round the picture.</summary>
        public Transform Assembly;
        /// <summary>QF46: from the picture back to the face of its wall (m).</summary>
        public float WallDepth = 0.3f;
        /// <summary>QF46: not drawn while the camera is behind its wall's face (worlds whose camera cuts walls away).</summary>
        public bool HideFromBehind;

        /// <summary>A structure of its own in the open (the Cat-a-tron, the memory screen): its back is built to be seen.</summary>
        public bool OwnBack => Standing || Behind >= 2f;
        public Vector3 FrontDir => transform.TransformDirection(Front).normalized;
        public Vector3 Centre { get { var f = GetComponent<MeshFilter>(); return f != null && f.sharedMesh != null ? transform.TransformPoint(f.sharedMesh.bounds.center) : transform.position; } }
        public bool IsBehind(Vector3 p) => Vector3.Dot(p - Centre, FrontDir) < -WallDepth;

        List<MeshRenderer> _parts; bool _hidden;
        public List<MeshRenderer> Parts()
        {
            if (_parts != null) return _parts;
            _parts = new List<MeshRenderer>();
            if (Assembly != null) { _parts.AddRange(Assembly.GetComponentsInChildren<MeshRenderer>(true)); return _parts; }
            var me = GetComponent<MeshRenderer>(); if (me == null) return _parts;
            _parts.Add(me);
            var b = me.bounds; float big = b.size.magnitude * 1.8f; b.Expand(0.5f);
            if (transform.parent != null)
                foreach (Transform t in transform.parent)
                {
                    var r = t.GetComponent<MeshRenderer>();
                    if (r != null && r != me && r.bounds.size.magnitude < big && b.Contains(r.bounds.center)) _parts.Add(r);
                }
            return _parts;
        }
        void LateUpdate()
        {
            if (!HideFromBehind) return;
            var cam = Camera.main; bool hide = cam != null && IsBehind(cam.transform.position);
            if (!hide && !_hidden) return;
            foreach (var r in Parts()) if (r != null && r.forceRenderingOff != hide) r.forceRenderingOff = hide;
            _hidden = hide;
        }
    }
}
