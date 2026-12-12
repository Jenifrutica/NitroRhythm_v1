using System;
using NitroRhythm.Data;
using UnityEngine;

namespace NitroRhythm.Audio
{
    /// <summary>
    /// Translates a music analysis into a playable rhythm track:
    /// - Low frequencies (kicks / sub-bass) carve gaps and place jump pads.
    /// - Mid/high frequencies (hats / synths) place rotating and moving hazards
    ///   and drive the villain's fire cadence.
    /// - Global BPM controls spacing, platform width and base speed.
    /// </summary>
    public static class ProceduralTrackBuilder
    {
        public static ProceduralTrackPlan Build(AudioAnalysisResult analysis, LevelDefinition level, float levelStartX)
        {
            if (analysis == null || !analysis.IsValid)
            {
                analysis = AudioAnalysisResult.CreateFlat();
            }

            ProceduralTrackPlan plan = new ProceduralTrackPlan
            {
                bpm = analysis.bpm,
                levelLength = Mathf.Clamp(analysis.duration > 1f ? analysis.duration : 40f, 40f, 220f)
            };

            // BPM scales base spacing: faster songs make tighter, denser tracks.
            float bpmFactor = Mathf.Clamp(analysis.bpm / 120f, 0.7f, 1.8f);
            float spacing = Mathf.Lerp(9f, 6f, Mathf.InverseLerp(90f, 180f, analysis.bpm));
            float width = Mathf.Clamp(level != null ? level.trackWidth : 12f, 7f, 14f);

            plan.trackHalfWidth = width * 0.5f;

            // Beat-locked layout: one beat = the distance the kart covers in one beat at cruise
            // speed, so every gap/jump edge is reached exactly on a beat of the music and the level
            // lasts as long as its section of the song.
            float beatDistance = plan.cruiseSpeed * analysis.SecondsPerBeat;

            // Smooth difficulty curve (hallazgo P9): the first playable domains are
            // forgiving (smaller gaps, fewer hazards, longer safe runway) and ramp up
            // to the full challenge by the last domain.
            float ramp = level != null ? Mathf.Clamp01((level.difficulty - 1) / 6f) : 1f;
            float gapScale = Mathf.Lerp(0.6f, 1f, ramp);
            float trebleGate = Mathf.Lerp(0.5f, 0.35f, ramp);
            int warmupSegments = Mathf.RoundToInt(Mathf.Lerp(3f, 1f, ramp));

            int maxSegments = 48;
            // Long sections (player songs, fast tempos) fold several beats into one segment so the
            // whole section shapes the track instead of only its first 48 beats.
            int segmentTotal = Mathf.Min(maxSegments, analysis.beatCount);
            float beatsPerSegment = analysis.beatCount / (float)Mathf.Max(1, segmentTotal);
            int segmentIndex = 0;
            float x = levelStartX;
            for (int b = 0; b <= analysis.beatCount; b++) plan.beatXs.Add(levelStartX + b * beatDistance);

            while (segmentIndex < segmentTotal)
            {
                int beat = segmentIndex;   // pattern counter (pads every 4th, extra hazards every 3rd)
                int firstBeat = Mathf.FloorToInt(segmentIndex * beatsPerSegment);
                int endBeat = Mathf.Max(firstBeat + 1, Mathf.FloorToInt((segmentIndex + 1) * beatsPerSegment));
                float bass = 0f, treble = 0f;
                for (int b = firstBeat; b < endBeat && b < analysis.beatCount; b++)
                {
                    bass = Mathf.Max(bass, analysis.Normalized(analysis.GetBass(b)));
                    treble = Mathf.Max(treble, analysis.Normalized(analysis.GetTreble(b)));
                }
                bool kick = bass > 0.45f;

                TrackSegment segment = new TrackSegment
                {
                    startX = x,
                    length = spacing,
                    speedMultiplier = bpmFactor
                };

                // Low band => gaps and vertical impulses.
                if (kick)
                {
                    segment.gap = Mathf.Max(2.5f, Mathf.Lerp(4f, 12f, bass) * gapScale);
                    segment.hasJumpPad = bass > 0.75f;
                    segment.hasRamp = bass > 0.9f;
                }
                else
                {
                    segment.gap = Mathf.Max(2.5f, Mathf.Lerp(3f, 6f, bass) * gapScale);
                }

                // High band => hazards and speed pads.
                if (treble > trebleGate)
                {
                    segment.obstacleKind = treble > 0.7f ? ObstacleKind.StaticBarrier
                        : (treble > 0.5f ? ObstacleKind.MovingHazard : ObstacleKind.SpinningBar);
                    segment.obstacleCount = treble > 0.7f ? 2 : 1;
                    segment.obstacleZ = 0f;
                }

                if (treble > 0.45f && beat % 4 == 0)
                {
                    segment.hasSpeedPad = true;
                }

                // Difficulty adds extra hazards on later levels.
                if (level != null && level.difficulty >= 5 && beat % 3 == 0)
                {
                    segment.obstacleCount = Mathf.Max(segment.obstacleCount, 1);
                    if (segment.obstacleKind == ObstacleKind.None)
                    {
                        segment.obstacleKind = ObstacleKind.MovingHazard;
                    }
                }

                // Safe runway at the start of every domain: no hazards, short gaps.
                if (segmentIndex < warmupSegments)
                {
                    segment.gap = Mathf.Min(segment.gap, 3f);
                    segment.obstacleKind = ObstacleKind.None;
                    segment.obstacleCount = 0;
                    segment.hasRamp = false;
                }

                // Fit the platform + gap exactly into its beats: the gap opens on the next beat.
                float span = beatDistance * Mathf.Max(1, endBeat - firstBeat);
                segment.gap = Mathf.Min(segment.gap, span * 0.55f);
                segment.length = Mathf.Max(3.5f, span - segment.gap);
                segment.gap = Mathf.Max(0f, span - segment.length);

                plan.segments.Add(segment);

                x = levelStartX + beatDistance * endBeat;
                segmentIndex++;
            }

            plan.levelLength = Mathf.Max(60f, x - levelStartX);
            plan.domainId = level != null ? level.id : "default";

            PlaceRhythmSections(plan, analysis, level, levelStartX, beatDistance, ramp, warmupSegments);
            return plan;
        }

