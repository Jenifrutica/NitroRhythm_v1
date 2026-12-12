using System.Collections.Generic;
using NitroRhythm.Audio;
using NitroRhythm.World;
using UnityEngine;

namespace NitroRhythm.Core
{
    /// <summary>Builds the rhythm sections of the track plan (tiles, flights, beat traps) into the scene.</summary>
    public partial class LevelManager
    {
        /// <summary>X ranges with no floor (hop runs, flights): the AI villain hovers across them.</summary>
        public List<Vector2> FeatureZones { get; } = new List<Vector2>();

        public bool InFeatureZone(float x)
        {
            foreach (Vector2 zone in FeatureZones) if (x >= zone.x && x <= zone.y) return true;
            return false;
        }

        private void SpawnRhythmFeature(TrackSegment segment, GameObject platform, int level, ProceduralTrackPlan plan)
        {
            DomainTheme theme = DomainTheme.Current;
            Color accent = theme != null ? theme.accent : Color.cyan;
            Color hazard = theme != null ? theme.hazardColor : new Color(1f, 0.3f, 0.2f);
            float top = _platformHeight;
            float mid = segment.startX + segment.length * 0.5f;
            float beat = segment.beatDistance > 0f ? segment.beatDistance : 12f;
            int seed = Mathf.RoundToInt(segment.startX * 13f);

            switch (segment.feature)
            {
                case TrackFeature.HopRun:
                    SpawnHopRun(segment, plan.domainId, accent, beat);
                    break;
                case TrackFeature.Flight:
                    SpawnFlight(segment, accent, beat);
                    break;
                case TrackFeature.Spikes:
                {
                    // One row on short platforms, two rows a beat apart (alternating) on long ones.
                    int rows = segment.length > beat * 1.4f ? 2 : 1;
                    for (int r = 0; r < rows; r++)
                    {
                        float x = rows == 1 ? mid : segment.startX + segment.length * (0.33f + r * 0.34f);
                        BeatSpikes spikes = NewFeature<BeatSpikes>("BeatSpikes", new Vector3(x, top, 0f));
                        spikes.Accent = hazard;
                        spikes.Swing = plan.domainId == "noctua_chord";
                        spikes.Pattern = r % 2 == 0 ? new[] { true, false, true, false } : new[] { false, true, false, true };
                        if (plan.domainId == "void_crescendo") spikes.Pattern = new[] { true, true, false, true, false, false, true, false };
                        spikes.Build(_trackHalfWidth, RhythmFeatures.Glow(hazard, 1.4f));
                    }
                    break;
                }
                case TrackFeature.Gate:
                {
                    BeatGate gate = NewFeature<BeatGate>("SoundWall", new Vector3(mid, top, 0f));
                    gate.Accent = plan.domainId == "echoris" ? new Color(0.4f, 0.8f, 1f) : Color.Lerp(accent, Color.magenta, 0.35f);
                    // Patterns: simple sweep early, jumps across the track in the later domains.
                    gate.OpenLanes = level <= 2 ? new[] { 0, 1, 2, 1 } : (level <= 5 ? new[] { 0, 2, 1, 2 } : new[] { 2, 0, 1, 0, 2, 1 });
                    gate.Build(_trackHalfWidth, RhythmFeatures.Glow(gate.Accent, 1.6f), RhythmFeatures.Glow(Color.Lerp(gate.Accent, Color.white, 0.5f), 2f));
                    break;
                }
                case TrackFeature.Drum:
                {
                    float x = segment.startX + segment.length - 1f;
                    DrumWave drum = NewFeature<DrumWave>("LivingDrum", new Vector3(x, top, 0f));
                    drum.HalfWidth = _trackHalfWidth;
                    drum.Travel = Mathf.Max(8f, segment.length - 2f);
                    drum.Accent = Color.Lerp(hazard, new Color(1f, 0.75f, 0.2f), 0.5f);
                    drum.Pattern = level <= 1 ? new[] { true, false, false, false } : new[] { true, false, true, false };
                    // The drum itself stands at the side of the track: shell + glowing head that booms.
                    Material shell = RhythmFeatures.Glow(new Color(0.55f, 0.25f, 0.08f), 0.4f);
                    GameObject body = RhythmFeatures.Prim(drum.transform, PrimitiveType.Cylinder, "Shell", shell, new Vector3(0.5f, 2.2f, _trackHalfWidth + 3f), new Vector3(4.6f, 2.2f, 4.6f));
                    RhythmFeatures.Prim(body.transform, PrimitiveType.Cylinder, "Head", RhythmFeatures.Glow(drum.Accent, 2.2f), new Vector3(0f, 1.02f, 0f), new Vector3(1.04f, 0.04f, 1.04f));
                    drum.DrumHead = body.transform;
                    break;
                }
                case TrackFeature.Collapse:
                {
                    if (platform != null && platform.GetComponent<CollapsePlatform>() == null)
                    {
                        platform.AddComponent<CollapsePlatform>().Beats = level >= 6 ? 1f : 1.5f;
                    }
                    break;
                }
                case TrackFeature.Dissonance:
                {
                    int count = segment.length > beat * 1.4f ? 2 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        float x = segment.startX + segment.length * (count == 1 ? 0.5f : 0.3f + i * 0.4f);
                        Dissonance orb = NewFeature<Dissonance>("Dissonance", new Vector3(x, top + 1.1f, 0f));
                        orb.HalfWidth = _trackHalfWidth;
                        orb.Seed = seed + i * 7;
                        Material violet = RhythmFeatures.Glow(new Color(0.65f, 0.35f, 1f), 2.4f);
                        RhythmFeatures.Prim(orb.transform, PrimitiveType.Sphere, "Core", violet, Vector3.zero, Vector3.one * 1.1f);
                        for (int s = 0; s < 6; s++)
                        {
                            GameObject spike = RhythmFeatures.MeshObject(orb.transform, "Spike", ProceduralMeshes.Cone(0.22f, 0.8f, 5), violet, Vector3.zero,
                                new Vector3(s < 2 ? s * 180f : 90f, s >= 2 ? (s - 2) * 90f : 0f, 0f), Vector3.one);
                            spike.transform.localPosition = spike.transform.up * 0.45f;
                        }
                        PropAnimator spin = orb.gameObject.AddComponent<PropAnimator>();
                        spin.Spin = new Vector3(60f, 120f, 0f);
                        RhythmFeatures.AddHazardVolume(orb.gameObject, Vector3.zero, Vector3.one * 1.6f, 8f);
                        Rigidbody rb = orb.gameObject.AddComponent<Rigidbody>();
                        rb.isKinematic = true;
                    }
                    break;
                }
            }
        }

