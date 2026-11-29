using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (5): the Scree worker who crosses the back of Tunneler's command centre while his camera is on (its walk clip, at
    /// its walking speed), off the picture's edge and back.</summary>
    public class StudioWorker : MonoBehaviour
    {
        public Camera Cam; public float Half = 4.6f, Speed = 1.0f;
        Animator _a; float _dir = 1f, _z, _y; bool _on;
        void Start() { _a = GetComponentInChildren<Animator>(); _z = transform.localPosition.z; _y = transform.localPosition.y; }
        void Update()
        {
            bool on = Cam != null && Cam.enabled;
            if (on != _on) { _on = on; if (on && _a != null && _a.HasState(0, Animator.StringToHash("walk"))) _a.CrossFadeInFixedTime("walk", 0.1f); if (on) transform.localPosition = new Vector3(-_dir * 2.6f, _y, _z); }
            if (!on) return;
            var p = transform.localPosition; p.x += _dir * Speed * Time.deltaTime; p.y = _y; p.z = _z;
            if (Mathf.Abs(p.x) > Half) { p.x = _dir * Half; _dir = -_dir; }       // out of the picture: turns there
            transform.localPosition = p; transform.localRotation = Quaternion.Euler(0f, _dir > 0f ? 90f : -90f, 0f);
        }
    }
}
