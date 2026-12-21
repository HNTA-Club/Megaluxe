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
using System.Diagnostics;
using VocaluxeLib;
using VocaluxeLib.Songs;

namespace Vocaluxe.Base
{
    class CSongCategorizer : CObservable
    {
        private readonly List<CCategory> _Categories = new List<CCategory>();
        private EOffOn _Tabs = CConfig.Config.Game.Tabs;

        public CSongCategorizer()
        {
            CSongs.Sorter.ObjectChanged += _HandleSortedSongsChanged;
        }

        public List<CCategory> Categories
        {
            get
            {
                _FillCategories();
                return _Categories;
            }
        }

        public EOffOn Tabs
        {
            get { return _Tabs; }
            set
            {
                if (value == _Tabs)
                {
                    return;
                }

                _Tabs = value;
                if (_Tabs == EOffOn.TR_CONFIG_ON)
                {
                    CSongs.Category = -1;
                }

                _SetChanged();
            }
        }

        private void _HandleSortedSongsChanged(object sender, EventArgs args)
        {
            _SetChanged();
        }

        private void _CreateCategories()
        {
            _AdjustCategoryNames();

            CCategory lastCategory = null;
            CCategory noCategory = null;
            foreach (var songPointer in CSongs.Sorter.SortedSongs)
            {
                if (songPointer.SortString != "")
                {
                    if (lastCategory == null || String.Compare(songPointer.SortString, lastCategory.Name, StringComparison.CurrentCultureIgnoreCase) != 0)
                    {
                        lastCategory = new CCategory(songPointer.SortString);
                        _Categories.Add(lastCategory);
                    }

                    lastCategory.Songs.Add(songPointer);
                }
                else
                {
                    if (noCategory == null)
                    {
                        noCategory = new CCategory(_GetNoCategoryName());
                        _Categories.Add(noCategory);
                    }

                    noCategory.Songs.Add(songPointer);
                }
            }
        }

        /// <summary>
        ///     Sets the SortStrings of the songpointers to the actual category names
        /// </summary>
        private static void _AdjustCategoryNames()
        {
            var sorting = CSongs.Sorter.SongSorting;
            switch (sorting)
            {
                case ESongSorting.TR_CONFIG_DECADE:
                    foreach (var songPointer in CSongs.Sorter.SortedSongs)
                    {
                        var year = songPointer.SortString;
                        if (year != "")
                        {
                            year = year.Substring(0, 3);
                            songPointer.SortString = year + "0 - " + year + "9";
                        }
                    }

                    break;
                case ESongSorting.TR_CONFIG_TITLE_LETTER:
                case ESongSorting.TR_CONFIG_ARTIST_LETTER:
                    foreach (var songPointer in CSongs.Sorter.SortedSongs)
                    {
                        songPointer.SortString = songPointer.SortString.Length == 0 || !Char.IsLetter(songPointer.SortString, 0) ? "#" : Char.ToUpper(songPointer.SortString[0]).ToString();
                    }

                    break;
                case ESongSorting.TR_CONFIG_DATEADDED:
                    foreach (var songPointer in CSongs.Sorter.SortedSongs)
                    {
                        songPointer.SortString = CSongs.GetSong(songPointer.SongId).DateAdded.ToString("dd/MM/yyyy");
                    }

                    break;
                case ESongSorting.TR_CONFIG_LASTPLAYED:
                    foreach (CSongPointer songPointer in CSongs.Sorter.SortedSongs)
                        songPointer.SortString = CSongs.GetSong(songPointer.SongId).LastPlayed.ToString("dd/MM/yyyy");
                    break;
                case ESongSorting.TR_CONFIG_DIFFICULTY:
                    foreach (CSongPointer songPointer in CSongs.Sorter.SortedSongs)
                    {
                        CSong song = CSongs.GetSong(songPointer.SongId);
                        if (song != null && song.Difficulty.Overall >= 1.0f)
                        {
                            float overall = song.Difficulty.Overall;
                            songPointer.SortString = SDifficultyMetrics.GetTierStars(overall) + " (" +
                                                     CLanguage.Translate(SDifficultyMetrics.GetTierNameKey(overall)) + ")";
                        }
                        else
                            songPointer.SortString = "";
                    }
                    break;
                case ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY:
                    foreach (CSongPointer songPointer in CSongs.Sorter.SortedSongs)
                    {
                        CSong song = CSongs.GetSong(songPointer.SongId);
                        if (song != null && song.Difficulty.Agility >= 1.0f)
                        {
                            float agility = song.Difficulty.Agility;
                            songPointer.SortString = SDifficultyMetrics.GetTierStars(agility) + " (" +
                                                     CLanguage.Translate(SDifficultyMetrics.GetTierNameKey(agility)) + ")";
                        }
                        else
                            songPointer.SortString = "";
                    }
                    break;
                case ESongSorting.TR_CONFIG_DIFFICULTY_RANGE:
                    foreach (CSongPointer songPointer in CSongs.Sorter.SortedSongs)
                    {
                        CSong song = CSongs.GetSong(songPointer.SongId);
                        if (song != null && song.Difficulty.Range >= 1.0f)
                        {
                            float range = song.Difficulty.Range;
                            songPointer.SortString = SDifficultyMetrics.GetTierStars(range) + " (" +
                                                     CLanguage.Translate(SDifficultyMetrics.GetTierNameKey(range)) + ")";
                        }
                        else
                            songPointer.SortString = "";
                    }
                    break;
                case ESongSorting.TR_CONFIG_DIFFICULTY_PACE:
                    foreach (CSongPointer songPointer in CSongs.Sorter.SortedSongs)
                    {
                        CSong song = CSongs.GetSong(songPointer.SongId);
                        if (song != null && song.Difficulty.Pace >= 1.0f)
                        {
                            float pace = song.Difficulty.Pace;
                            songPointer.SortString = SDifficultyMetrics.GetTierStars(pace) + " (" +
                                                     CLanguage.Translate(SDifficultyMetrics.GetTierNameKey(pace)) + ")";
                        }
                        else
                            songPointer.SortString = "";
                    }
                    break;
                case ESongSorting.TR_CONFIG_LENGTH:
                    foreach (CSongPointer songPointer in CSongs.Sorter.SortedSongs)
                    {
                        CSong song = CSongs.GetSong(songPointer.SongId);
                        if (song != null && song.EstimatedLength > 0f)
                        {
                            var mins = (int)Math.Floor(song.EstimatedLength / 60f);
                            songPointer.SortString = mins + ":00 - " + mins + ":59";
                        }
                        else
                        {
                            songPointer.SortString = "";
                        }
                    }
                    break;
            }
        }

