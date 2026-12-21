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

using System.Globalization;
using VocaluxeLib.Songs;

namespace VocaluxeLib.Menu.SongMenu
{
    public static class CSongMenuSortDisplay
    {
        public static float GetSortColumnWidth(ESongSorting sorting)
        {
            switch (sorting)
            {
                case ESongSorting.TR_CONFIG_NONE:
                    return 0f;

                case ESongSorting.TR_CONFIG_LENGTH:
                case ESongSorting.TR_CONFIG_DIFFICULTY:
                case ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY:
                case ESongSorting.TR_CONFIG_DIFFICULTY_RANGE:
                case ESongSorting.TR_CONFIG_DIFFICULTY_PACE:
                case ESongSorting.TR_CONFIG_YEAR:
                case ESongSorting.TR_CONFIG_DECADE:
                case ESongSorting.TR_CONFIG_NUMPLAYED:
                case ESongSorting.TR_CONFIG_HIGHSCORE:
                case ESongSorting.TR_CONFIG_ARTIST:
                case ESongSorting.TR_CONFIG_ARTIST_LETTER:
                case ESongSorting.TR_CONFIG_TITLE_LETTER:
                    return 110f;

                case ESongSorting.TR_CONFIG_DATEADDED:
                case ESongSorting.TR_CONFIG_LASTPLAYED:
                case ESongSorting.TR_CONFIG_ENCODING:
                    return 165f;

                case ESongSorting.TR_CONFIG_GENRE:
                case ESongSorting.TR_CONFIG_LANGUAGE:
                case ESongSorting.TR_CONFIG_EDITION:
                case ESongSorting.TR_CONFIG_TAGS:
                case ESongSorting.TR_CONFIG_CREATOR:
                case ESongSorting.TR_CONFIG_FOLDER:
                    return 260f;

                default:
                    return 0f;
            }
        }

        public static string GetSortValue(CSong song, ESongSorting sorting, bool ignoreArticles, out SColorF? accentColor)
        {
            accentColor = null;
            if (song == null)
            {
                return "";
            }

            switch (sorting)
            {
                case ESongSorting.TR_CONFIG_NONE:
                    return "";
                case ESongSorting.TR_CONFIG_FOLDER:
                    return song.FolderName ?? "";
                case ESongSorting.TR_CONFIG_ARTIST:
                case ESongSorting.TR_CONFIG_ARTIST_LETTER:
                    return _GetFirstLetter(ignoreArticles ? song.ArtistSorting : song.Artist);
                case ESongSorting.TR_CONFIG_TITLE_LETTER:
                    return _GetFirstLetter(ignoreArticles ? song.TitleSorting : song.Title);
                case ESongSorting.TR_CONFIG_EDITION:
                    return string.Join(", ", song.Editions);
                case ESongSorting.TR_CONFIG_GENRE:
                    return string.Join(", ", song.Genres);
                case ESongSorting.TR_CONFIG_LANGUAGE:
                    return string.Join(", ", song.Languages);
                case ESongSorting.TR_CONFIG_YEAR:
                case ESongSorting.TR_CONFIG_DECADE:
                    return song.Year ?? "";
                case ESongSorting.TR_CONFIG_DATEADDED:
                    return song.DateAdded.Ticks > 1 ? song.DateAdded.ToString("yyyy-MM-dd") : "-";
                case ESongSorting.TR_CONFIG_TAGS:
                    return string.Join(", ", song.Tags);
                case ESongSorting.TR_CONFIG_NUMPLAYED:
                    return song.NumPlayed.ToString();
                case ESongSorting.TR_CONFIG_CREATOR:
                    return string.Join(", ", song.Creators);
                case ESongSorting.TR_CONFIG_ENCODING:
                    return song.Encoding != null ? song.Encoding.WebName : "";
                case ESongSorting.TR_CONFIG_LASTPLAYED:
                    return song.LastPlayed.Ticks > 1 ? song.LastPlayed.ToString("yyyy-MM-dd") : "-";
                case ESongSorting.TR_CONFIG_HIGHSCORE:
                    return song.HighScore > 0 ? song.HighScore.ToString() : "-";
                case ESongSorting.TR_CONFIG_DIFFICULTY:
                    if (!song.Difficulty.IsRankedForSort(sorting))
                    {
                        return "-";
                    }

                    accentColor = SDifficultyMetrics.GetTierColor(song.Difficulty.Overall);
                    return "★ " + song.Difficulty.Overall.ToString("0.0", CultureInfo.InvariantCulture);
                case ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY:
                    if (!song.Difficulty.IsRankedForSort(sorting))
                    {
                        return "-";
                    }

                    accentColor = SDifficultyMetrics.GetTierColor(song.Difficulty.Agility);
                    return "★ " + song.Difficulty.Agility.ToString("0.0", CultureInfo.InvariantCulture);
                case ESongSorting.TR_CONFIG_DIFFICULTY_RANGE:
                    if (!song.Difficulty.IsRankedForSort(sorting))
                    {
                        return "-";
                    }

                    accentColor = SDifficultyMetrics.GetTierColor(song.Difficulty.Range);
                    return "★ " + song.Difficulty.Range.ToString("0.0", CultureInfo.InvariantCulture);
                case ESongSorting.TR_CONFIG_DIFFICULTY_PACE:
                    if (!song.Difficulty.IsRankedForSort(sorting))
                    {
                        return "-";
                    }

                    accentColor = SDifficultyMetrics.GetTierColor(song.Difficulty.Pace);
                    return "★ " + song.Difficulty.Pace.ToString("0.0", CultureInfo.InvariantCulture);
                case ESongSorting.TR_CONFIG_LENGTH:
                    return CSong.FormatDuration(song.EstimatedLength);
                default:
                    return "";
            }
        }

        private static string _GetFirstLetter(string value)
        {
            return string.IsNullOrEmpty(value) || !char.IsLetter(value, 0) ? "#" : char.ToUpperInvariant(value[0]).ToString();
        }
    }
}
