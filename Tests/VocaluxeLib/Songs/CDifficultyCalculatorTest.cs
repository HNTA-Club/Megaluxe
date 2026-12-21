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
using NUnit.Framework;
using Assert = NUnit.Framework.Legacy.ClassicAssert;
using VocaluxeLib;
using VocaluxeLib.Songs;
using Vocaluxe.Screens;

namespace Tests.VocaluxeLib.Songs
{
    [TestFixture]
    public class CDifficultyCalculatorTest
    {
        private const float DefaultBpm = 400f; // UltraStar BPM (4x) ~ 100 musical BPM

        private static CVoice CreateVoiceWithNotes(params CSongNote[] notes)
        {
            var voice = new CVoice();
            var line = new CSongLine();
            foreach (var note in notes)
            {
                line.AddNote(note);
            }
            voice.AddLine(line);
            return voice;
        }

        [Test]
        public void TestEmptyVoiceReturnsDefault()
        {
            var voice = new CVoice();
            SDifficultyMetrics metrics = CDifficultyCalculator.Calculate(voice, DefaultBpm, false);

            Assert.AreEqual(1.0f, metrics.Overall);
            Assert.AreEqual(1.0f, metrics.Pace);
            Assert.AreEqual(1.0f, metrics.Range);
            Assert.AreEqual(1.0f, metrics.Agility);
            Assert.IsFalse(float.IsNaN(metrics.Overall));
        }

        [Test]
        public void TestPureRapSongDoesNotCrashAndDrivesBySpeedWithDiscount()
        {
            // 20 rapid rap notes, 0 pitched notes
            var notes = new CSongNote[20];
            for (int i = 0; i < 20; i++)
            {
                notes[i] = new CSongNote(i * 4, 2, 0, "rap", ENoteType.Rap);
            }

            CVoice voice = CreateVoiceWithNotes(notes);
            SDifficultyMetrics metrics = CDifficultyCalculator.Calculate(voice, DefaultBpm, true);

            // Range and agility must baseline to 1.0 on pure rap
            Assert.AreEqual(1.0f, metrics.Range);
            Assert.AreEqual(1.0f, metrics.Agility);

            // Pace is active
            Assert.Greater(metrics.Pace, 1.0f);
            Assert.Greater(metrics.Overall, 1.0f);

            // Pure rap overall is capped by gameplay-aware discount (cannot exceed ~3.0)
            Assert.Less(metrics.Overall, 3.0f);
            Assert.IsFalse(float.IsNaN(metrics.Overall));
        }

        [Test]
        public void TestNegativePitchOffsets()
        {
            // Tones spanning -36 to -12 (covers Vocaluxe ToneMin = -36)
            var notes = new CSongNote[]
            {
                new CSongNote(0, 4, -36, "low", ENoteType.Normal),
                new CSongNote(8, 4, -30, "mid-low", ENoteType.Normal),
                new CSongNote(16, 4, -24, "mid", ENoteType.Normal),
                new CSongNote(24, 4, -18, "mid-high", ENoteType.Normal),
                new CSongNote(32, 4, -12, "high", ENoteType.Normal)
            };

            CVoice voice = CreateVoiceWithNotes(notes);
            SDifficultyMetrics metrics = CDifficultyCalculator.Calculate(voice, DefaultBpm, false);

            Assert.Less(metrics.P5Tone, 0);
            Assert.Less(metrics.P95Tone, 0);
            Assert.Greater(metrics.ToneSpan, 0);
            Assert.Greater(metrics.Range, 2.0f);
            Assert.IsFalse(float.IsNaN(metrics.Range));
        }

        [Test]
        public void TestDirectionalAgilityAscendingIsHarder()
        {
            // Ascending octave leap: 0 -> 12
            var ascendingNotes = new CSongNote[]
            {
                new CSongNote(0, 4, 0, "a", ENoteType.Normal),
                new CSongNote(5, 4, 12, "b", ENoteType.Normal)
            };
            CVoice ascendingVoice = CreateVoiceWithNotes(ascendingNotes);
            SDifficultyMetrics ascendingMetrics = CDifficultyCalculator.Calculate(ascendingVoice, DefaultBpm, false);

            // Descending octave leap: 12 -> 0
            var descendingNotes = new CSongNote[]
            {
                new CSongNote(0, 4, 12, "a", ENoteType.Normal),
                new CSongNote(5, 4, 0, "b", ENoteType.Normal)
            };
            CVoice descendingVoice = CreateVoiceWithNotes(descendingNotes);
            SDifficultyMetrics descendingMetrics = CDifficultyCalculator.Calculate(descendingVoice, DefaultBpm, false);

            Assert.Greater(ascendingMetrics.Agility, descendingMetrics.Agility,
                "Ascending leap agility should exceed descending leap agility due to vocal break mechanics.");
        }

