using UnityEngine;

namespace NitroRhythm.Player
{
    /// <summary>
    /// Game-feel effects of a kart: neon light trails while boosting, a dust ring on hard landings,
    /// sparks when the villain hits it, and a confetti burst when it crosses the goal.
    /// </summary>
    public class KartFx : MonoBehaviour
    {
        private TrailRenderer[] _trails = new TrailRenderer[0];
        private PlayerKartController _kart;
        private ParticleSystem _dust, _sparks;
        private Color _accent = Color.cyan;

        public static KartFx Install(GameObject kart, Color accent)
        {
            KartFx fx = kart.GetComponent<KartFx>();
            if (fx == null) fx = kart.AddComponent<KartFx>();
            fx._accent = accent;
            return fx;
        }

        private void Start()
        {
            _kart = GetComponent<PlayerKartController>();

            // Two trails at the rear corners, in world units (the kart root is scaled non-uniformly).
            Vector3 s = transform.lossyScale;
            _trails = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject t = new GameObject(i == 0 ? "BoostTrailL" : "BoostTrailR");
                t.transform.SetParent(transform, false);
                t.transform.localPosition = new Vector3((i == 0 ? -0.75f : 0.75f) / Mathf.Max(0.01f, s.x), 0.25f / Mathf.Max(0.01f, s.y), -1.6f / Mathf.Max(0.01f, s.z));
                TrailRenderer trail = t.AddComponent<TrailRenderer>();
                trail.time = 0.5f;
                trail.minVertexDistance = 0.2f;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(1f, 0f));
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.sharedMaterial = NitroRhythm.World.DomainMaterials.Particle(Color.white);
                Gradient g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.Lerp(_accent, Color.white, 0.4f), 0f), new GradientColorKey(_accent, 1f) },
                          new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = g;
                trail.emitting = false;
                _trails[i] = trail;
            }

            _dust = Burst("LandingDust", new Color(1f, 1f, 1f, 0.7f), 0.35f, 0.8f, 6f, 0.6f, 0.4f);
            _sparks = Burst("HitSparks", new Color(1f, 0.55f, 0.2f), 0.12f, 0.5f, 14f, 0.45f, 1.2f);

            KartAnimator animator = GetComponent<KartAnimator>();
            if (animator != null) animator.Landed += OnLanded;
            KartHealthSpeed.Hit += OnHit;
        }

        private void OnDestroy()
        {
            KartHealthSpeed.Hit -= OnHit;
            KartAnimator animator = GetComponent<KartAnimator>();
            if (animator != null) animator.Landed -= OnLanded;
        }

        private void Update()
        {
            bool boosting = _kart != null && _kart.IsBoosting;
            foreach (TrailRenderer t in _trails) if (t != null) t.emitting = boosting;
        }

        private void OnLanded(float impact)
        {
            if (_dust == null || impact < 0.25f) return;
            _dust.transform.position = transform.position + Vector3.down * 0.3f;
            _dust.Emit(Mathf.RoundToInt(Mathf.Lerp(10f, 28f, impact)));
        }

        private void OnHit(KartHealthSpeed who, float damage)
        {
            if (who == null || who.gameObject != gameObject || _sparks == null) return;
            _sparks.transform.position = transform.position + Vector3.up * 0.8f;
            _sparks.Emit(36);
        }

        private ParticleSystem Burst(string name, Color color, float size, float lifetime, float speed, float spread, float gravity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform.parent, false);   // world space, not scaled with the kart
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
            main.gravityModifier = gravity;
            main.maxParticles = 200;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;   // only explicit Emit() bursts
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = spread;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = NitroRhythm.World.DomainMaterials.Particle(Color.white);
            ps.Play();
            return ps;
        }

        /// <summary>Confetti burst (goal, podium): neon pieces that fall and fade.</summary>
        public static void Confetti(Vector3 position)
        {
            GameObject go = new GameObject("Confetti");
            go.transform.position = position + Vector3.up * 1.5f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.1f;
            Gradient colors = new Gradient();
            colors.SetKeys(new[] { new GradientColorKey(new Color(0.2f, 0.8f, 1f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0.75f), 0.35f),
                                   new GradientColorKey(new Color(1f, 0.8f, 0.15f), 0.7f), new GradientColorKey(new Color(0.25f, 1f, 0.55f), 1f) },
                           new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            main.maxParticles = 300;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 180) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.6f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = NitroRhythm.World.DomainMaterials.Particle(Color.white);
            ps.Play();
            Destroy(go, 4f);
        }
    }
}
