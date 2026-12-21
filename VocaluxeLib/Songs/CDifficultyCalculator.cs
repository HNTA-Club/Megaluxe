#region license
// This file is part of Vocaluxe.
// 
// Vocaluxe is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// Vocaluxe is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with Vocaluxe. If not, see <http://www.gnu.org/licenses/>.
#endregion

using System;
using System.Collections.Generic;

namespace VocaluxeLib.Songs
{
    /// <summary>
    ///     Calculates deterministic song difficulty metrics in two in-memory passes.
    /// </summary>
    public static class CDifficultyCalculator
    {

        private static float Sigmoid(float x, float x0, float k)
        {
            float val = 1.0f + 4.0f / (1.0f + (float)Math.Exp(-k * (x - x0)));
            return Math.Max(1.0f, Math.Min(5.0f, val));
        }

        /// <summary>
        ///     Calculates difficulty metrics for a given voice.
        /// </summary>
        public static SDifficultyMetrics Calculate(CVoice voice, float bpm, bool isRap)
        {
            if (voice == null || voice.NumLines == 0 || float.IsNaN(bpm) || float.IsInfinity(bpm) || bpm <= 0f)
                return SDifficultyMetrics.Default;

            CSongLine[] lines = voice.Lines;
            if (lines == null || lines.Length == 0)
                return SDifficultyMetrics.Default;

            // ==========================================
            // PASS 1: Boundary & Pitched Tone Collection
            // ==========================================
            List<int> pitchedTones = new List<int>();
            int totalNonFreestyleNotes = 0;
            int totalPitchedNotes = 0;
            int firstBeat = int.MaxValue;
            int lastBeat = int.MinValue;

            for (int l = 0; l < lines.Length; l++)
            {
                CSongLine line = lines[l];
                if (line == null)
                    continue;

                CSongNote[] notes = line.Notes;
                if (notes == null)
                    continue;

                for (int n = 0; n < notes.Length; n++)
                {
                    CSongNote note = notes[n];
                    if (note == null || note.Type == ENoteType.Freestyle)
                        continue;

                    totalNonFreestyleNotes++;

                    if (note.StartBeat < firstBeat)
                        firstBeat = note.StartBeat;
                    if (note.EndBeat > lastBeat)
                        lastBeat = note.EndBeat;

                    if (!note.IsRapNote)
                    {
                        totalPitchedNotes++;
                        pitchedTones.Add(note.Tone);
                    }
                }
            }

            if (totalNonFreestyleNotes == 0 || firstBeat > lastBeat)
                return SDifficultyMetrics.Default;

            // Compute active singing duration in seconds (beats / bpm * 60)
            float totalBeatsSpan = Math.Max(1, lastBeat - firstBeat + 1);
            float activeSingingDuration = (totalBeatsSpan / bpm) * 60f;
            if (activeSingingDuration <= 0f)
                return SDifficultyMetrics.Default;

            // ==========================================
            // PERCENTILES & TONAL SPAN (5th & 95th Percentiles, untruncated)
            // ==========================================
            int p5Tone = 0;
            int p95Tone = 0;
            int medianTone = 0;
            int toneSpan = 0;

            if (totalPitchedNotes > 0)
            {
                pitchedTones.Sort();
                int p5Idx = Math.Max(0, Math.Min(totalPitchedNotes - 1, (int)Math.Ceiling(totalPitchedNotes * 0.05f) - 1));
                int p50Idx = Math.Max(0, Math.Min(totalPitchedNotes - 1, (int)Math.Ceiling(totalPitchedNotes * 0.50f) - 1));
                int p95Idx = Math.Max(0, Math.Min(totalPitchedNotes - 1, (int)Math.Ceiling(totalPitchedNotes * 0.95f) - 1));

                p5Tone = pitchedTones[p5Idx];
                medianTone = pitchedTones[p50Idx];
                p95Tone = pitchedTones[p95Idx];
                toneSpan = Math.Max(0, p95Tone - p5Tone);
            }

            // ==========================================
            // PASS 2: Active Line NPS & IOI Note Transition Velocity
            // ==========================================
            float peakLineNps = 0f;
            float totalActiveLineDurationSec = 0f;
            float weightedAgilitySum = 0f;
            int agilityTransitionCount = 0;
            CSongNote prevPitchedNote = null;

            for (int l = 0; l < lines.Length; l++)
            {
                CSongLine line = lines[l];
                if (line == null)
                    continue;

                CSongNote[] notes = line.Notes;
                if (notes == null || notes.Length == 0)
                    continue;

                // Line-level local NPS & active singing duration
                int lineNonFreestyle = 0;
                int lineStart = int.MaxValue;
                int lineEnd = int.MinValue;

                for (int n = 0; n < notes.Length; n++)
                {
                    CSongNote note = notes[n];
                    if (note == null || note.Type == ENoteType.Freestyle)
                        continue;

                    lineNonFreestyle++;
                    if (note.StartBeat < lineStart)
                        lineStart = note.StartBeat;
                    if (note.EndBeat > lineEnd)
                        lineEnd = note.EndBeat;
                }

                if (lineNonFreestyle >= 1 && lineStart <= lineEnd)
                {
                    float lineDurationSec = Math.Max(0.5f, ((lineEnd - lineStart + 1) / bpm) * 60f);
                    totalActiveLineDurationSec += lineDurationSec;

                    if (lineNonFreestyle >= 3)
                    {
                        float lineNps = lineNonFreestyle / lineDurationSec;
                        if (lineNps > peakLineNps)
                            peakLineNps = lineNps;
                    }
                }

                // Note-level melodic transitions (pitched notes only, true inter-onset timing)
                for (int n = 0; n < notes.Length; n++)
                {
                    CSongNote note = notes[n];
                    if (note == null || note.Type == ENoteType.Freestyle || note.IsRapNote)
                        continue;

                    if (prevPitchedNote != null)
                    {
                        float restGapSec = ((note.StartBeat - (prevPitchedNote.EndBeat + 1)) / bpm) * 60f;
                        if (restGapSec < 2.5f) // Disregard transitions across long rests
                        {
                            float transGapSec = Math.Max(0.05f, ((note.StartBeat - prevPitchedNote.StartBeat) / bpm) * 60f);
                            int deltaP = note.Tone - prevPitchedNote.Tone;
                            int absDeltaP = Math.Abs(deltaP);

                            if (absDeltaP > 0) // Ignore repeated same-pitch notes
                            {
                                float dirMult = deltaP > 0 ? 1.25f : 1.0f; // Ascending leap penalty
                                if (absDeltaP >= 7 && transGapSec < 0.25f)
                                    dirMult *= 1.5f; // Rapid octave/fifth penalty

                                float leapVelocity = (absDeltaP / transGapSec) * dirMult;
                                weightedAgilitySum += leapVelocity;
                                agilityTransitionCount++;
                            }
                        }
                    }
                    prevPitchedNote = note;
                }
            }

            // ==========================================
            // COMPUTE NORMALIZED 3-AXIS METRICS (1.0 to 5.0)
            // ==========================================
            float avgNps = totalNonFreestyleNotes / activeSingingDuration;
            float peakNps = Math.Max(avgNps, peakLineNps);
            float activeLineNps = totalActiveLineDurationSec > 0f ? totalNonFreestyleNotes / totalActiveLineDurationSec : avgNps;
            float paceScore = Sigmoid(activeLineNps, 3.0f, 0.80f);

            float rangeScore;
            if (totalPitchedNotes == 0)
            {
                rangeScore = 1.0f;
            }
            else
            {
                rangeScore = Sigmoid(toneSpan, 12.5f, 0.35f);
            }

            float agilityScore;
            if (totalPitchedNotes == 0 || agilityTransitionCount == 0)
            {
                agilityScore = 1.0f;
            }
            else
            {
                float avgVelocity = weightedAgilitySum / agilityTransitionCount;
                agilityScore = Sigmoid(avgVelocity, 16.0f, 0.11f);
            }

            // ==========================================
            // GAMEPLAY-AWARE RAP & SINGING DIFFICULTY BLEND (balanced 35/15/50)
            // ==========================================
            float pitchedRatio = totalNonFreestyleNotes > 0 ? (float)totalPitchedNotes / totalNonFreestyleNotes : 1.0f;
            float singingScore = 0.35f * paceScore + 0.15f * rangeScore + 0.50f * agilityScore;
            float rapScore = 1.0f + (paceScore - 1.0f) * 0.45f;

            float singWeight = totalPitchedNotes == 0 ? 0.0f : (float)Math.Pow(pitchedRatio, 0.7);
            float overall = singWeight * singingScore + (1.0f - singWeight) * rapScore;
            overall = Math.Max(1.0f, Math.Min(5.0f, overall));

            return new SDifficultyMetrics(
                overall, paceScore, rangeScore, agilityScore,
                peakNps, avgNps, p5Tone, p95Tone, toneSpan, medianTone, pitchedRatio);
        }