        [Test]
        public void TestRapDiscountVsSingingWithWideRange()
        {
            // 20 rapid rap notes
            var rapNotes = new CSongNote[20];
            for (int i = 0; i < 20; i++)
            {
                rapNotes[i] = new CSongNote(i * 4, 2, 0, "rap", ENoteType.Rap);
            }
            CVoice rapVoice = CreateVoiceWithNotes(rapNotes);
            SDifficultyMetrics rapMetrics = CDifficultyCalculator.Calculate(rapVoice, DefaultBpm, true);

            // 20 equally rapid singing notes with a wide 24-semitone vocal range
            var singNotes = new CSongNote[20];
            for (int i = 0; i < 20; i++)
            {
                int tone = (i % 2 == 0) ? -6 : 18; // 24-semitone leaps
                singNotes[i] = new CSongNote(i * 4, 2, tone, "sing", ENoteType.Normal);
            }
            CVoice singVoice = CreateVoiceWithNotes(singNotes);
            SDifficultyMetrics singMetrics = CDifficultyCalculator.Calculate(singVoice, DefaultBpm, false);

            Assert.Greater(singMetrics.Overall, rapMetrics.Overall,
                "Singing requiring accurate pitch reach and agility must be significantly harder than unpitched rap noise.");
            Assert.Greater(singMetrics.Range, rapMetrics.Range);
        }

        [Test]
        public void TestDuetCombiningIsLeadBiased()
        {
            // P1 is an expert part (5.0), P2 is an easy backing part (1.0)
            var p1 = new SDifficultyMetrics(5.0f, 5.0f, 5.0f, 5.0f, 10f, 8f, 0, 24, 24, 12, 1.0f);
            var p2 = new SDifficultyMetrics(1.0f, 1.0f, 1.0f, 1.0f, 2f, 1f, 0, 4, 4, 2, 1.0f);

            SDifficultyMetrics combined = CDifficultyCalculator.CombineDuet(p1, p2);

            // 0.70 * 5.0 + 0.30 * 1.0 = 3.8
            Assert.AreEqual(3.8f, combined.Overall, 0.01f);
            Assert.Greater(combined.Overall, 3.0f, "Duet difficulty should bias toward the harder lead part.");
        }

        [Test]
        public void TestBoundsInvariantUnderExtremeInputs()
        {
            // Extreme rapid leaps, huge range, dense fast notes
            var extremeNotes = new CSongNote[50];
            for (int i = 0; i < 50; i++)
            {
                int tone = (i % 2 == 0) ? -36 : 48; // Massive 84-semitone leaps
                extremeNotes[i] = new CSongNote(i * 2, 1, tone, "x", ENoteType.Normal);
            }
            CVoice extremeVoice = CreateVoiceWithNotes(extremeNotes);
            SDifficultyMetrics metrics = CDifficultyCalculator.Calculate(extremeVoice, 1200f, false);

            // Invariant: all scores must remain strictly bounded in [1.0, 5.0]
            Assert.GreaterOrEqual(metrics.Overall, 1.0f);
            Assert.LessOrEqual(metrics.Overall, 5.0f);
            Assert.GreaterOrEqual(metrics.Pace, 1.0f);
            Assert.LessOrEqual(metrics.Pace, 5.0f);
            Assert.GreaterOrEqual(metrics.Range, 1.0f);
            Assert.LessOrEqual(metrics.Range, 5.0f);
            Assert.GreaterOrEqual(metrics.Agility, 1.0f);
            Assert.LessOrEqual(metrics.Agility, 5.0f);
        }