        private T NewFeature<T>(string name, Vector3 position) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_levelParent, true);
            go.transform.position = position;
            _spawnedObjects.Add(go);
            return go.AddComponent<T>();
        }

        private void SpawnHopRun(TrackSegment segment, string domainId, Color accent, float beat)
        {
            float gapStart = segment.startX + segment.length;
            float gapEnd = gapStart + segment.gap;
            FeatureZones.Add(new Vector2(gapStart - 1f, gapEnd + 1f));

            HopTile.Variant variant = domainId == "bassline_abyss" || domainId == "treble_spire" || domainId == "void_crescendo"
                ? HopTile.Variant.Crumble
                : (domainId == "arpeggion" ? HopTile.Variant.Hidden : HopTile.Variant.Solid);
            float laneSpacing = Mathf.Min(4.2f, _trackHalfWidth * 0.6f);

            HopTile previous = null, first = null;
            int count = segment.lanes.Length;
            for (int b = 0; b < count; b++)
            {
                float x = gapStart + beat * (b + 0.5f);
                // Lane -1 = player's left = +z.
                float z = -segment.lanes[b] * laneSpacing;
                float y = _platformHeight + segment.heights[b] * 1.2f - 0.4f;
                HopTile tile = BuildTile(domainId, variant, new Vector3(x, y, z), accent, b);
                if (previous != null) previous.Next = tile;
                else first = tile;
                previous = tile;
            }
            if (previous != null) previous.ExitTarget = new Vector3(gapEnd + 2.5f, _platformHeight + 0.6f, 0f);

            // Runway end: crossing it launches the kart onto the first tile.
            GameObject start = new GameObject("HopStart");
            start.transform.SetParent(_levelParent, true);
            // Tall: a kart that jumps at the edge still enters the run.
            start.transform.position = new Vector3(gapStart - 1.2f, _platformHeight + 4f, 0f);
            BoxCollider trigger = start.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2f, 8f, _trackHalfWidth * 2f + 2f);
            start.AddComponent<HopStart>().First = first;
            _spawnedObjects.Add(start);

            // Arrow strip on the runway announcing the hop run.
            Material chevrons = RhythmFeatures.Glow(accent, 2f);
            for (int i = 0; i < 3; i++)
            {
                RhythmFeatures.MeshObject(start.transform, "Chevron", ProceduralMeshes.Cone(0.9f, 1.2f, 3), chevrons,
                    new Vector3(-6f + i * 1.8f, -3.95f, 0f), new Vector3(0f, 0f, -90f), new Vector3(1f, 1f, 0.15f));
            }
        }

        private HopTile BuildTile(string domainId, HopTile.Variant variant, Vector3 position, Color accent, int index)
        {
            GameObject tileObject = new GameObject($"HopTile{index}");
            tileObject.transform.SetParent(_levelParent, true);
            tileObject.transform.position = position;
            _spawnedObjects.Add(tileObject);

            BoxCollider box = tileObject.AddComponent<BoxCollider>();
            box.size = new Vector3(4f, 0.7f, 4f);
            box.center = new Vector3(0f, 0.4f, 0f);

            Color tint = accent;
            Material face = RhythmFeatures.Glow(tint, 1.4f);
            switch (domainId)
            {
                case "percusalia":
                {
                    // A drum head: shell + glowing skin.
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Cylinder, "Shell", RhythmFeatures.Glow(new Color(0.5f, 0.22f, 0.07f), 0.5f), new Vector3(0f, 0.1f, 0f), new Vector3(4f, 0.35f, 4f));
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Cylinder, "Skin", face, new Vector3(0f, 0.47f, 0f), new Vector3(3.7f, 0.04f, 3.7f));
                    break;
                }
                case "arpeggion":
                {
                    RhythmFeatures.MeshObject(tileObject.transform, "Crystal", ProceduralMeshes.Crystal(2.1f, 0.9f, 6), face, new Vector3(0f, -0.3f, 0f), Vector3.zero, Vector3.one);
                    break;
                }
                case "treble_spire":
                {
                    Material cloud = RhythmFeatures.Glow(new Color(0.85f, 0.9f, 1f), 0.9f);
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Sphere, "Cloud", cloud, new Vector3(0f, 0.15f, 0f), new Vector3(4.4f, 1f, 4.2f));
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Sphere, "Puff", cloud, new Vector3(0.9f, 0.3f, 0.6f), new Vector3(1.6f, 0.8f, 1.6f));
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Cylinder, "Glow", face, new Vector3(0f, 0.46f, 0f), new Vector3(3.2f, 0.03f, 3.2f));
                    break;
                }
                default:
                {
                    // Circuit tile: dark slab with a glowing inlay that lights up when you land on the beat.
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Cube, "Slab", RhythmFeatures.Glow(Color.Lerp(tint, Color.black, 0.75f), 0.3f), new Vector3(0f, 0.1f, 0f), new Vector3(4f, 0.5f, 4f));
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Cube, "Inlay", face, new Vector3(0f, 0.37f, 0f), new Vector3(3.4f, 0.05f, 3.4f));
                    break;
                }
            }

            // Every tile: a glowing rim (reads from far away) and a floating crystal keel underneath.
            if (domainId != "treble_spire")
            {
                Material rim = RhythmFeatures.Glow(Color.Lerp(tint, Color.white, 0.35f), 3f);
                for (int side = 0; side < 4; side++)
                {
                    bool alongX = side < 2;
                    float offset = (side % 2 == 0 ? 1f : -1f) * 1.95f;
                    RhythmFeatures.Prim(tileObject.transform, PrimitiveType.Cube, "Rim", rim,
                        alongX ? new Vector3(0f, 0.5f, offset) : new Vector3(offset, 0.5f, 0f),
                        alongX ? new Vector3(4f, 0.14f, 0.16f) : new Vector3(0.16f, 0.14f, 4f));
                }
                RhythmFeatures.MeshObject(tileObject.transform, "Keel", ProceduralMeshes.Cone(1.9f, 3.2f, 6),
                    RhythmFeatures.Glow(Color.Lerp(tint, Color.black, 0.55f), 0.8f), new Vector3(0f, -0.15f, 0f), new Vector3(180f, 0f, 0f), Vector3.one);
            }

            HopTile tile = tileObject.AddComponent<HopTile>();
            tile.Kind = variant;
            tile.Accent = tint;
            tile.Index = index;
            tile.HalfWidth = 2f;
            return tile;
        }

        private void SpawnFlight(TrackSegment segment, Color accent, float beat)
        {
            float gapStart = segment.startX + segment.length;
            float gapEnd = gapStart + segment.gap;
            FeatureZones.Add(new Vector2(gapStart - 1f, gapEnd + 1f));

            // Launch pad at the runway's end: a glowing ramp of chevrons.
            GameObject pad = new GameObject("LaunchPad");
            pad.transform.SetParent(_levelParent, true);
            pad.transform.position = new Vector3(gapStart - 2.5f, _platformHeight + 0.1f, 0f);
            BoxCollider trigger = pad.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 2.5f, _trackHalfWidth * 2f);
            trigger.center = new Vector3(0f, 1.2f, 0f);
            LaunchPad launch = pad.AddComponent<LaunchPad>();
            float spb = beat / 34f;
            launch.Speed = beat / Mathf.Max(0.1f, spb);
            launch.Seconds = segment.gap / Mathf.Max(1f, launch.Speed) + 0.4f;
            launch.Ceiling = _platformHeight + 13f;
            Material padGlow = RhythmFeatures.Glow(Color.Lerp(accent, Color.white, 0.3f), 2.4f);
            RhythmFeatures.Prim(pad.transform, PrimitiveType.Cube, "Pad", padGlow, new Vector3(0f, 0.02f, 0f), new Vector3(3f, 0.08f, _trackHalfWidth * 1.6f));
            for (int i = 0; i < 3; i++)
            {
                RhythmFeatures.MeshObject(pad.transform, "Chevron", ProceduralMeshes.Cone(0.9f, 1.2f, 3), padGlow,
                    new Vector3(-1f + i * 1f, 0.12f, 0f), new Vector3(0f, 0f, -90f), new Vector3(1f, 1f, 0.12f));
            }
            _spawnedObjects.Add(pad);

            // Rings on the beats, following the melody up and down.
            Mesh torus = ProceduralMeshes.Torus(2.1f, 0.16f, 32, 8);
            for (int b = 0; b < segment.lanes.Length; b++)
            {
                float x = gapStart + beat * (b + 0.5f);
                float z = -segment.lanes[b] * Mathf.Min(3f, _trackHalfWidth * 0.45f);
                float y = _platformHeight + 2.5f + segment.heights[b] * 8f;
                GameObject ring = new GameObject($"FlightRing{b}");
                ring.transform.SetParent(_levelParent, true);
                ring.transform.position = new Vector3(x, y, z);
                Color ringColor = Color.Lerp(accent, new Color(1f, 0.85f, 0.3f), b % 2 == 0 ? 0.2f : 0.6f);
                RhythmFeatures.MeshObject(ring.transform, "Torus", torus, RhythmFeatures.Glow(ringColor, 2.4f), Vector3.zero, Vector3.zero, Vector3.one);
                SphereCollider sphere = ring.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 2.1f;
                ring.AddComponent<FlightRing>().Accent = ringColor;
                _spawnedObjects.Add(ring);
            }
        }
    }
}
