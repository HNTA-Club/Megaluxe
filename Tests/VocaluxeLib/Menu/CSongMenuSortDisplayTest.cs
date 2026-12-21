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
using VocaluxeLib;
using VocaluxeLib.Menu.SongMenu;
using VocaluxeLib.Songs;

namespace Tests.VocaluxeLib.Menu
{
    [TestFixture]
    public class CSongMenuSortDisplayTest
    {
        [Test]
        public void TestGetSortColumnWidthBuckets()
        {
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_NONE), Is.EqualTo(0f));

            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_LENGTH), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_DIFFICULTY), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_DIFFICULTY_RANGE), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_DIFFICULTY_PACE), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_YEAR), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_DECADE), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_NUMPLAYED), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_HIGHSCORE), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_ARTIST), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_ARTIST_LETTER), Is.EqualTo(110f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_TITLE_LETTER), Is.EqualTo(110f));

            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_DATEADDED), Is.EqualTo(165f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_LASTPLAYED), Is.EqualTo(165f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_ENCODING), Is.EqualTo(165f));

            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_GENRE), Is.EqualTo(260f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_LANGUAGE), Is.EqualTo(260f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_EDITION), Is.EqualTo(260f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_TAGS), Is.EqualTo(260f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_CREATOR), Is.EqualTo(260f));
            Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(ESongSorting.TR_CONFIG_FOLDER), Is.EqualTo(260f));

            foreach (ESongSorting sorting in Enum.GetValues(typeof(ESongSorting)))
            {
                if (sorting == ESongSorting.TR_CONFIG_NONE)
                {
                    Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(sorting), Is.EqualTo(0f), sorting.ToString());
                }
                else
                {
                    Assert.That(CSongMenuSortDisplay.GetSortColumnWidth(sorting), Is.GreaterThan(0f), sorting.ToString());
                }
            }
        }

        private static CSong _CreateSong()
        {
            return (CSong)Activator.CreateInstance(typeof(CSong), nonPublic: true);
        }

        [Test]
        public void TestGetSortValueFormatting()
        {
            var song = _CreateSong();
            song.Artist = "The Beatles";
            song.ArtistSorting = "Beatles";
            song.Title = "A Day in the Life";
            song.TitleSorting = "Day in the Life";
            song.EstimatedLength = 215f;
            song.DateAdded = new DateTime(2026, 5, 14);
            song.Difficulty = new SDifficultyMetrics(4.2f, 3.5f, 3.8f, 4.0f, 3.0f, 2.0f, 50, 65, 15, 58, 0.9f);
            song.Genres.Add("Rock");
            song.Genres.Add("Pop");
            song.Tags.Add("Classic");

            SColorF? accent;
            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_LENGTH, false, out accent), Is.EqualTo("03:35"));
            Assert.That(accent, Is.Null);

            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_DIFFICULTY, false, out accent), Is.EqualTo("★ 4.2"));
            Assert.That(accent, Is.Not.Null);

            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_ARTIST_LETTER, false, out accent), Is.EqualTo("T"));
            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_ARTIST_LETTER, true, out accent), Is.EqualTo("B"));
            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_TITLE_LETTER, false, out accent), Is.EqualTo("A"));
            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_TITLE_LETTER, true, out accent), Is.EqualTo("D"));

            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_DATEADDED, false, out accent), Is.EqualTo("2026-05-14"));
            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_LASTPLAYED, false, out accent), Is.EqualTo("-"));

            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_GENRE, false, out accent), Is.EqualTo("Rock, Pop"));
            Assert.That(CSongMenuSortDisplay.GetSortValue(song, ESongSorting.TR_CONFIG_TAGS, false, out accent), Is.EqualTo("Classic"));
            Assert.That(CSongMenuSortDisplay.GetSortValue(null, ESongSorting.TR_CONFIG_LENGTH, false, out accent), Is.EqualTo(""));
        }

        [Test]
        public void TestRequestSmallCoverSkipsStaleGeneration()
        {
            var song = _CreateSong();
            song.Title = "Stale Cover Test";
            var calls = 0;

            // Generation 1 != current generation 2 -> must skip cleanly without loading or throwing
            Assert.DoesNotThrow(() => song.RequestSmallCover(1, () =>
            {
                calls++;
                return 2;
            }));
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(song.TryGetLoadedSmallCover(), Is.Null);
        }
    }
}