        private static string _GetNoCategoryName()
        {
            string noCategoryName;
            switch (CSongs.Sorter.SongSorting)
            {
                case ESongSorting.TR_CONFIG_FOLDER:
                case ESongSorting.TR_CONFIG_NONE:
                case ESongSorting.TR_CONFIG_LENGTH:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_ALLSONGS");
                    break;
                case ESongSorting.TR_CONFIG_ARTIST:
                case ESongSorting.TR_CONFIG_ARTIST_LETTER:
                case ESongSorting.TR_CONFIG_TITLE_LETTER:
                    noCategoryName = "";
                    Debug.Assert(false, "Should not have an uncategorized song");
                    break;
                case ESongSorting.TR_CONFIG_EDITION:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_NOEDITION");
                    break;
                case ESongSorting.TR_CONFIG_GENRE:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_NOGENRE");
                    break;
                case ESongSorting.TR_CONFIG_TAGS:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_NOTAGS");
                    break;
                case ESongSorting.TR_CONFIG_LANGUAGE:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_NOLANGUAGE");
                    break;
                case ESongSorting.TR_CONFIG_DECADE:
                case ESongSorting.TR_CONFIG_YEAR:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_NOYEAR");
                    break;
                case ESongSorting.TR_CONFIG_DATEADDED:
                    noCategoryName = "";
                    Debug.Assert(false, "Should not have an uncategorized song");
                    break;
                case ESongSorting.TR_CONFIG_DIFFICULTY:
                case ESongSorting.TR_CONFIG_DIFFICULTY_AGILITY:
                case ESongSorting.TR_CONFIG_DIFFICULTY_RANGE:
                case ESongSorting.TR_CONFIG_DIFFICULTY_PACE:
                    noCategoryName = CLanguage.Translate("TR_SCREENSONG_NODIFFICULTY");
                    break;
                default:
                    noCategoryName = "";
                    Debug.Assert(false, "Forgot category option");
                    break;
            }

            return noCategoryName;
        }

        private void _FillCategories()
        {
            if (!_Changed)
            {
                return;
            }

            _Categories.Clear();

            if (_Tabs != EOffOn.TR_CONFIG_OFF)
            {
                _CreateCategories();
            }
            else
            {
                //No categories. So don't create them!
                _Categories.Add(new CCategory(""));
                _Categories[0].Songs.AddRange(CSongs.Sorter.SortedSongs);
            }

            foreach (var cat in _Categories)
            {
                cat.CoverTextureSmall = CCover.Cover(cat.Name);
                if (cat.CoverTextureSmall == CCover.NoCover)
                {
                    cat.CoverTextureSmall = CCover.GenerateCover(cat.Name, CCover._SongSortingToType(CSongs.Sorter.SongSorting), cat.GetSong(0));
                }
            }

            _Changed = false;
        }
    }
}