        [Test]
        public void TestFormatNoteNameStandardScale()
        {
            // UltraStar tone 0 = C4 (MIDI 60)
            Assert.AreEqual("C4", SDifficultyMetrics.FormatNoteName(0));
            Assert.AreEqual("C5", SDifficultyMetrics.FormatNoteName(12));
            Assert.AreEqual("C3", SDifficultyMetrics.FormatNoteName(-12));
            Assert.AreEqual("A4", SDifficultyMetrics.FormatNoteName(9));
            Assert.AreEqual("G#3", SDifficultyMetrics.FormatNoteName(-4));
            Assert.AreEqual("E2", SDifficultyMetrics.FormatNoteName(-20));
            Assert.AreEqual("F5", SDifficultyMetrics.FormatNoteName(17));
        }

        [Test]
        public void TestTierNamingAndColorHierarchy()
        {
            Assert.AreEqual("TR_DIFFICULTY_TIER_EXPERT", SDifficultyMetrics.GetTierNameKey(4.5f));
            Assert.AreEqual("TR_DIFFICULTY_TIER_ADVANCED", SDifficultyMetrics.GetTierNameKey(3.8f));
            Assert.AreEqual("TR_DIFFICULTY_TIER_INTERMEDIATE", SDifficultyMetrics.GetTierNameKey(3.0f));
            Assert.AreEqual("TR_DIFFICULTY_TIER_EASY", SDifficultyMetrics.GetTierNameKey(2.4f));
            Assert.AreEqual("TR_DIFFICULTY_TIER_BEGINNER", SDifficultyMetrics.GetTierNameKey(1.8f));

            // Ensure distinct colors are returned across tiers
            SColorF expertCol = SDifficultyMetrics.GetTierColor(4.8f);
            SColorF advCol = SDifficultyMetrics.GetTierColor(3.6f);
            SColorF begCol = SDifficultyMetrics.GetTierColor(1.2f);

            Assert.AreNotEqual(expertCol.R, begCol.R);
            Assert.AreNotEqual(advCol.B, expertCol.B);
        }

        [Test]
        public void TestTierStarsHierarchy()
        {
            Assert.AreEqual("★★★★★", SDifficultyMetrics.GetTierStars(4.5f));
            Assert.AreEqual("★★★★☆", SDifficultyMetrics.GetTierStars(3.8f));
            Assert.AreEqual("★★★☆☆", SDifficultyMetrics.GetTierStars(3.0f));
            Assert.AreEqual("★★☆☆☆", SDifficultyMetrics.GetTierStars(2.4f));
            Assert.AreEqual("★☆☆☆☆", SDifficultyMetrics.GetTierStars(1.8f));
            Assert.AreEqual("★☆☆☆☆", SDifficultyMetrics.GetTierStars(1.0f));
        }

        [Test]
        public void TestNaNAndInfinityBpmReturnsDefault()
        {
            var notes = new CSongNote[]
            {
                new CSongNote(0, 4, 0, "test", ENoteType.Normal)
            };
            CVoice voice = CreateVoiceWithNotes(notes);

            SDifficultyMetrics nanMetrics = CDifficultyCalculator.Calculate(voice, float.NaN, false);
            Assert.AreEqual(SDifficultyMetrics.Default.Overall, nanMetrics.Overall);
            Assert.IsFalse(float.IsNaN(nanMetrics.Overall));

            SDifficultyMetrics infMetrics = CDifficultyCalculator.Calculate(voice, float.PositiveInfinity, false);
            Assert.AreEqual(SDifficultyMetrics.Default.Overall, infMetrics.Overall);
            Assert.IsFalse(float.IsNaN(infMetrics.Overall));
        }

        private static SMouseEvent CreateMouseEvent(int x, int y)
        {
            return new SMouseEvent(ESender.Mouse, EModifier.None, x, y, false, false, false, 0, false, false, false, false);
        }

