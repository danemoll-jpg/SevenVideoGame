using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF46: Europa's closed doors keep people out of their leaves (DOOR SWEEP found 7 20.6 cm inside the transport door and
    /// a worker 21.9 cm inside the machinery door as they began to lift).</summary>
    public partial class EuropaDirector
    {
        // Why 7 was in it: the room's walkable zone ends exactly at the leaf's face and she is kept 25 cm inside the zone, so her body stopped at the
        // door but her swinging arms and knees (up to ~45 cm ahead of her) were in it. While a leaf is there (shut or moving) a row of
        // obstacle circles keeps her ~0.7 m off its faces; they go when the leaf has gone, so an open doorway is as wide as it was.
        class Leaf { public GameObject Go; public int First, N; public Vector2[] C; public bool On; }
        const float LeafR = 1.0f;
        List<Leaf> _leaves;
        void ClosedLeaves()
        {
            if (_leaves == null)
            {
                _leaves = new List<Leaf>();
                void Add(GameObject g)
                {
                    var r = g != null ? g.GetComponent<Renderer>() : null; if (r == null) return;
                    // its box in the level (the leaf is axis-aligned and lifts straight up, so x and z never change)
                    var c = g.transform.position; var s = g.transform.lossyScale; bool alongX = s.x > s.z; float len = alongX ? s.x : s.z;
                    int n = Mathf.Max(2, Mathf.CeilToInt((len - LeafR) / 1.1f) + 1); var at = new Vector2[n]; float half = Mathf.Max(0f, len * 0.5f - 0.5f);
                    for (int i = 0; i < n; i++) { float u = Mathf.Lerp(-half, half, i / (n - 1f)); at[i] = new Vector2(c.x + (alongX ? u : 0f), c.z + (alongX ? 0f : u)); }
                    var l = new Leaf { Go = g, First = Ground.Obstacles.Count, N = n, C = at };
                    for (int i = 0; i < n; i++) Ground.Obstacles.Add(new Ground.Circle(new Vector2(1e5f, 1e5f), 0f));       // off: far away (never removed: others hold indices)
                    _leaves.Add(l);
                }
                Add(DoorHolding); Add(DoorTransport); Add(DoorMachine);
                if (Barriers != null) foreach (var b in Barriers) Add(b);
            }
            foreach (var l in _leaves)
            {
                bool on = l.Go != null && l.Go.activeInHierarchy;
                if (on == l.On || l.First + l.N > Ground.Obstacles.Count) continue;
                l.On = on;
                for (int i = 0; i < l.N; i++) Ground.Obstacles[l.First + i] = on ? new Ground.Circle(l.C[i], LeafR) : new Ground.Circle(new Vector2(1e5f, 1e5f), 0f);
            }
        }

        // The worker was put 0.6 m from the machinery door (his "work" arms reach 0.8 m) at the moment it opened - and his walk to
        // the transports could still be running. Now he leaves that walk and takes his place, 1.5 m off the leaf and facing it, during the
        // close shots at the schematic in the other room.
        Transform _doorWorker;
        void WorkerToMachineDoor()
        {
            var w = Scree != null && Scree.Length > 2 ? Scree[2] : null;
            if (w == null || _doorWorker == w || DoorMachine == null || !DoorMachine.activeSelf) return;
            _doorWorker = w;
            w.position = EuropaLayout.MachineDoor + new Vector3(-2.3f, 0f, -1.9f);
            w.rotation = Quaternion.LookRotation(Flat(EuropaLayout.MachineDoor - w.position));
            Anim(w, "idle");
        }
    }
}
