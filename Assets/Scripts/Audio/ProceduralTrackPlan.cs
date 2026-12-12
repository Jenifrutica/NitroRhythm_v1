using System.Collections.Generic;

namespace NitroRhythm.Audio
{
    public enum ObstacleKind
    {
        None,
        SpinningBar,
        MovingHazard,
        StaticBarrier
    }

    /// <summary>Rhythm section placed on a segment (see RhythmFeatures in NitroRhythm.World).</summary>
    public enum TrackFeature
    {
        None,
        HopRun,       // floating tiles, one per beat: hop across them (Tiles-Hop style)
        Flight,       // launch pad + rings on the beat
        Spikes,       // spikes that shoot up on the beat
        Gate,         // wall of sound with a lane that opens on each beat
        Drum,         // living drum sending waves to jump
        Collapse,     // platform that falls a beat after you land
        Dissonance    // wandering orbs on the swung eighths
    }

    /// <summary>One procedurally generated platform of the rhythm track.</summary>
    public class TrackSegment
    {
        public float startX;
        public float length = 8f;
        public float gap = 4f;
        public bool hasJumpPad;
        public bool hasSpeedPad;
        public bool hasRamp;
        public ObstacleKind obstacleKind = ObstacleKind.None;
        public int obstacleCount;
        public float obstacleZ;
        public float speedMultiplier = 1f;

        public TrackFeature feature = TrackFeature.None;
        /// <summary>Hop runs / flights: beats of runway before the gap (the rest of the span is the section).</summary>
        public int runwayBeats;
        /// <summary>Per beat of the section: lane (-1 left .. 1 right) and height (0..1) of each tile / ring.</summary>
        public float[] lanes = new float[0];
        public float[] heights = new float[0];
        /// <summary>Beat length of the section in metres (one beat at cruise speed).</summary>
        public float beatDistance;
    }

    /// <summary>Complete generated layout consumed by LevelManager.</summary>
    public class ProceduralTrackPlan
    {
        public float bpm = 120f;
        public float trackHalfWidth = 7f;
        public float levelLength = 160f;
        public readonly List<TrackSegment> segments = new List<TrackSegment>();

        /// <summary>Speed the layout is timed for: at this speed every platform edge is reached on a beat.</summary>
        public float cruiseSpeed = 34f;

        /// <summary>Domain id the plan was built for (picks the variant of each rhythm section).</summary>
        public string domainId = "default";

        /// <summary>World X of every beat of the section (beat lines on the track).</summary>
        public readonly List<float> beatXs = new List<float>();
    }
}