        /// <summary>
        ///     Combines two voice difficulty metrics for a duet song using a lead-biased formula (70% max + 30% min).
        /// </summary>
        public static SDifficultyMetrics CombineDuet(SDifficultyMetrics p1, SDifficultyMetrics p2)
        {
            float overall = Math.Max(1.0f, Math.Min(5.0f, 0.70f * Math.Max(p1.Overall, p2.Overall) + 0.30f * Math.Min(p1.Overall, p2.Overall)));
            float pace = Math.Max(1.0f, Math.Min(5.0f, 0.70f * Math.Max(p1.Pace, p2.Pace) + 0.30f * Math.Min(p1.Pace, p2.Pace)));
            float range = Math.Max(1.0f, Math.Min(5.0f, 0.70f * Math.Max(p1.Range, p2.Range) + 0.30f * Math.Min(p1.Range, p2.Range)));
            float agility = Math.Max(1.0f, Math.Min(5.0f, 0.70f * Math.Max(p1.Agility, p2.Agility) + 0.30f * Math.Min(p1.Agility, p2.Agility)));

            float peakNps = Math.Max(p1.PeakNps, p2.PeakNps);
            float avgNps = (p1.AvgNps + p2.AvgNps) * 0.5f;
            int p5Tone = Math.Min(p1.P5Tone, p2.P5Tone);
            int p95Tone = Math.Max(p1.P95Tone, p2.P95Tone);
            int toneSpan = Math.Max(p1.ToneSpan, p2.ToneSpan);
            int medianTone = (p1.MedianTone + p2.MedianTone) / 2;
            float pitchedRatio = (p1.PitchedRatio + p2.PitchedRatio) * 0.5f;

            return new SDifficultyMetrics(
                overall, pace, range, agility,
                peakNps, avgNps, p5Tone, p95Tone, toneSpan, medianTone, pitchedRatio);
        }
    }
}
