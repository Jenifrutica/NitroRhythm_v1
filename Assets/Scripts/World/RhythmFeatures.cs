using System.Collections.Generic;
using NitroRhythm.Audio;
using NitroRhythm.Core;
using NitroRhythm.Player;
using UnityEngine;

namespace NitroRhythm.World
{
    /// <summary>
    /// Track elements that live on the music clock (<see cref="BeatClock"/>): the player has to read the
    /// beat to get through them. Built by <c>LevelManager</c> from the features the track plan placed
    /// (see ProceduralTrackBuilder) and themed with each domain's colours. Mechanics follow the domain
    /// design of Guía 2 (circuits lit by an on-beat jump, living drums, spikes on the beat, sound walls,
    /// collapsing platforms, flight on high notes, swing dissonances, echoes of the player's mistakes).
    /// </summary>
    public static class RhythmFeatures
    {
        public static Material Glow(Color c, float intensity = 1.8f) => DomainMaterials.Glow(c * 0.25f, c, intensity);

        public static GameObject Prim(Transform parent, PrimitiveType type, string name, Material mat, Vector3 localPos, Vector3 localScale, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 euler, Vector3 scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Box trigger that hurts karts while its <see cref="RhythmHazard.Armed"/> flag is set.</summary>
        public static RhythmHazard AddHazardVolume(GameObject host, Vector3 center, Vector3 size, float damage)
        {
            BoxCollider box = host.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = center;
            box.size = size;
            RhythmHazard hazard = host.AddComponent<RhythmHazard>();
            hazard.Damage = damage;
            return hazard;
        }

        public static void SetEmission(Renderer r, Color c)
        {
            if (r == null) return;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", c);
            r.SetPropertyBlock(block);
        }
    }

    /// <summary>Damages a kart touching this trigger while armed (once per kart per cooldown).</summary>
    public class RhythmHazard : MonoBehaviour
    {
        public float Damage = 8f;
        public bool Armed = true;
        public float Cooldown = 1f;
        private readonly Dictionary<KartHealthSpeed, float> _lastHit = new Dictionary<KartHealthSpeed, float>();

        private void OnTriggerStay(Collider other)
        {
            if (!Armed) return;
            KartHealthSpeed health = other.GetComponentInParent<KartHealthSpeed>();
            if (health == null) return;
            if (_lastHit.TryGetValue(health, out float t) && Time.time - t < Cooldown) return;
            _lastHit[health] = Time.time;
            health.ApplyHazardHit(Damage);
            Rigidbody rb = health.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = new Vector3(rb.linearVelocity.x * 0.7f, Mathf.Max(rb.linearVelocity.y, 4f), rb.linearVelocity.z);
        }
    }

    // ------------------------------------------------------------------ tiles (hop on the beat)

    /// <summary>
    /// A floating tile of a hop run (Tiles-Hop style). Landing on it bounces the kart to the next tile so
    /// it lands exactly on the next beat; the player steers sideways to hit it. Landing near the centre is
    /// PERFECTO. Variants: Crumble (falls after you leave it: Bassline Abyss, Treble Spire's clouds) and
    /// Hidden (crystal path that only appears as you approach on the beat: Arpeggion).
    /// </summary>
    public class HopTile : MonoBehaviour
    {
        public enum Variant { Solid, Crumble, Hidden }

        public HopTile Next;
        public Vector3 ExitTarget;          // where the last tile sends the kart (the landing platform)
        public float HalfWidth = 1.6f;
        public Variant Kind = Variant.Solid;
        public Color Accent = Color.cyan;
        public int Index;

        /// <summary>Kart hops currently aimed at a tile (bots read it to steer).</summary>
        public static readonly Dictionary<PlayerKartController, Vector3> Targets = new Dictionary<PlayerKartController, Vector3>();

        private Renderer[] _renderers;
        private Collider _collider;
        private float _lit;
        private bool _revealed;
        private float _crumbleTimer = -1f;
        private Vector3 _home;
        private readonly HashSet<PlayerKartController> _landed = new HashSet<PlayerKartController>();