        [Test]
        public void TestDifficultyChartHoverDetection()
        {
            // BarStartX = 1470f, BarStartY = 215f, BarPitch = 52f, BarHeight = 34f, BarMaxWidth = 385f
            // Axis 0: Agility (Y = 215 to 249)
            Assert.AreEqual(0, CDifficultyChart.GetHoveredAxis(CreateMouseEvent(1500, 230)));

            // Axis 1: Range (Y = 267 to 301)
            Assert.AreEqual(1, CDifficultyChart.GetHoveredAxis(CreateMouseEvent(1600, 280)));

            // Axis 2: Pace (Y = 319 to 353)
            Assert.AreEqual(2, CDifficultyChart.GetHoveredAxis(CreateMouseEvent(1700, 330)));

            // Far outside to the left / top / bottom / right
            Assert.AreEqual(-1, CDifficultyChart.GetHoveredAxis(CreateMouseEvent(100, 230)));
            Assert.AreEqual(-1, CDifficultyChart.GetHoveredAxis(CreateMouseEvent(1500, 900)));
        }

        [Test]
        public void TestDifficultyChartAxisColors()
        {
            SColorF agilityCol = CDifficultyChart.GetAxisColor(0);
            SColorF rangeCol = CDifficultyChart.GetAxisColor(1);
            SColorF paceCol = CDifficultyChart.GetAxisColor(2);
            SColorF fallbackCol = CDifficultyChart.GetAxisColor(-1);

            Assert.AreNotEqual(agilityCol.R, rangeCol.R);
            Assert.AreNotEqual(rangeCol.R, paceCol.R);
            Assert.AreEqual(1f, fallbackCol.R);
            Assert.AreEqual(1f, fallbackCol.G);
            Assert.AreEqual(1f, fallbackCol.B);
        }

