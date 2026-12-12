using UnityEngine;

namespace NitroRhythm.Audio
{
    /// <summary>
    /// The race's musical clock. Everything that moves "to the beat" (spikes, gates, drum waves, tiles,
    /// the timing judge) reads it, so the whole track breathes with the same music the player hears.
    /// Beat 0 is the race start (the music restarts there, see AudioReactiveMusicController.SyncToRaceStart).
    /// Without music (menus, isolated tests) it falls back to a steady 120 BPM game-time clock.
    /// </summary>
    public static class BeatClock
    {
        private const float FallbackSecondsPerBeat = 0.5f;

        /// <summary>True when the race music is playing and drives the clock.</summary>
        public static bool FromMusic
        {
            get
            {
                AudioReactiveMusicController music = AudioReactiveMusicController.Instance;
                return music != null && music.IsReady && music.Source != null && music.Source.isPlaying && music.RaceStarted;
            }
        }

        public static float SecondsPerBeat
        {
            get
            {
                AudioReactiveMusicController music = AudioReactiveMusicController.Instance;
                return music != null && music.Analysis != null ? music.Analysis.SecondsPerBeat : FallbackSecondsPerBeat;
            }
        }

        /// <summary>Seconds since beat 0 of the current section.</summary>
        public static float SongTime
        {
            get
            {
                if (FromMusic) return AudioReactiveMusicController.Instance.Source.time;
                return Time.time;
            }
        }

        /// <summary>Continuous beat position (2.5 = halfway between beats 2 and 3).</summary>
        public static float Beat => SongTime / Mathf.Max(0.05f, SecondsPerBeat);

        public static int BeatIndex => Mathf.FloorToInt(Beat);

        /// <summary>0 right on a beat, rising to 1 just before the next one.</summary>
        public static float Phase => Beat - Mathf.Floor(Beat);

        /// <summary>Signed seconds to the nearest beat: negative = early (before the beat), positive = late.</summary>
        public static float OffsetToNearestBeat()
        {
            float spb = Mathf.Max(0.05f, SecondsPerBeat);
            float phase = Phase;
            return (phase < 0.5f ? phase : phase - 1f) * spb;
        }

        /// <summary>A 0..1 pulse that peaks on every beat and decays over <paramref name="width"/> of a beat.</summary>
        public static float Pulse(float width = 0.25f)
        {
            float phase = Phase;
            return Mathf.Clamp01(1f - phase / Mathf.Max(0.01f, width));
        }

        /// <summary>
        /// Beat position with swing (Noctua Chord's jazz): the off-beat eighth is delayed to 2/3 of the beat.
        /// </summary>
        public static float SwungBeat(float amount = 0.33f)
        {
            float beat = Beat;
            float whole = Mathf.Floor(beat);
            float f = beat - whole;
            float pivot = 0.5f + amount * 0.5f;
            float swung = f < pivot ? f / pivot * 0.5f : 0.5f + (f - pivot) / (1f - pivot) * 0.5f;
            return whole + swung;
        }
    }
}