        private void Start()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            _collider = GetComponent<Collider>();
            _home = transform.position;
            if (Kind == Variant.Hidden) SetVisible(false);
            else _revealed = true;
        }

        public Vector3 Top => transform.position + Vector3.up * 0.75f;

        private void OnCollisionEnter(Collision collision)
        {
            PlayerKartController kart = collision.collider.GetComponentInParent<PlayerKartController>();
            if (kart == null) return;
            if (kart.transform.position.y < transform.position.y + 0.1f) return;   // side hit, not a landing
            Land(kart);
        }

        /// <summary>A kart landed on the tile: grade the landing and launch the hop to the next one.</summary>
        public void Land(PlayerKartController kart)
        {
            if (_landed.Contains(kart) && kart.Mode == PlayerKartController.MoveMode.Hop && _lit > 0.5f) return;
            _landed.Add(kart);
            _lit = 1f;

            // Clipped the front edge: lift the kart onto the surface so it never sticks to the side.
            float surface = Top.y + kart.FootOffset();
            if (kart.transform.position.y < surface)
            {
                Rigidbody body = kart.GetComponent<Rigidbody>();
                Vector3 p = kart.transform.position;
                p.y = surface + 0.02f;
                p.x = Mathf.Max(p.x, transform.position.x - HalfWidth + 0.4f);
                if (body != null) body.position = p; else kart.transform.position = p;
            }

            float lateral = Mathf.Abs(kart.transform.position.z - transform.position.z);
            RhythmGrade grade = lateral <= HalfWidth * 0.45f ? RhythmGrade.Perfect : RhythmGrade.Good;
            RhythmJudge.Report(kart, grade, grade == RhythmGrade.Perfect ? 120 : 50);
            SfxPlayer.Play(SfxLibrary.Jump, 0.45f, 1f + Mathf.Repeat(Index, 4) * 0.12f);

            if (Next != null) Next.Reveal();
            Vector3 target = Next != null ? Next.Top : ExitTarget;
            float spb = BeatClock.SecondsPerBeat;
            float seconds = spb;
            if (BeatClock.FromMusic)
            {
                // One beat per tile, nudged (±15 %) towards the beat grid so the run stays locked to the music.
                float nextBeat = Mathf.Round(BeatClock.Beat) + 1f;
                seconds = Mathf.Clamp(nextBeat * spb - BeatClock.SongTime, spb * 0.85f, spb * 1.15f);
            }
            if (Next == null) seconds = Mathf.Max(seconds, spb);   // the jump off the last tile is a bit longer
            Targets[kart] = target;
            kart.BeginHop(target, seconds);

            if (Kind == Variant.Crumble) _crumbleTimer = spb * 0.9f;
        }

        public void Reveal()
        {
            if (_revealed) return;
            _revealed = true;
            SetVisible(true);
            _lit = 0.8f;
        }

        private void SetVisible(bool visible)
        {
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>();
            foreach (Renderer r in _renderers) if (r != null) r.enabled = visible;
        }

        private void Update()
        {
            // Pulse on the beat; flash when landed (the "ancient circuit" lights up).
            float pulse = BeatClock.Pulse(0.3f);
            _lit = Mathf.MoveTowards(_lit, 0f, Time.deltaTime * 1.6f);
            float glow = 0.6f + pulse * 0.8f + _lit * 3f;
            if (_renderers != null)
                foreach (Renderer r in _renderers) RhythmFeatures.SetEmission(r, Accent * glow);

            if (_crumbleTimer >= 0f)
            {
                _crumbleTimer -= Time.deltaTime;
                transform.position = _home + new Vector3(Mathf.Sin(Time.time * 60f) * 0.06f, 0f, 0f);
                if (_crumbleTimer < 0f)
                {
                    if (_collider != null) _collider.enabled = false;
                    _fall = 0f;
                }
            }
            if (_fall >= 0f)
            {
                _fall += Time.deltaTime;
                transform.position = _home + Vector3.down * (_fall * _fall * 9f);
                if (_fall > 2.5f) Restore();
            }
        }

        private float _fall = -1f;

