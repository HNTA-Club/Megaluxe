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
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using NUnit.Framework;
using Vocaluxe.Lib.Database;
using VocaluxeLib;

namespace Tests.Base
{
    [TestFixture]
    public class CStatisticsDbTest
    {
        private string _DbPath;

        [SetUp]
        public void SetUp()
        {
            _DbPath = Path.Combine(Path.GetTempPath(), "VocaluxeStatsTest_" + Guid.NewGuid().ToString("N") + ".sqlite");
            using (var connection = new SqliteConnection("Data Source=" + _DbPath))
            {
                connection.Open();
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText =
                        "CREATE TABLE Version (id INTEGER PRIMARY KEY AUTOINCREMENT, Value INTEGER);" +
                        "CREATE TABLE Songs (id INTEGER PRIMARY KEY AUTOINCREMENT, Artist TEXT, Title TEXT, NumPlayed INTEGER, DateAdded BIGINT);" +
                        "CREATE TABLE Scores (id INTEGER PRIMARY KEY AUTOINCREMENT, SongId INTEGER, PlayerName TEXT, Score INTEGER, LineNr INTEGER, Date BIGINT, Medley INTEGER, Duet INTEGER, ShortSong INTEGER, Difficulty INTEGER);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "INSERT INTO Version (Value) VALUES (2);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText =
                        "INSERT INTO Songs (id, Artist, Title, NumPlayed, DateAdded) VALUES (1, 'Artist A', 'Song A', 3, 100);" +
                        "INSERT INTO Songs (id, Artist, Title, NumPlayed, DateAdded) VALUES (2, NULL, NULL, 1, 200);";
                    cmd.ExecuteNonQuery();

                    var t1 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Local).Ticks;
                    var t2 = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Local).Ticks;
                    cmd.CommandText =
                        $"INSERT INTO Scores (SongId, PlayerName, Score, LineNr, Date, Medley, Duet, ShortSong, Difficulty) VALUES (1, 'Alice', 8500, 0, {t1}, 0, 0, 0, 0);" +
                        $"INSERT INTO Scores (SongId, PlayerName, Score, LineNr, Date, Medley, Duet, ShortSong, Difficulty) VALUES (1, 'Alice', 9200, 0, {t2}, 0, 1, 0, 1);" +
                        $"INSERT INTO Scores (SongId, PlayerName, Score, LineNr, Date, Medley, Duet, ShortSong, Difficulty) VALUES (1, 'Bob', 7000, 0, {t2}, 0, 0, 0, 2);" +
                        "INSERT INTO Scores (SongId, PlayerName, Score, LineNr, Date, Medley, Duet, ShortSong, Difficulty) VALUES (2, NULL, NULL, 0, NULL, 0, NULL, 0, NULL);";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(_DbPath))
            {
                File.Delete(_DbPath);
            }
        }

        [Test]
        public void TestLoadPlayerStatisticsHandlesNulls()
        {
            var db = new CHighscoreDB(_DbPath);
            var players = db.LoadPlayerStatistics();

            Assert.That(players, Has.Count.EqualTo(3));

            var alice = players.Single(p => p.PlayerName == "Alice");
            Assert.That(alice.NumSongs, Is.EqualTo(2));
            Assert.That(alice.NumDuets, Is.EqualTo(1));
            Assert.That(alice.AverageScore, Is.EqualTo(8850.0).Within(0.01));
            Assert.That(alice.BestScore, Is.EqualTo(9200));

            var nullPlayer = players.Single(p => p.PlayerName == "");
            Assert.That(nullPlayer.NumSongs, Is.EqualTo(1));
            Assert.That(nullPlayer.NumDuets, Is.EqualTo(0));
            Assert.That(nullPlayer.AverageScore, Is.EqualTo(0.0));
            Assert.That(nullPlayer.BestScore, Is.EqualTo(0));
        }

        [Test]
        public void TestLoadStatisticsOverviewLoadsAllSectionsAndHandlesNulls()
        {
            var db = new CHighscoreDB(_DbPath);
            var overview = db.LoadStatisticsOverview(5, 3);

            Assert.That(overview.RecentScores, Has.Count.EqualTo(4));
            var nullRow = overview.RecentScores.Single(s => s.PlayerName == "");
            Assert.That(nullRow.Artist, Is.EqualTo(""));
            Assert.That(nullRow.Title, Is.EqualTo(""));
            Assert.That(nullRow.Score, Is.EqualTo(0));
            Assert.That(nullRow.Date, Is.EqualTo(DateTime.MinValue));
            Assert.That(nullRow.Difficulty, Is.EqualTo(EGameDifficulty.TR_CONFIG_EASY));
            Assert.That(nullRow.Duet, Is.False);

            Assert.That(overview.TopScores, Has.Length.EqualTo(3));
            Assert.That(overview.TopScores[(int)EGameDifficulty.TR_CONFIG_EASY].Single().PlayerName, Is.EqualTo("Alice"));
            Assert.That(overview.TopScores[(int)EGameDifficulty.TR_CONFIG_NORMAL].Single().Score, Is.EqualTo(9200));
            Assert.That(overview.TopScores[(int)EGameDifficulty.TR_CONFIG_HARD].Single().PlayerName, Is.EqualTo("Bob"));

            Assert.That(overview.Players, Has.Count.EqualTo(3));
        }
    }
}
