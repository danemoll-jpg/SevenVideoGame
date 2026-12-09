using UnityEngine;

namespace Seven
{
    /// <summary>QF64 (9): the young Cetacean racing in its hover aquarium - it swims on the spot inside the tank (a slow bob, the body
    /// rolling a little), steers with its fins (it leans and turns its head into the player's / AI's steering), and the water's surface
    /// tilts against the turn (the slosh) and settles. Monochrome, procedural, no clip needed.</summary>
    public class GcTankSwimmer : MonoBehaviour
    {
        public Transform Water;
        GcRacer _r; float _t, _lean, _slosh, _sloshV; Vector3 _home; Quaternion _waterHome; bool _init;
        void Start()
        {
            _r = GetComponentInParent<GcRacer>(); _home = transform.localPosition;
            if (Water != null) _waterHome = Water.localRotation; _init = true;
        }
        void LateUpdate()
        {
            if (!_init) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); _t += dt;
            float steer = _r != null ? _r.In.Steer : Mathf.Sin(_t * 0.4f) * 0.5f;   // (the showroom: a gentle sway)
            _lean = Mathf.Lerp(_lean, steer, 1f - Mathf.Exp(-dt * 4f));
            // the body: a slow swim on the spot, leaning and turning into the steering
            transform.localPosition = _home + new Vector3(0f, Mathf.Sin(_t * 1.3f) * 0.06f, Mathf.Sin(_t * 0.7f) * 0.05f);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(_t * 1.3f + 0.6f) * 3f, _lean * 14f, -_lean * 18f + Mathf.Sin(_t * 0.9f) * 2f);
            // the water: a damped spring that tilts against the turn (sloshes over, then settles)
            float want = -steer * 7f;
            _sloshV += ((want - _slosh) * 18f - _sloshV * 3.2f) * dt; _slosh += _sloshV * dt;
            if (Water != null) Water.localRotation = _waterHome * Quaternion.Euler(0f, 0f, _slosh);
        }
        public float Slosh => _slosh;
    }
}