        /// <summary>
        /// Each domain's own rhythm sections (Guía 2): which ones appear, in what order. They repeat along
        /// the level between normal stretches, so there is always something to read on the beat.
        /// </summary>
        public static TrackFeature[] Palette(string domainId)
        {
            switch (domainId)
            {
                case "percusalia": return new[] { TrackFeature.Drum, TrackFeature.HopRun, TrackFeature.Spikes, TrackFeature.Drum, TrackFeature.Spikes };
                case "echoris": return new[] { TrackFeature.Gate, TrackFeature.Spikes, TrackFeature.HopRun, TrackFeature.Gate };
                case "bassline_abyss": return new[] { TrackFeature.Collapse, TrackFeature.HopRun, TrackFeature.Drum, TrackFeature.Collapse };
                case "arpeggion": return new[] { TrackFeature.Gate, TrackFeature.HopRun, TrackFeature.Spikes, TrackFeature.Gate };
                case "treble_spire": return new[] { TrackFeature.Flight, TrackFeature.HopRun, TrackFeature.Gate, TrackFeature.Flight };
                case "noctua_chord": return new[] { TrackFeature.Dissonance, TrackFeature.Spikes, TrackFeature.Flight, TrackFeature.Dissonance };
                case "void_crescendo": return new[] { TrackFeature.HopRun, TrackFeature.Gate, TrackFeature.Spikes, TrackFeature.Flight, TrackFeature.Dissonance, TrackFeature.Collapse };
                default: return new[] { TrackFeature.Spikes, TrackFeature.HopRun, TrackFeature.Gate };
            }
        }