        private void Restore()
        {
            _fall = -1f;
            _crumbleTimer = -1f;
            transform.position = _home;
            if (_collider != null) _collider.enabled = true;
            _landed.Clear();
        }
    }

    /// <summary>The runway's end: crossing it launches the kart onto the first tile of the run.</summary>
    public class HopStart : MonoBehaviour
    {
        public HopTile First;

        private void OnTriggerEnter(Collider other)
        {
            PlayerKartController kart = other.GetComponentInParent<PlayerKartController>();
            if (kart == null || First == null || kart.Mode != PlayerKartController.MoveMode.Drive) return;
            // A fall in the run sends the kart back here, not to a checkpoint far behind.
            LevelManager.Instance?.SetRespawnPoint(new Vector3(transform.position.x - 8f, 0f, 0f));
            First.Reveal();
            float spb = BeatClock.SecondsPerBeat;
            float seconds = spb;
            if (BeatClock.FromMusic)
            {
                float nextBeat = Mathf.Round(BeatClock.Beat) + 1f;
                seconds = Mathf.Clamp(nextBeat * spb - BeatClock.SongTime, spb * 0.75f, spb * 1.5f);
            }
            HopTile.Targets[kart] = First.Top;
            kart.BeginHop(First.Top, seconds);
        }
    }

    // ------------------------------------------------------------------ spikes on the beat

    /// <summary>
    /// A row of spikes that shoots up on the beats of its pattern (Percusalia's rhythmic traps). They glow
    /// a beat before rising: cross while they are down, or jump them.
    /// </summary>
    public class BeatSpikes : MonoBehaviour
    {
        public bool[] Pattern = { true, false, true, false };   // per beat of the bar: up?
        public float Height = 1.6f;
        public Color Accent = Color.red;
        public float BeatOffset;                                  // Noctua: swung / shifted timing
        public bool Swing;

        private Transform[] _spikes = new Transform[0];
        private Renderer[] _renderers = new Renderer[0];
        private RhythmHazard _hazard;

        public void Build(float halfWidth, Material mat)
        {
            int count = Mathf.Max(3, Mathf.RoundToInt(halfWidth * 2f / 1.2f));
            _spikes = new Transform[count];
            _renderers = new Renderer[count];
            Mesh cone = ProceduralMeshes.Cone(0.45f, Height, 6);
            for (int i = 0; i < count; i++)
            {
                float z = Mathf.Lerp(-halfWidth + 0.6f, halfWidth - 0.6f, count == 1 ? 0.5f : i / (count - 1f));
                GameObject spike = RhythmFeatures.MeshObject(transform, $"Spike{i}", cone, mat, new Vector3(0f, 0f, z), Vector3.zero, Vector3.one);
                _spikes[i] = spike.transform;
                _renderers[i] = spike.GetComponent<Renderer>();
            }
            // Base plate: shows where the trap is even when the spikes are down.
            RhythmFeatures.Prim(transform, PrimitiveType.Cube, "Plate", mat, new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.06f, halfWidth * 2f));
            _hazard = RhythmFeatures.AddHazardVolume(gameObject, new Vector3(0f, Height * 0.45f, 0f), new Vector3(1.2f, Height * 0.9f, halfWidth * 2f), 8f);
        }

        private bool UpOn(int beat) => Pattern.Length > 0 && Pattern[((beat % Pattern.Length) + Pattern.Length) % Pattern.Length];

