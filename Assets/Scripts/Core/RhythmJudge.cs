using System;
using System.Collections.Generic;
using NitroRhythm.Audio;
using NitroRhythm.Player;
using UnityEngine;

namespace NitroRhythm.Core
{
    public enum RhythmGrade { Perfect, Good, Miss }

    /// <summary>
    /// Grades the player's actions against the music: a jump, a tile landing or a ring passed right on
    /// the beat is PERFECTO, close to it BIEN, otherwise FUERA DE RITMO. Hits build a combo that
    /// multiplies the bonus points; a perfect also gives a small push. This is what asks the player to
    /// synchronize with the song instead of only driving.
    /// </summary>
    public static class RhythmJudge
    {
        /// <summary>Windows as fractions of a beat (scaled with tempo, so fast songs are not unfair).</summary>
        public const float PerfectWindow = 0.14f;
        public const float GoodWindow = 0.28f;

        private static readonly Dictionary<PlayerKartController, int> Combos = new Dictionary<PlayerKartController, int>();

        /// <summary>(kart, grade, combo after the action, points awarded).</summary>
        public static event Action<PlayerKartController, RhythmGrade, int, int> Judged;

        /// <summary>Total perfects of the race (used by the final boss and the results).</summary>
        public static int Perfects { get; private set; }

        public static void ResetRace()
        {
            Combos.Clear();
            Perfects = 0;
        }

        public static RhythmGrade GradeOffset(float offsetSeconds, float secondsPerBeat)
        {
            float fraction = Mathf.Abs(offsetSeconds) / Mathf.Max(0.05f, secondsPerBeat);
            if (fraction <= PerfectWindow) return RhythmGrade.Perfect;
            if (fraction <= GoodWindow) return RhythmGrade.Good;
            return RhythmGrade.Miss;
        }

        public static int Combo(PlayerKartController kart)
        {
            return kart != null && Combos.TryGetValue(kart, out int combo) ? combo : 0;
        }

        /// <summary>Combo multiplier: x1 → x4 (every 8 hits in a row adds one).</summary>
        public static int Multiplier(int combo) => Mathf.Clamp(1 + combo / 8, 1, 4);

        /// <summary>Grades an action happening now against the music clock.</summary>
        public static RhythmGrade JudgeNow(PlayerKartController kart)
        {
            if (!BeatClock.FromMusic) return RhythmGrade.Good;   // no race music: nothing to judge against
            return Report(kart, GradeOffset(BeatClock.OffsetToNearestBeat(), BeatClock.SecondsPerBeat));
        }

        /// <summary>Records an already graded action (tile landings are graded by accuracy, not timing).</summary>
        public static RhythmGrade Report(PlayerKartController kart, RhythmGrade grade, int basePoints = -1)
        {
            if (kart == null) return grade;
            int combo = Combo(kart);
            int points = 0;
            if (grade == RhythmGrade.Miss)
            {
                combo = 0;
            }
            else
            {
                combo++;
                int value = basePoints >= 0 ? basePoints : (grade == RhythmGrade.Perfect ? 150 : 60);
                points = value * Multiplier(combo);
                if (grade == RhythmGrade.Perfect)
                {
                    Perfects++;
                    kart.ApplySpeedBoost(1.12f, 0.45f, true);
                }
            }
            Combos[kart] = combo;
            Judged?.Invoke(kart, grade, combo, points);
            return grade;
        }

        /// <summary>Breaks the combo (fall, hit) without counting a judged action.</summary>
        public static void Break(PlayerKartController kart)
        {
            if (kart == null || Combo(kart) == 0) return;
            Combos[kart] = 0;
            Judged?.Invoke(kart, RhythmGrade.Miss, 0, 0);
        }
    }
}