        [Test]
        public void TestDifficultySortingEnumAndTiers()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(ESongSorting), ESongSorting.TR_CONFIG_DIFFICULTY));
            Assert.IsTrue(Enum.IsDefined(typeof(ESongSorting), ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY));
            Assert.IsTrue(Enum.IsDefined(typeof(ESongSorting), ESongSorting.TR_CONFIG_DIFFICULTY_RANGE));
            Assert.IsTrue(Enum.IsDefined(typeof(ESongSorting), ESongSorting.TR_CONFIG_DIFFICULTY_PACE));

            Assert.AreEqual("★☆☆☆☆", SDifficultyMetrics.GetTierStars(1.2f));
            Assert.AreEqual("★★☆☆☆", SDifficultyMetrics.GetTierStars(2.4f));
            Assert.AreEqual("★★★☆☆", SDifficultyMetrics.GetTierStars(3.0f));
            Assert.AreEqual("★★★★☆", SDifficultyMetrics.GetTierStars(3.8f));
            Assert.AreEqual("★★★★★", SDifficultyMetrics.GetTierStars(4.7f));
        }

        [Test]
        public void TestDifficultyMetricsIsRankedAndIsRankedForSort()
        {
            // Default unranked placeholder
            Assert.IsFalse(SDifficultyMetrics.Default.IsRanked);
            Assert.IsFalse(SDifficultyMetrics.Default.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY));
            Assert.IsFalse(SDifficultyMetrics.Default.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY));
            Assert.IsFalse(SDifficultyMetrics.Default.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_RANGE));
            Assert.IsFalse(SDifficultyMetrics.Default.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_PACE));
            Assert.IsFalse(SDifficultyMetrics.Default.IsRankedForSort(ESongSorting.TR_CONFIG_ARTIST));

            // Standard pitched singing voice
            var singingVoice = CreateVoiceWithNotes(
                new CSongNote(0, 4, 0, "Do", ENoteType.Normal),
                new CSongNote(4, 4, 4, "Re", ENoteType.Normal),
                new CSongNote(8, 4, 7, "Mi", ENoteType.Normal)
            );
            SDifficultyMetrics singingMetrics = CDifficultyCalculator.Calculate(singingVoice, DefaultBpm, false);
            Assert.IsTrue(singingMetrics.IsRanked);
            Assert.IsTrue(singingMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY));
            Assert.IsTrue(singingMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY));
            Assert.IsTrue(singingMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_RANGE));
            Assert.IsTrue(singingMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_PACE));

            // Pure rap voice (unpitched: range & agility are 1.0f, but pace and overall are ranked)
            var rapNotes = new CSongNote[20];
            for (int i = 0; i < 20; i++)
            {
                rapNotes[i] = new CSongNote(i * 4, 3, 0, "yo", ENoteType.Rap);
            }
            var rapVoice = CreateVoiceWithNotes(rapNotes);
            SDifficultyMetrics rapMetrics = CDifficultyCalculator.Calculate(rapVoice, DefaultBpm, false);
            Assert.IsTrue(rapMetrics.IsRanked);
            Assert.IsTrue(rapMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY));
            Assert.IsTrue(rapMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_PACE));
            Assert.IsFalse(rapMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY));
            Assert.IsFalse(rapMetrics.IsRankedForSort(ESongSorting.TR_CONFIG_DIFFICULTY_RANGE));
        }

        [Test]
        public void TestHighMidiTonesNotTruncated()
        {
            // Charts using raw MIDI note numbers (>= 64) previously collapsed to ToneSpan = 0
            var voice = CreateVoiceWithNotes(
                new CSongNote(0, 4, 64, "a", ENoteType.Normal),
                new CSongNote(8, 4, 70, "b", ENoteType.Normal),
                new CSongNote(16, 4, 76, "c", ENoteType.Normal)
            );
            SDifficultyMetrics metrics = CDifficultyCalculator.Calculate(voice, DefaultBpm, false);

            Assert.AreEqual(64, metrics.P5Tone);
            Assert.AreEqual(76, metrics.P95Tone);
            Assert.AreEqual(12, metrics.ToneSpan);
            Assert.Greater(metrics.Range, 2.5f);
        }

        [Test]
        public void TestAgilityInvariantToBpmGridDoubling()
        {
            // Identical audio timing represented at 1x BPM vs 2x BPM grid
            var voice1x = CreateVoiceWithNotes(
                new CSongNote(0, 4, 0, "a", ENoteType.Normal),
                new CSongNote(4, 4, 7, "b", ENoteType.Normal),
                new CSongNote(8, 4, 12, "c", ENoteType.Normal)
            );
            var voice2x = CreateVoiceWithNotes(
                new CSongNote(0, 8, 0, "a", ENoteType.Normal),
                new CSongNote(8, 8, 7, "b", ENoteType.Normal),
                new CSongNote(16, 8, 12, "c", ENoteType.Normal)
            );

            SDifficultyMetrics m1 = CDifficultyCalculator.Calculate(voice1x, DefaultBpm, false);
            SDifficultyMetrics m2 = CDifficultyCalculator.Calculate(voice2x, DefaultBpm * 2f, false);

            Assert.AreEqual(m1.Agility, m2.Agility, 0.001f);
        }

        [Test]
        public void TestExtremeSingingCanExceedOldRapBlendCap()
        {
            // Previously capped at 4.67 due to 0.85 * singingScore + 0.15 * rapScore
            var notes = new CSongNote[50];
            for (int i = 0; i < 50; i++)
            {
                int tone = (i % 2 == 0) ? -12 : 12;
                notes[i] = new CSongNote(i * 2, 1, tone, "x", ENoteType.Normal);
            }
            CVoice voice = CreateVoiceWithNotes(notes);
            SDifficultyMetrics metrics = CDifficultyCalculator.Calculate(voice, 1200f, false);

            Assert.Greater(metrics.Overall, 4.7f);
            Assert.LessOrEqual(metrics.Overall, 5.0f);
        }

        [Test]
        public void TestSustainedLongNoteWithNoRestStillCountsAgility()
        {
            // At 400 BPM, 20 beats = 3.0s (>= 2.5s IOI cutoff).
            // With zero rest (next note starts right at beat 20), transition must still count.
            var noRestVoice = CreateVoiceWithNotes(
                new CSongNote(0, 20, 0, "hold", ENoteType.Normal),
                new CSongNote(20, 4, 7, "next", ENoteType.Normal)
            );
            SDifficultyMetrics noRestMetrics = CDifficultyCalculator.Calculate(noRestVoice, DefaultBpm, false);
            Assert.Greater(noRestMetrics.Agility, 1.0f);

            // With a 3.0s true rest between notes (EndBeat = 19, next StartBeat = 40), transition is skipped.
            var longRestVoice = CreateVoiceWithNotes(
                new CSongNote(0, 20, 0, "hold", ENoteType.Normal),
                new CSongNote(40, 4, 7, "after", ENoteType.Normal)
            );
            SDifficultyMetrics longRestMetrics = CDifficultyCalculator.Calculate(longRestVoice, DefaultBpm, false);
            Assert.AreEqual(1.0f, longRestMetrics.Agility);
        }
    }
}
