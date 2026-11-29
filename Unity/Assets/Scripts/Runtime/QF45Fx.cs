using UnityEngine;

namespace Seven
{
    /// <summary>QF45: small shared effects (white only): a burst of sparks, a soft halo that always faces the camera, a light
    /// column over a place.</summary>
    public static class QF45Fx
    {
        static ParticleSystem _sparks, _dust;
        public static void Sparks(Vector3 at, int n = 40, float speed = 5f)
        {
            if (_sparks == null)
            {
                _sparks = Make("QF45_Sparks", 0.55f, 0.035f, 1.1f, 1.6f);
                var r = _sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 1.5f;
            }
            var mn = _sparks.main; mn.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            _sparks.transform.position = at; _sparks.Emit(n);
        }
        /// <summary>A low puff of dust where she pushes off / lands (the dodge).</summary>
        public static void Dust(Vector3 at, int n = 14)
        {
            if (_dust == null)
            {
                _dust = Make("QF45_Dust", 0.6f, 0.34f, 0.10f, -0.02f);
                var c = _dust.colorOverLifetime; c.enabled = true; var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) }); c.color = g;
                var s = _dust.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));
                var sh = _dust.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.18f; sh.rotation = new Vector3(-90f, 0f, 0f);
            }
            var mn = _dust.main; mn.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
            _dust.transform.position = at + Vector3.up * 0.06f; _dust.Emit(n);
        }
        static ParticleSystem Make(string name, float life, float size, float glow, float gravity)
        {
            var go = new GameObject(name); Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life); m.startSize = size; m.startColor = Color.white; m.maxParticles = 400;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Markers.AdditiveMatTex(glow);
            return ps;
        }

        /// <summary>A soft round glow (a camera-facing disc) - <see cref="Halo.Strength"/> 0 = off.</summary>
        public static Halo HaloOn(Transform parent, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "QF45_Halo";
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var h = go.AddComponent<Halo>(); h.Size = size; h.R = r; r.sharedMaterial = Markers.AdditiveMatTex(1f); return h;
        }
        /// <summary>A column of light standing over a place (null = none): created, moved and removed by the caller.</summary>
        public static GameObject Column(Vector3 at, float height = 14f, float r = 0.6f, float glow = 0.45f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(go.GetComponent<Collider>()); go.name = "QF45_Column";
            go.transform.position = at + Vector3.up * height * 0.5f; go.transform.localScale = new Vector3(r * 2f, height * 0.5f, r * 2f);
            var m = go.GetComponent<Renderer>(); m.sharedMaterial = Markers.Additive(glow); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
