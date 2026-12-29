using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace ScrollFix
{
    public sealed class CalibrationResult
    {
        public int TotalSamples { get; set; }
        public int UpPhaseTicks { get; set; }
        public int UpPhaseGlitches { get; set; }
        public int DownPhaseTicks { get; set; }
        public int DownPhaseGlitches { get; set; }
        public int MaxConsecutiveGlitches { get; set; }
        public int P95GlitchDelayMs { get; set; }
        public int MaxGlitchDelayMs { get; set; }
        public double BouncePercent { get; set; }
        public int RecommendedDebounceMs { get; set; }
        public int RecommendedConfirmTicks { get; set; }
        public DirectionMode RecommendedMode { get; set; }
        public bool HasEnoughData { get; set; }
    }

    public static class CalibrationEngine
    {
        private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

        public static CalibrationResult Analyze(CalibrationSample[] samples)
        {
            CalibrationResult result = new CalibrationResult();
            result.RecommendedDebounceMs = 180;
            result.RecommendedConfirmTicks = 2;
            result.RecommendedMode = DirectionMode.Both;

            if (samples == null || samples.Length < 4)
            {
                result.HasEnoughData = false;
                return result;
            }

            List<CalibrationSample> upList = new List<CalibrationSample>();
            List<CalibrationSample> downList = new List<CalibrationSample>();
            for (int i = 0; i < samples.Length; i++)
            {
                if (samples[i].Delta == 0) continue;
                if (samples[i].Phase == 1) upList.Add(samples[i]);
                else if (samples[i].Phase == 2) downList.Add(samples[i]);
            }

            result.TotalSamples = upList.Count + downList.Count;
            if (upList.Count < 4 && downList.Count < 4)
            {
                result.HasEnoughData = false;
                return result;
            }

            List<int> glitchDelays = new List<int>();
            int maxConsec = 0;

            int upGlitches = AnalyzePhase(upList, 1, glitchDelays, ref maxConsec);
            int downGlitches = AnalyzePhase(downList, -1, glitchDelays, ref maxConsec);

            result.UpPhaseTicks = upList.Count;
            result.UpPhaseGlitches = upGlitches;
            result.DownPhaseTicks = downList.Count;
            result.DownPhaseGlitches = downGlitches;
            result.MaxConsecutiveGlitches = maxConsec;

            int totalGlitches = upGlitches + downGlitches;
            result.BouncePercent = result.TotalSamples > 0
                ? (totalGlitches * 100.0) / result.TotalSamples
                : 0.0;
            result.HasEnoughData = true;

            if (totalGlitches == 0)
            {
                result.RecommendedDebounceMs = 120;
                result.RecommendedConfirmTicks = 2;
                result.RecommendedMode = DirectionMode.Both;
                return result;
            }

            glitchDelays.Sort();
            int p95Idx = (int)Math.Ceiling(glitchDelays.Count * 0.95) - 1;
            if (p95Idx < 0) p95Idx = 0;
            if (p95Idx >= glitchDelays.Count) p95Idx = glitchDelays.Count - 1;

            result.P95GlitchDelayMs = glitchDelays[p95Idx];
            result.MaxGlitchDelayMs = glitchDelays[glitchDelays.Count - 1];

            // Add 35% safety headroom rounded to nearest 10ms, clamped to [120, 600]
            int targetMs = (int)(Math.Ceiling((result.P95GlitchDelayMs * 1.35 + 25.0) / 10.0) * 10.0);
            if (targetMs < 120) targetMs = 120;
            if (targetMs > 600) targetMs = 600;
            result.RecommendedDebounceMs = targetMs;

            if (maxConsec >= 2)
                result.RecommendedConfirmTicks = 0; // Strict time-only for multi-tick bounce bursts
            else
                result.RecommendedConfirmTicks = 2;

            if (upGlitches > 0 && downGlitches == 0 && downList.Count >= 4)
                result.RecommendedMode = DirectionMode.ProtectUp;
            else if (downGlitches > 0 && upGlitches == 0 && upList.Count >= 4)
                result.RecommendedMode = DirectionMode.ProtectDown;
            else
                result.RecommendedMode = DirectionMode.Both;

            return result;
        }

        private static int AnalyzePhase(List<CalibrationSample> phaseSamples, int expectedDir, List<int> glitchDelays, ref int maxConsec)
        {
            if (phaseSamples.Count < 4) return 0;

            // Verify dominant direction actually matches the requested phase; otherwise infer from majority
            long sumDelta = 0;
            for (int i = 0; i < phaseSamples.Count; i++)
            {
                sumDelta += phaseSamples[i].Delta;
            }
            int dominantDir = expectedDir;
            if (sumDelta != 0)
            {
                dominantDir = sumDelta > 0 ? 1 : -1;
            }

            int glitches = 0;
            int currentConsec = 0;
            long lastDominantTicks = -1;

            for (int i = 0; i < phaseSamples.Count; i++)
            {
                int dir = phaseSamples[i].Delta > 0 ? 1 : -1;
                long ts = phaseSamples[i].TimestampTicks;

                if (dir == dominantDir)
                {
                    lastDominantTicks = ts;
                    currentConsec = 0;
                }
                else
                {
                    // Reverse tick inside a single-direction scroll phase = encoder bounce!
                    if (lastDominantTicks >= 0)
                    {
                        double dtMs = (ts - lastDominantTicks) * TicksToMs;
                        if (dtMs >= 0 && dtMs <= 1000.0)
                        {
                            glitches++;
                            currentConsec++;
                            if (currentConsec > maxConsec) maxConsec = currentConsec;
                            glitchDelays.Add((int)Math.Round(dtMs));
                        }
                    }
                }
            }

            return glitches;
        }
    }
}