        private static bool IsLong(TrackFeature f) => f == TrackFeature.HopRun || f == TrackFeature.Flight;

        private static void PlaceRhythmSections(ProceduralTrackPlan plan, AudioAnalysisResult analysis, LevelDefinition level,
            float levelStartX, float beatDistance, float ramp, int warmupSegments)
        {
            TrackFeature[] palette = Palette(plan.domainId);
            System.Collections.Generic.List<TrackSegment> source = new System.Collections.Generic.List<TrackSegment>(plan.segments);
            plan.segments.Clear();

            int counter = 0;
            int cooldown = 1;
            int rest = Mathf.RoundToInt(Mathf.Lerp(2f, 1f, ramp));   // normal stretches between sections
            int lane = 0;
            int i = 0;
            while (i < source.Count)
            {
                TrackSegment seg = source[i];
                bool eligible = i > warmupSegments && i < source.Count - 2 && cooldown <= 0;
                if (eligible)
                {
                    TrackFeature kind = palette[counter % palette.Length];
                    if (IsLong(kind))
                    {
                        int wanted = kind == TrackFeature.Flight ? 9 : Mathf.RoundToInt(Mathf.Lerp(7f, 10f, ramp));
                        float start = seg.startX;
                        int j = i;
                        float end = start;
                        while (j < source.Count - 1)
                        {
                            end = source[j].startX + source[j].length + source[j].gap;
                            j++;
                            if (Mathf.RoundToInt((end - start) / beatDistance) >= wanted) break;
                        }
                        int spanBeats = Mathf.RoundToInt((end - start) / beatDistance);
                        if (spanBeats >= 6)
                        {
                            TrackSegment merged = new TrackSegment
                            {
                                startX = start,
                                runwayBeats = 2,
                                length = 2f * beatDistance,
                                gap = (spanBeats - 2) * beatDistance,
                                feature = kind,
                                beatDistance = beatDistance,
                                speedMultiplier = seg.speedMultiplier
                            };
                            int sectionBeats = spanBeats - 2;
                            merged.lanes = new float[sectionBeats];
                            merged.heights = new float[sectionBeats];
                            int firstBeat = Mathf.RoundToInt((start - levelStartX) / beatDistance) + 2;
                            for (int b = 0; b < sectionBeats; b++)
                            {
                                float treble = analysis.Normalized(analysis.GetTreble(firstBeat + b));
                                float bass = analysis.Normalized(analysis.GetBass(firstBeat + b));
                                // The melody moves the path: a bright note steps to the side, alternating so it zig-zags.
                                if (b > 0 && (treble > 0.45f || b % 3 == 0)) lane += ((firstBeat + b) % 2 == 0 ? 1 : -1);
                                if (lane > 1) lane = 0;
                                if (lane < -1) lane = 0;
                                merged.lanes[b] = lane;
                                merged.heights[b] = kind == TrackFeature.Flight ? Mathf.Clamp01(0.3f + treble * 0.7f) : Mathf.Clamp01(bass * 0.8f);
                            }
                            plan.segments.Add(merged);
                            i = j;
                            counter++;
                            cooldown = rest + 1;
                            continue;
                        }
                    }
                    else if (seg.length >= Mathf.Min(beatDistance * 0.55f, 7f))
                    {
                        seg.feature = kind;
                        seg.beatDistance = beatDistance;
                        seg.obstacleKind = ObstacleKind.None;
                        seg.obstacleCount = 0;
                        seg.hasJumpPad = false;
                        seg.hasRamp = false;
                        counter++;
                        cooldown = rest;
                        plan.segments.Add(seg);
                        i++;
                        continue;
                    }
                }
                plan.segments.Add(seg);
                cooldown--;
                i++;
            }
        }
    }
}