        private void Update()
        {
            float beat = (Swing ? BeatClock.SwungBeat() : BeatClock.Beat) + BeatOffset;
            int index = Mathf.FloorToInt(beat);
            float phase = beat - index;
            bool up = UpOn(index);
            bool nextUp = UpOn(index + 1);
            // Rise fast on the beat, hold, retract over the last fifth of the beat.
            float h = up ? (phase < 0.12f ? phase / 0.12f : (phase > 0.8f && !nextUp ? 1f - (phase - 0.8f) / 0.2f : 1f)) : 0f;
            float warn = !up && nextUp ? Mathf.Clamp01((phase - 0.4f) / 0.6f) : 0f;
            for (int i = 0; i < _spikes.Length; i++)
            {
                _spikes[i].localScale = new Vector3(1f, Mathf.Max(0.05f, h), 1f);
                RhythmFeatures.SetEmission(_renderers[i], Accent * (0.4f + h * 2.2f + warn * 2.5f * (0.5f + 0.5f * Mathf.Sin(Time.time * 40f))));
            }
            if (_hazard != null) _hazard.Armed = h > 0.45f;
        }
    }

    // ------------------------------------------------------------------ sound walls (lanes on the beat)

    /// <summary>
    /// A wall of sound across the track with three lanes; one lane opens on each beat following a
    /// pattern (Arpeggion's sound walls, Echoris' reflected barriers). Be in the open lane when you reach
    /// it, or double-jump over it.
    /// </summary>
    public class BeatGate : MonoBehaviour
    {
        public int[] OpenLanes = { 0, 1, 2, 1 };   // open lane per beat (0 = left, 1 = centre, 2 = right)
        public Color Accent = Color.magenta;
        public float Height = 2.6f;

        private Renderer[] _panels = new Renderer[3];
        private RhythmHazard[] _hazards = new RhythmHazard[3];
        private Transform[] _arrows = new Transform[3];

        public void Build(float halfWidth, Material panelMat, Material frameMat)
        {
            float laneWidth = halfWidth * 2f / 3f;
            for (int lane = 0; lane < 3; lane++)
            {
                // Lane 0 is the player's left: +z (the track runs along +x).
                float z = halfWidth - laneWidth * (lane + 0.5f);
                GameObject holder = new GameObject($"Lane{lane}");
                holder.transform.SetParent(transform, false);
                holder.transform.localPosition = new Vector3(0f, 0f, z);
                GameObject panel = RhythmFeatures.Prim(holder.transform, PrimitiveType.Cube, "Panel", panelMat, new Vector3(0f, Height * 0.5f, 0f), new Vector3(0.35f, Height, laneWidth - 0.25f));
                _panels[lane] = panel.GetComponent<Renderer>();
                _hazards[lane] = RhythmFeatures.AddHazardVolume(holder, new Vector3(0f, Height * 0.5f, 0f), new Vector3(0.9f, Height, laneWidth - 0.3f), 10f);
                GameObject arrow = RhythmFeatures.MeshObject(holder.transform, "Arrow", ProceduralMeshes.Cone(0.5f, 0.9f, 3), frameMat,
                    new Vector3(-0.6f, 0.3f, 0f), new Vector3(0f, 0f, 90f), Vector3.one);
                _arrows[lane] = arrow.transform;
            }
            // Frame posts at the edges and between lanes.
            for (int i = 0; i <= 3; i++)
            {
                float z = halfWidth - laneWidth * i;
                RhythmFeatures.Prim(transform, PrimitiveType.Cube, $"Post{i}", frameMat, new Vector3(0f, Height * 0.5f + 0.2f, z), new Vector3(0.45f, Height + 0.4f, 0.25f));
            }
            RhythmFeatures.Prim(transform, PrimitiveType.Cube, "Top", frameMat, new Vector3(0f, Height + 0.4f, 0f), new Vector3(0.45f, 0.18f, halfWidth * 2f));
        }

        public int OpenLaneAt(int beat) => OpenLanes[((beat % OpenLanes.Length) + OpenLanes.Length) % OpenLanes.Length];

        private void Update()
        {
            int beat = BeatClock.BeatIndex;
            float phase = BeatClock.Phase;
            int open = OpenLaneAt(beat);
            int next = OpenLaneAt(beat + 1);
            for (int lane = 0; lane < 3; lane++)
            {
                bool isOpen = lane == open;
                _hazards[lane].Armed = !isOpen;
                _panels[lane].enabled = !isOpen;
                bool upcoming = lane == next && phase > 0.5f;
                RhythmFeatures.SetEmission(_panels[lane], Accent * (isOpen ? 0f : 1.4f + BeatClock.Pulse(0.2f) * 1.5f));
                _arrows[lane].gameObject.SetActive(isOpen || upcoming);
                _arrows[lane].localScale = Vector3.one * (isOpen ? 1.2f : 0.7f + 0.3f * Mathf.Sin(Time.time * 30f));
            }
        }
    }

    // ------------------------------------------------------------------ living drums

    /// <summary>
    /// Percusalia's living drum: on the beats of its pattern it booms and sends a sound wave down the track
    /// towards the karts. Jump the wave.
    /// </summary>
    public class DrumWave : MonoBehaviour
    {
        public bool[] Pattern = { true, false, false, false, true, false, false, false };
        public float WaveSpeed = 16f;
        public float Travel = 30f;
        public float HalfWidth = 6f;
        public Color Accent = new Color(1f, 0.6f, 0.1f);
        public Transform DrumHead;

        private int _lastBeat = int.MinValue;
        private readonly List<(Transform t, float age)> _waves = new List<(Transform, float)>();
        private Material _waveMat;
        private float _boom;

        private void Start()
        {
            _waveMat = RhythmFeatures.Glow(Accent, 2.4f);
        }

        private void Update()
        {
            int beat = BeatClock.BeatIndex;
            if (beat != _lastBeat)
            {
                _lastBeat = beat;
                if (Pattern.Length > 0 && Pattern[((beat % Pattern.Length) + Pattern.Length) % Pattern.Length]) Emit();
            }

            _boom = Mathf.MoveTowards(_boom, 0f, Time.deltaTime * 4f);
            if (DrumHead != null) DrumHead.localScale = new Vector3(1f + _boom * 0.25f, 1f - _boom * 0.2f, 1f + _boom * 0.25f);

            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                (Transform t, float age) = _waves[i];
                age += Time.deltaTime;
                if (t == null || age * WaveSpeed > Travel)
                {
                    if (t != null) Destroy(t.gameObject);
                    _waves.RemoveAt(i);
                    continue;
                }
                t.localPosition = new Vector3(-age * WaveSpeed, 0.35f, 0f);
                float fade = 1f - age * WaveSpeed / Travel;
                t.localScale = new Vector3(0.5f, 0.7f * fade + 0.2f, HalfWidth * 2f);
                _waves[i] = (t, age);
            }
        }

        private void Emit()
        {
            _boom = 1f;
            GameObject wave = RhythmFeatures.Prim(transform, PrimitiveType.Cube, "Wave", _waveMat, new Vector3(0f, 0.35f, 0f), new Vector3(0.5f, 0.9f, HalfWidth * 2f));
            RhythmFeatures.AddHazardVolume(wave, Vector3.zero, Vector3.one, 7f);
            Rigidbody rb = wave.AddComponent<Rigidbody>();
            rb.isKinematic = true;   // moving triggers need a rigidbody to report contacts
            _waves.Add((wave.transform, 0f));
        }
    }

    // ------------------------------------------------------------------ collapsing platforms

    /// <summary>Bassline Abyss: the platform trembles when a kart lands and falls into the void a beat later.</summary>
    public class CollapsePlatform : MonoBehaviour
    {
        public float Beats = 1.5f;
        private float _timer = -1f;
        private float _fall = -1f;
        private Vector3 _home;
        private Collider _collider;

        private void Start()
        {
            _home = transform.position;
            _collider = GetComponent<Collider>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_timer >= 0f || _fall >= 0f) return;
            if (collision.collider.GetComponentInParent<PlayerKartController>() == null) return;
            _timer = BeatClock.SecondsPerBeat * Beats;
        }

        private void Update()
        {
            if (_timer >= 0f)
            {
                _timer -= Time.deltaTime;
                transform.position = _home + new Vector3(0f, Mathf.Sin(Time.time * 55f) * 0.05f, 0f);
                if (_timer < 0f) _fall = 0f;
            }
            if (_fall >= 0f)
            {
                _fall += Time.deltaTime;
                transform.position = _home + Vector3.down * (_fall * _fall * 7f);
                if (_fall > 0.6f && _collider != null) _collider.enabled = false;
                if (_fall > 3.5f)
                {
                    _fall = -1f;
                    transform.position = _home;
                    if (_collider != null) _collider.enabled = true;
                }
            }
        }
    }

    // ------------------------------------------------------------------ flight

    /// <summary>Launch pad of a flight section (Treble Spire: "high notes push you up").</summary>
    public class LaunchPad : MonoBehaviour
    {
        public float Seconds = 4f;
        public float Speed = 30f;
        public float Ceiling = 16f;

        private void OnTriggerEnter(Collider other)
        {
            PlayerKartController kart = other.GetComponentInParent<PlayerKartController>();
            if (kart == null || kart.Mode != PlayerKartController.MoveMode.Drive) return;
            LevelManager.Instance?.SetRespawnPoint(new Vector3(transform.position.x - 8f, 0f, 0f));
            kart.BeginFlight(Seconds, Mathf.Max(Speed, kart.CurrentSpeed), Ceiling);
            SfxPlayer.Play(SfxLibrary.Boost, 0.8f, 1.2f);
        }
    }

    /// <summary>A ring of the flight path, glowing on its beat: fly through it on the beat for a PERFECTO.</summary>
    public class FlightRing : MonoBehaviour
    {
        public Color Accent = Color.white;
        public static readonly List<FlightRing> Active = new List<FlightRing>();
        private Renderer _renderer;
        private float _hit;
        private readonly HashSet<PlayerKartController> _passed = new HashSet<PlayerKartController>();

        private void OnEnable() { Active.Add(this); }
        private void OnDisable() { Active.Remove(this); }

        private void Start() { _renderer = GetComponentInChildren<Renderer>(); }

        private void OnTriggerEnter(Collider other)
        {
            PlayerKartController kart = other.GetComponentInParent<PlayerKartController>();
            if (kart == null || _passed.Contains(kart)) return;
            _passed.Add(kart);
            _hit = 1f;
            RhythmGrade grade = RhythmJudge.JudgeNow(kart);
            if (grade == RhythmGrade.Miss) RhythmJudge.Report(kart, RhythmGrade.Good, 40);   // through the ring, off the beat
            SfxPlayer.Play(SfxLibrary.Goal, 0.35f, 1.4f);
        }

        /// <summary>The next ring ahead of x (bots aim for it while flying).</summary>
        public static FlightRing NextAhead(float x)
        {
            FlightRing best = null;
            foreach (FlightRing r in Active)
            {
                if (r == null || r.transform.position.x < x + 1f) continue;
                if (best == null || r.transform.position.x < best.transform.position.x) best = r;
            }
            return best;
        }

        private void Update()
        {
            _hit = Mathf.MoveTowards(_hit, 0f, Time.deltaTime * 2f);
            transform.localRotation = Quaternion.Euler(0f, 90f, Time.time * 40f);
            transform.localScale = Vector3.one * (1f + BeatClock.Pulse(0.3f) * 0.1f + _hit * 0.4f);
            RhythmFeatures.SetEmission(_renderer, Accent * (1.2f + BeatClock.Pulse(0.3f) * 2f + _hit * 4f));
        }
    }

    // ------------------------------------------------------------------ dissonances (Noctua Chord)

    /// <summary>A wandering dissonance: drifts between lanes on the swung eighth notes of the jazz groove.</summary>
    public class Dissonance : MonoBehaviour
    {
        public float HalfWidth = 5f;
        public int Seed;
        private float _baseY;
        private Vector3 _origin;

        private void Start()
        {
            _origin = transform.position;
            _baseY = _origin.y;
        }

        private float LaneZ(int step)
        {
            int h = (step * 73856093) ^ (Seed * 19349663);
            int lane = ((h % 3) + 3) % 3;
            return (lane - 1) * HalfWidth * 0.62f;
        }

        private void Update()
        {
            float eighth = BeatClock.SwungBeat() * 2f;
            int step = Mathf.FloorToInt(eighth);
            float f = eighth - step;
            float z = Mathf.Lerp(LaneZ(step), LaneZ(step + 1), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f * 1.6f)));
            transform.position = new Vector3(_origin.x, _baseY + Mathf.Sin(Time.time * 3f + Seed) * 0.3f, z);
        }
    }

    // ------------------------------------------------------------------ echoes (Echoris)

    /// <summary>Records a kart's recent path so an echo can replay it.</summary>
    public class PathRecorder : MonoBehaviour
    {
        public readonly List<(float t, Vector3 p, Quaternion r)> Samples = new List<(float, Vector3, Quaternion)>();

        private void FixedUpdate()
        {
            Samples.Add((Time.time, transform.position, transform.rotation));
            while (Samples.Count > 0 && Time.time - Samples[0].t > 4f) Samples.RemoveAt(0);
        }

        public bool SampleAt(float time, out Vector3 position, out Quaternion rotation)
        {
            position = transform.position;
            rotation = transform.rotation;
            if (Samples.Count == 0 || time < Samples[0].t) return false;
            for (int i = Samples.Count - 1; i >= 0; i--)
            {
                if (Samples[i].t <= time)
                {
                    position = Samples[i].p;
                    rotation = Samples[i].r;
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Echoris: every off-beat action creates a hostile echo of the kart that replays its path a moment
    /// later ("mistakes multiply in the mirrors"). Touching your own echo hurts.
    /// </summary>
    public class EchoGhost : MonoBehaviour
    {
        public PathRecorder Source;
        public float Delay = 1.4f;
        public float Life = 6f;
        private float _age;
        private Renderer[] _renderers;

        public static EchoGhost Spawn(PlayerKartController kart, Color color)
        {
            PathRecorder recorder = kart.GetComponent<PathRecorder>();
            if (recorder == null) return null;
            GameObject root = new GameObject("Echo");
            root.transform.SetPositionAndRotation(kart.transform.position, kart.transform.rotation);
            root.transform.localScale = kart.transform.lossyScale;
            Material ghost = RhythmFeatures.Glow(color, 2.2f);
            foreach (MeshFilter mf in kart.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null || !mf.GetComponent<MeshRenderer>().enabled) continue;
                GameObject part = new GameObject("Part");
                part.transform.SetParent(root.transform, false);
                part.transform.position = mf.transform.position;
                part.transform.rotation = mf.transform.rotation;
                part.transform.localScale = Vector3.Scale(mf.transform.lossyScale, new Vector3(1f / root.transform.lossyScale.x, 1f / root.transform.lossyScale.y, 1f / root.transform.lossyScale.z));
                part.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                MeshRenderer mr = part.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ghost;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (SkinnedMeshRenderer smr in kart.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh baked = new Mesh();
                smr.BakeMesh(baked);
                GameObject part = new GameObject("Pilot");
                part.transform.SetParent(root.transform, false);
                part.transform.position = smr.transform.position;
                part.transform.rotation = smr.transform.rotation;
                part.AddComponent<MeshFilter>().sharedMesh = baked;
                part.AddComponent<MeshRenderer>().sharedMaterial = ghost;
            }
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.8f, 0.8f, 0.8f);
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            RhythmHazard hazard = root.AddComponent<RhythmHazard>();
            hazard.Damage = 6f;
            hazard.Armed = false;   // harmless until it starts chasing
            EchoGhost echo = root.AddComponent<EchoGhost>();
            echo.Source = recorder;
            return echo;
        }

        private void Start() { _renderers = GetComponentsInChildren<Renderer>(); }

        private void Update()
        {
            _age += Time.deltaTime;
            if (Source == null || _age > Life) { Destroy(gameObject); return; }
            if (Source.SampleAt(Time.time - Delay, out Vector3 p, out Quaternion r))
            {
                transform.SetPositionAndRotation(p + Vector3.up * 0.05f, r);
            }
            RhythmHazard hazard = GetComponent<RhythmHazard>();
            if (hazard != null) hazard.Armed = _age > Delay + 0.3f;
            float flicker = (_age > Life - 1f ? (Life - _age) : 1f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 25f));
            if (_renderers != null) foreach (Renderer rr in _renderers) rr.enabled = flicker > 0.15f;
        }
    }
}
