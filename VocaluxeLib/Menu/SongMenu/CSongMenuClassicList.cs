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
using System.Linq;
using System.Threading;
using VocaluxeLib.Draw;
using VocaluxeLib.PartyModes;
using VocaluxeLib.Songs;

namespace VocaluxeLib.Menu.SongMenu
{
    class CSongMenuClassicList : CSongMenuFramework
    {
        private const int _CompactListLength = 16;
        private const long _CoverDebounceMs = 50;
        private const float _RowFontScale = 0.80f;
        private const float _SortFontScale = 0.68f;

        private SRectF _ScrollRect;
        private List<CStatic> _Tiles;
        private List<CText> _Texts;
        private List<CText> _SortTexts;
        private List<CStatic> _RowBackgrounds;
        private readonly CStatic _CoverBig;
        private readonly CStatic _TextBG;
        private readonly CStatic _DuetIcon;
        private readonly CStatic _RapIcon;
        private readonly CStatic _VideoIcon;
        private readonly CStatic _MedleyCalcIcon;
        private readonly CStatic _MedleyTagIcon;
        private readonly CStatic _InstrumentalIcon;
        private readonly CStatic _VocalsIcon;
        private readonly CStatic _ScrollBar;
        private readonly CStatic _ScrollBarThumb;

        private CTextureRef _CoverBigBGTexture;
        private CTextureRef _CoverBGTexture;

        private readonly CText _Artist;
        private readonly CText _Title;
        private readonly CText _SongLength;
        private readonly CText _SongYear;

        private float _SpaceW;
        private float _SpaceH;

        private int _TileW;
        private int _TileH;

        private int _ListLength;

        // Offset is the song or categoryNr of the tile in the left upper corner
        private int _Offset;

        private float _Length = -1f;
        private int _LastKnownElements;
        private int _LastKnownCategory;
        private ESongSorting _CurrentSorting = CBase.Config.GetSongSorting();
        private EOffOn _LastKnownTabs = EOffOn.TR_CONFIG_OFF;

        private int _CoverViewportGeneration;
        private readonly Stopwatch _CoverRequestTimer = new Stopwatch();
        private bool _CoverRequestPending;

        private bool _MouseWasInRect;

        private readonly List<IMenuElement> _SubElements = new List<IMenuElement>();

        public override float SelectedTileZoomFactor
        {
            get { return 1f; }
        }

        protected override int _SelectionNr
        {
            set
            {
                var max = CBase.Songs.IsInCategory() ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();
                base._SelectionNr = value.Clamp(-1, max - 1, true);
                //Update list in case we scrolled 
                _UpdateList();

                _UpdateTileSelection();
            }
        }

        public override bool SmallView
        {
            set
            {
                if (SmallView == value)
                {
                    return;
                }

                base.SmallView = value;
                _InitTiles();
                _UpdateList(true);
                _UpdateTileSelection();
            }
        }

        protected override int _PreviewNr
        {
            set
            {
                if (value == base._PreviewNr)
                {
                    if (!CBase.BackgroundMusic.IsPlaying() && value != -1)
                    {
                        CBase.BackgroundMusic.Play();
                    }

                    return;
                }

                base._PreviewNr = value;
                _UpdatePreview();
            }
        }

        public CSongMenuClassicList(SThemeSongMenu theme, int partyModeId) : base(theme, partyModeId)
        {
            _ListLength = _CompactListLength;
            _SpaceW = _Theme.SongMenuList.SpaceW;
            _SpaceH = 4f;
            _Artist = new CText(_Theme.SongMenuList.TextArtist, _PartyModeId);
            _Title = new CText(_Theme.SongMenuList.TextTitle, _PartyModeId);
            _SongLength = new CText(_Theme.SongMenuList.TextSongLength, _PartyModeId);
            _SongYear = new CText(_Theme.SongMenuList.TextSongYear, _PartyModeId);

            if (_Theme.SongMenuList.TextSongDifficulty.FontHeight > 0)
            {
                _SongDifficulty = new CText(_Theme.SongMenuList.TextSongDifficulty, _PartyModeId);
            }
            else
            {
                var themeDiff = _Theme.SongMenuList.TextSongYear;
                themeDiff.Name = "TextSongDifficulty";
                themeDiff.X = 330f;
                themeDiff.Y = 735f;
                themeDiff.MaxWidth = 150f;
                themeDiff.FontHeight = 42f;
                themeDiff.Align = EAlignment.Center;
                _SongDifficulty = new CText(themeDiff, _PartyModeId);
            }

            _CoverBig = new CStatic(_Theme.SongMenuList.StaticCoverBig, _PartyModeId);
            _TextBG = new CStatic(_Theme.SongMenuList.StaticTextBG, _PartyModeId);
            _DuetIcon = new CStatic(_Theme.SongMenuList.StaticDuetIcon, _PartyModeId);
            _RapIcon = new CStatic(_Theme.SongMenuList.StaticRapIcon, _PartyModeId);
            _VideoIcon = new CStatic(_Theme.SongMenuList.StaticVideoIcon, _PartyModeId);
            _MedleyCalcIcon = new CStatic(_Theme.SongMenuList.StaticMedleyCalcIcon, _PartyModeId);
            _MedleyTagIcon = new CStatic(_Theme.SongMenuList.StaticMedleyTagIcon, _PartyModeId);
            _InstrumentalIcon = new CStatic(_Theme.SongMenuList.StaticInstrumentalIcon, _PartyModeId);
            _VocalsIcon = new CStatic(_Theme.SongMenuList.StaticVocalsIcon, _PartyModeId);
            _SubElements.AddRange(new IMenuElement[]
                { _Artist, _Title, _SongLength, _SongYear, _SongDifficulty, _DuetIcon, _RapIcon, _VideoIcon, _MedleyCalcIcon, _MedleyTagIcon, _InstrumentalIcon, _VocalsIcon });

            if (_Theme.SongMenuList.StaticScrollBar.HasValue)
            {
                _ScrollBar = new CStatic(_Theme.SongMenuList.StaticScrollBar.Value, _PartyModeId);
            }

            if (_Theme.SongMenuList.StaticScrollBarThumb.HasValue)
            {
                _ScrollBarThumb = new CStatic(_Theme.SongMenuList.StaticScrollBarThumb.Value, _PartyModeId);
            }
        }

        private void _ReadSubTheme()
        {
            _Theme.SongMenuList.TextArtist = (SThemeText)_Artist.GetTheme();
            _Theme.SongMenuList.TextSongLength = (SThemeText)_SongLength.GetTheme();
            _Theme.SongMenuList.TextSongYear = (SThemeText)_SongYear.GetTheme();
            _Theme.SongMenuList.TextSongDifficulty = (SThemeText)_SongDifficulty.GetTheme();
            _Theme.SongMenuList.TextTitle = (SThemeText)_Title.GetTheme();
            _Theme.SongMenuList.StaticCoverBig = (SThemeStatic)_CoverBig.GetTheme();
            _Theme.SongMenuList.StaticDuetIcon = (SThemeStatic)_DuetIcon.GetTheme();
            _Theme.SongMenuList.StaticRapIcon = (SThemeStatic)_RapIcon.GetTheme();
            _Theme.SongMenuList.StaticMedleyCalcIcon = (SThemeStatic)_MedleyCalcIcon.GetTheme();
            _Theme.SongMenuList.StaticMedleyTagIcon = (SThemeStatic)_MedleyTagIcon.GetTheme();
            _Theme.SongMenuList.StaticInstrumentalIcon = (SThemeStatic)_InstrumentalIcon.GetTheme();
            _Theme.SongMenuList.StaticVocalsIcon = (SThemeStatic)_VocalsIcon.GetTheme();
            _Theme.SongMenuList.StaticTextBG = (SThemeStatic)_TextBG.GetTheme();
            _Theme.SongMenuList.StaticVideoIcon = (SThemeStatic)_VideoIcon.GetTheme();

            if (_ScrollBar != null)
            {
                _Theme.SongMenuList.StaticScrollBar = (SThemeStatic)_ScrollBar.GetTheme();
            }

            if (_ScrollBarThumb != null)
            {
                _Theme.SongMenuList.StaticScrollBarThumb = (SThemeStatic)_ScrollBarThumb.GetTheme();
            }
        }

        public override object GetTheme()
        {
            _ReadSubTheme();
            return base.GetTheme();
        }

        public override void Init()
        {
            base.Init();

            _PreviewNr = -1;
            _InitTiles();
        }

        private void _InitTiles()
        {
            MaxRect = SmallView ? _Theme.SongMenuList.TileRectSmall : _Theme.SongMenuList.TileRect;

            _TileW = (int)((MaxRect.H - _SpaceH * (_ListLength - 1)) / _ListLength);
            _TileH = _TileW;

            var textX = Rect.X + _TileW + 14f;
            var rightEdge = Rect.Right - 12f;
            var textW = Math.Max(60f, rightEdge - textX);
            var fontH = _TileH * _RowFontScale;
            var sortH = _TileH * _SortFontScale;

            _CoverBGTexture = CBase.Themes.GetSkinTexture(_Theme.CoverBackground, _PartyModeId);
            _CoverBigBGTexture = CBase.Themes.GetSkinTexture(_Theme.CoverBigBackground, _PartyModeId);

            //Create cover tiles
            _RowBackgrounds = new List<CStatic>();
            _Tiles = new List<CStatic>();
            _Texts = new List<CText>();
            _SortTexts = new List<CText>();

            for (var i = 0; i < _ListLength; i++)
            {
                //Create Cover
                var y = Rect.Y + i * (_TileH + _SpaceH);

                var rowRect = new SRectF(Rect.X, y - 2f, Rect.W, _TileH + 4f, Rect.Z + 0.05f);
                var rowBackground = new CStatic(_PartyModeId, _CoverBGTexture, _Color, rowRect);
                rowBackground.Color = new SColorF(1f, 1f, 1f, 0f);
                _RowBackgrounds.Add(rowBackground);

                var rect = new SRectF(Rect.X + 4f, y + 1f, _TileW - 2f, _TileH - 2f, Rect.Z);
                var tile = new CStatic(_PartyModeId, _CoverBGTexture, _Color, rect);
                _Tiles.Add(tile);

                //Create text
                var text = new CText(textX, y + (_TileH - fontH) * 0.5f, Rect.Z, fontH, textW, EAlignment.Left, EStyle.Normal, "Normal", _Artist.Color, "");
                text.ResizeAlign = EHAlignment.Center;
                _Texts.Add(text);

                //Create right-aligned sort value text
                var sortColor = new SColorF(_Artist.Color.R, _Artist.Color.G, _Artist.Color.B, _Artist.Color.A * 0.78f);
                var sortText = new CText(rightEdge, y + (_TileH - sortH) * 0.5f, Rect.Z, sortH, 110f, EAlignment.Right, EStyle.Normal, "Normal", sortColor, "");
                sortText.ResizeAlign = EHAlignment.Center;
                _SortTexts.Add(sortText);
            }

            _ScrollRect = CBase.Settings.GetRenderRect();
        }

        private void _UpdateTileSelection()
        {
            for (var i = 0; i < _Tiles.Count; i++)
            {
                _Tiles[i].Selected = false;

                if (i < _RowBackgrounds.Count)
                {
                    _RowBackgrounds[i].Color = new SColorF(1f, 1f, 1f, 0f);
                }
            }

            var tileNr = _SelectionNr - _Offset;
            if (tileNr >= 0 && tileNr < _Tiles.Count)
            {
                _Tiles[tileNr].Selected = true;

                if (tileNr < _RowBackgrounds.Count)
                {
                    _RowBackgrounds[tileNr].Color = new SColorF(1f, 1f, 1f, 0.25f);
                }
            }

            _UpdateRowTextsLayout();
        }

        private void _UpdateRowTextsLayout()
        {
            if (_Texts == null || _SortTexts == null)
            {
                return;
            }

            var isInCategory = CBase.Songs.IsInCategory();
            var itemCount = isInCategory ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();
            var showSortColumn = isInCategory && CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_OFF;
            var sortColW = showSortColumn ? Math.Min(CSongMenuSortDisplay.GetSortColumnWidth(_CurrentSorting), Rect.W * 0.30f) : 0f;
            var ignoreArticles = CBase.Config.GetIgnoreArticles() == EOffOn.TR_CONFIG_ON;

            var textX = Rect.X + _TileW + 14f;
            var rightEdge = Rect.Right - 12f;
            var textW = sortColW > 0f ? Math.Max(60f, rightEdge - textX - sortColW - 14f) : Math.Max(60f, rightEdge - textX);
            var fontH = _TileH * _RowFontScale;
            var sortH = _TileH * _SortFontScale;

            for (var i = 0; i < _Texts.Count; i++)
            {
                var rowY = Rect.Y + i * (_TileH + _SpaceH);
                _Texts[i].Font.Height = fontH;
                _Texts[i].MaxRect = new SRectF(textX, rowY + (_TileH - fontH) * 0.5f, textW, fontH, Rect.Z);

                var index = i + _Offset;
                if (index < itemCount && showSortColumn && sortColW > 0f)
                {
                    var song = CBase.Songs.GetVisibleSong(index);
                    var sortValue = CSongMenuSortDisplay.GetSortValue(song, _CurrentSorting, ignoreArticles, out var accentColor);
                    var isSelected = i < _Tiles.Count && _Tiles[i].Selected;

                    _SortTexts[i].Font.Height = sortH;
                    _SortTexts[i].MaxRect = new SRectF(rightEdge, rowY + (_TileH - sortH) * 0.5f, sortColW, sortH, Rect.Z);
                    _SortTexts[i].Color = accentColor.HasValue
                        ? new SColorF(accentColor.Value.R, accentColor.Value.G, accentColor.Value.B, isSelected ? 1f : 0.85f)
                        : new SColorF(_Artist.Color.R, _Artist.Color.G, _Artist.Color.B, _Artist.Color.A * (isSelected ? 0.95f : 0.78f));
                    _SortTexts[i].Text = sortValue;
                }
                else
                {
                    _SortTexts[i].Text = "";
                }
            }
        }

        private void _ScheduleVisibleCovers()
        {
            var generation = Volatile.Read(ref _CoverViewportGeneration);
            if (!CBase.Songs.IsInCategory())
            {
                return;
            }

            var itemCount = CBase.Songs.GetNumSongsVisible();
            var start = Math.Max(0, _Offset - 2);
            var end = Math.Min(itemCount - 1, _Offset + _ListLength + 1);
            for (var idx = start; idx <= end; idx++)
            {
                var song = CBase.Songs.GetVisibleSong(idx);
                song?.RequestSmallCover(generation, () => Volatile.Read(ref _CoverViewportGeneration));
            }
        }

        public override void Update(SScreenSongOptions songOptions)
        {
            var sortChanged = _CurrentSorting != songOptions.Sorting.SongSorting || _LastKnownTabs != songOptions.Sorting.Tabs;
            _CurrentSorting = songOptions.Sorting.SongSorting;
            _LastKnownTabs = songOptions.Sorting.Tabs;

            base.Update(songOptions);

            if (sortChanged)
            {
                _UpdateList(true);
            }

            if (_CoverRequestPending && _CoverRequestTimer.ElapsedMilliseconds >= _CoverDebounceMs)
            {
                _CoverRequestPending = false;
                _ScheduleVisibleCovers();
            }

            if (songOptions.Selection.RandomOnly)
            {
                _PreviewSelectedSong();
            }

            if (_Length < 0 && CBase.Songs.IsInCategory() && CBase.BackgroundMusic.GetLength() > 0)
            {
                _UpdateLength(CBase.Songs.GetVisibleSong(_PreviewNr));
            }
        }

        private void _UpdatePreview()
        {
            //First hide everything so we just have to set what we actually want
            _CoverBig.Texture = _CoverBigBGTexture;
            _Artist.Text = string.Empty;
            _Title.Text = string.Empty;
            _SongLength.Text = string.Empty;
            _SongYear.Text = string.Empty;
            _SongDifficulty.Text = string.Empty;
            _SongDifficulty.Visible = false;
            _DuetIcon.Visible = false;
            _RapIcon.Visible = false;
            _VideoIcon.Visible = false;
            _MedleyCalcIcon.Visible = false;
            _MedleyTagIcon.Visible = false;
            _InstrumentalIcon.Visible = false;
            _VocalsIcon.Visible = false;
            _Length = -1f;

            //Check if nothing is selected (for preview)
            if (_PreviewNr < 0)
            {
                return;
            }

            if (CBase.Songs.IsInCategory())
            {
                var song = CBase.Songs.GetVisibleSong(_PreviewNr);
                //Check if we have a valid song (song still visible, index >=0 etc is checked by framework)
                if (song == null)
                {
                    //Display at least the category
                    var category = CBase.Songs.GetCategory(CBase.Songs.GetCurrentCategoryIndex());
                    //Check if we have a valid category
                    if (category == null)
                    {
                        return;
                    }

                    _CoverBig.Texture = category.CoverTextureBig;
                    _Artist.Text = category.Name;
                    return;
                }

                _CoverBig.Texture = song.CoverTextureBig;
                _Artist.Text = song.Artist;
                _Title.Text = song.Title;
                _SongYear.Text = song.Year;
                if (song.Difficulty.Overall >= 1.0f)
                {
                    _SongDifficulty.Text = "★ " + song.Difficulty.Overall.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                    _SongDifficulty.Color = SDifficultyMetrics.GetTierColor(song.Difficulty.Overall);
                    _SongDifficulty.Visible = true;
                }
                else
                {
                    _SongDifficulty.Text = String.Empty;
                    _SongDifficulty.Visible = false;
                }
                _DuetIcon.Visible = song.IsDuet;
                _RapIcon.Visible = song.IsRap;
                _VideoIcon.Visible = song.Video != "";
                _MedleyCalcIcon.Visible = song.Medley.Source == EDataSource.Calculated;
                _MedleyTagIcon.Visible = song.Medley.Source == EDataSource.Tag;
                _InstrumentalIcon.Visible = song.HasInstrumental();
                _VocalsIcon.Visible = song.HasVocals();

                _UpdateLength(song);
            }
            else
            {
                var category = CBase.Songs.GetCategory(_PreviewNr);
                //Check if we have a valid category
                if (category == null)
                {
                    return;
                }

                _CoverBig.Texture = category.CoverTextureBig;
                _Artist.Text = category.Name;

                var num = category.GetNumSongsNotSung();
                var songOrSongs = num == 1 ? "TR_SCREENSONG_NUMSONG" : "TR_SCREENSONG_NUMSONGS";
                _Title.Text = CBase.Language.Translate(songOrSongs).Replace("%v", num.ToString());
            }
        }

        private void _UpdateLength(CSong song)
        {
            if (song == null)
            {
                return;
            }

            var time = CBase.BackgroundMusic.GetLength();
            if (Math.Abs(song.End) > 0.001)
            {
                time = song.End;
            }

            // The audiobackend is ready to return the length
            if (time > 0)
            {
                time -= song.Start;
                var min = (int)Math.Floor(time / 60f);
                var sec = (int)(time - min * 60f);
                _SongLength.Text = min.ToString("00") + ":" + sec.ToString("00");
                _Length = time;
            }
            else
            {
                _SongLength.Text = "...";
            }
        }

        public override void OnShow()
        {
            _LastKnownElements = -1; //Force refresh of list
            if (!CBase.Songs.IsInCategory())
            {
                if ((CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_OFF && CBase.Songs.GetNumCategories() > 0) || CBase.Songs.GetNumCategories() == 1)
                {
                    _EnterCategory(0);
                }
            }

            if (CBase.Songs.IsInCategory())
            {
                SetSelectedSong(_SelectionNr < 0 ? 0 : _SelectionNr);
            }
            else
            {
                SetSelectedCategory(_SelectionNr < 0 ? 0 : _SelectionNr);
            }

            _PreviewSelectedSong();
            _UpdateListIfRequired();
            _UpdatePreview();
        }

        public override bool HandleInput(ref SKeyEvent keyEvent, SScreenSongOptions options)
        {
            if (keyEvent.KeyPressed)
            {
                return false;
            }

            var moveAllowed = !options.Selection.RandomOnly || (options.Selection.CategoryChangeAllowed && !CBase.Songs.IsInCategory());
            var catChangePossible = CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_ON && options.Selection.CategoryChangeAllowed;

            //If nothing selected set a reasonable default value
            if (keyEvent.IsArrowKey() && moveAllowed && _SelectionNr < 0)
            {
                _SelectionNr = _PreviewNr < 0 ? _Offset : _PreviewNr;
            }

            switch (keyEvent.Key)
            {
                case Keys.Enter:
                    if (CBase.Songs.IsInCategory())
                    {
                        if (_SelectionNr >= 0 && _PreviewNr != _SelectionNr)
                        {
                            _PreviewSelectedSong();
                            keyEvent.Handled = true;
                        }
                    }
                    else
                    {
                        _EnterCategory(_PreviewNr);
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.Escape:
                case Keys.Back:
                    if (CBase.Songs.IsInCategory() && catChangePossible)
                    {
                        LeaveSelectedCategory();
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.PageUp:
                    if (catChangePossible && CBase.Songs.IsInCategory() && (keyEvent.Mod == EModifier.Ctrl || keyEvent.Mod == EModifier.Alt))
                    {
                        _PrevCategory();
                        keyEvent.Handled = true;
                    }
                    else if (moveAllowed)
                    {
                        if (_SelectionNr - _ListLength <= 0)
                        {
                            _SelectionNr = 0;
                        }
                        else
                        {
                            _SelectionNr = _SelectionNr - _ListLength;
                        }

                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.PageDown:
                    if (catChangePossible && CBase.Songs.IsInCategory() && (keyEvent.Mod == EModifier.Ctrl || keyEvent.Mod == EModifier.Alt))
                    {
                        _NextCategory();
                        keyEvent.Handled = true;
                    }
                    else if (moveAllowed)
                    {
                        var maxCount_PageDown = CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_ON && !CBase.Songs.IsInCategory() ? CBase.Songs.GetNumCategories()
                            : CBase.Songs.GetNumSongsVisible();
                        if (_SelectionNr + _ListLength >= maxCount_PageDown)
                        {
                            _SelectionNr = maxCount_PageDown - 1;
                        }
                        else
                        {
                            _SelectionNr = _SelectionNr + _ListLength;
                        }

                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.Home:
                    if (moveAllowed)
                    {
                        _SelectionNr = 0;
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.End:
                    var maxCount_End = CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_ON && !CBase.Songs.IsInCategory() ? CBase.Songs.GetNumCategories()
                        : CBase.Songs.GetNumSongsVisible();
                    if (moveAllowed)
                    {
                        _SelectionNr = maxCount_End - 1;
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.Left:
                    //Check for >0 so we do not allow selection of nothing (-1)
                    if (_SelectionNr > 0 && moveAllowed)
                    {
                        _SelectionNr--;
                        _AutoplayPreviewIfEnabled();
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.Right:
                    if (moveAllowed)
                    {
                        _SelectionNr++;
                        _AutoplayPreviewIfEnabled();
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.Up:
                    if (keyEvent.ModShift)
                    {
                        if (catChangePossible)
                        {
                            _PrevCategory();
                            keyEvent.Handled = true;
                        }
                    }
                    else if (_SelectionNr >= 1 && moveAllowed)
                    {
                        _SelectionNr -= 1;
                        _AutoplayPreviewIfEnabled();
                        keyEvent.Handled = true;
                    }

                    break;

                case Keys.Down:
                    if (keyEvent.ModShift)
                    {
                        if (catChangePossible)
                        {
                            _NextCategory();
                            keyEvent.Handled = true;
                        }
                    }
                    else if (moveAllowed)
                    {
                        _SelectionNr += 1;
                        _AutoplayPreviewIfEnabled();
                        keyEvent.Handled = true;
                    }

                    break;
            }

            if (!CBase.Songs.IsInCategory())
            {
                _PreviewSelectedSong();
            }

            return keyEvent.Handled;
        }

        public override bool HandleMouse(ref SMouseEvent mouseEvent, SScreenSongOptions songOptions)
        {
            if (!songOptions.Selection.RandomOnly || (!CBase.Songs.IsInCategory() && songOptions.Selection.CategoryChangeAllowed))
            {
                if (mouseEvent.Wheel != 0 && CHelper.IsInBounds(_ScrollRect, mouseEvent))
                {
                    _UpdateList(_Offset + mouseEvent.Wheel);
                }

                var lastSelection = _SelectionNr;
                var i = 0;
                var somethingSelected = false;

                var isInCategory = CBase.Songs.IsInCategory();
                var itemCount = isInCategory ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();

                foreach (var tile in _Tiles)
                {
                    var songRect = new SRectF(Rect.X, tile.Rect.Y, Rect.W, _TileH, tile.Rect.Z);
                    if (i + _Offset < itemCount && CHelper.IsInBounds(songRect, mouseEvent))
                    {
                        somethingSelected = true;
                        _SelectionNr = i + _Offset;
                        if (!isInCategory)
                        {
                            _PreviewNr = i + _Offset;
                        }

                        break;
                    }

                    i++;
                }

                //Reset selection only if we moved out of the rect to avoid loosing it when selecting random songs
                if (_MouseWasInRect && !somethingSelected)
                {
                    _SelectionNr = -1;
                }

                if (mouseEvent.Sender == ESender.WiiMote && _SelectionNr != lastSelection && _SelectionNr != -1)
                {
                    CBase.Controller.SetRumble(0.050f);
                }
            }

            _MouseWasInRect = CHelper.IsInBounds(Rect, mouseEvent);

            if (mouseEvent.RB)
            {
                if (CBase.Songs.IsInCategory() && CBase.Songs.GetNumCategories() > 0 && CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_ON &&
                    songOptions.Selection.CategoryChangeAllowed)
                {
                    LeaveSelectedCategory();
                    return true;
                }

                if (CBase.Songs.GetTabs() == EOffOn.TR_CONFIG_OFF && !songOptions.Selection.PartyMode)
                {
                    CBase.Graphics.FadeTo(EScreen.Main);
                    return true;
                }
            }
            else if (mouseEvent.LB)
            {
                if (_SelectionNr >= 0 && _MouseWasInRect)
                {
                    if (CBase.Songs.IsInCategory())
                    {
                        if (_PreviewNr == _SelectionNr)
                        {
                            return false;
                        }

                        _PreviewSelectedSong();
                    }
                    else
                    {
                        EnterSelectedCategory();
                    }

                    return true;
                }
            }

            return false;
        }

        public override void Draw()
        {
            foreach (var rowBackground in _RowBackgrounds)
            {
                rowBackground.Draw(EAspect.Stretch);
            }

            var isInCategory = CBase.Songs.IsInCategory();
            var itemCount = isInCategory ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();
            for (var t = 0; t < _Tiles.Count; t++)
            {
                var tile = _Tiles[t];
                if (t + _Offset < itemCount && isInCategory)
                {
                    var currentSong = CBase.Songs.GetVisibleSong(t + _Offset);
                    if (currentSong != null)
                    {
                        tile.Texture = currentSong.TryGetLoadedSmallCover() ?? _CoverBGTexture;
                    }
                }

                var aspect = tile.Texture != _CoverBGTexture ? EAspect.Crop : EAspect.Stretch;
                tile.Draw(aspect);
            }

            for (var i = 0; i < _Texts.Count; i++)
            {
                _Texts[i].Draw();
                _SortTexts[i].Draw();
            }

            _DrawScrollBar(_ScrollBar, _ScrollBarThumb, _Theme.SongMenuList.TileRect, _Offset, _ListLength, itemCount);

            if (!PreviewVisible)
            {
                return;
            }

            _TextBG.Draw();

            CTextureRef vidtex = null;
            if (CBase.Config.GetVideoPreview() == EOffOn.TR_CONFIG_ON)
            {
                vidtex = CBase.BackgroundMusic.IsPlayingPreview() ? CBase.BackgroundMusic.GetVideoTexture() : null;
            }

            if (vidtex != null)
            {
                if (vidtex.Color.A < 1)
                {
                    _CoverBig.Draw(EAspect.Crop);
                }

                var rect = CHelper.FitInBounds(_CoverBig.Rect, vidtex.OrigAspect, EAspect.Crop);
                CBase.Drawing.DrawTexture(vidtex, rect, vidtex.Color, _CoverBig.Rect);
                CBase.Drawing.DrawTextureReflection(vidtex, rect, vidtex.Color, _CoverBig.Rect, _CoverBig.ReflectionSpace, _CoverBig.ReflectionHeight);
            }
            else
            {
                _CoverBig.Draw(EAspect.Crop);
            }

            foreach (var element in _SubElements)
            {
                element.Draw();
            }
        }

        public override CStatic GetSelectedSongCover()
        {
            var selected = _Tiles.FirstOrDefault(tile => tile.Selected);
            if (selected != null && selected.Texture == _CoverBGTexture && CBase.Songs.IsInCategory())
            {
                var song = CBase.Songs.GetVisibleSong(_SelectionNr);
                if (song != null)
                {
                    selected.Texture = song.CoverTextureSmallNoWait;
                }
            }

            return selected;
        }

        public override bool IsMouseOverSelectedSong(SMouseEvent mEvent)
        {
            for (var i = 0; i < _Tiles.Count; i++)
            {
                if (!_Tiles[i].Selected)
                {
                    continue;
                }

                var tileRect = _Tiles[i].Rect;
                return CHelper.IsInBounds(new SRectF(Rect.X, tileRect.Y, Rect.W, _TileH, tileRect.Z), mEvent);
            }

            return false;
        }

        protected override void _EnterCategory(int categoryNr)
        {
            base._EnterCategory(categoryNr);

            SetSelectedSong(0);
            _UpdateListIfRequired();
        }

        protected override void _LeaveCategory()
        {
            base._LeaveCategory();
            _UpdateListIfRequired();
        }

        private void _NextCategory()
        {
            if (CBase.Songs.IsInCategory())
            {
                CBase.Songs.NextCategory();
                _EnterCategory(CBase.Songs.GetCurrentCategoryIndex());
            }
        }

        private void _PrevCategory()
        {
            if (CBase.Songs.IsInCategory())
            {
                CBase.Songs.PrevCategory();
                _EnterCategory(CBase.Songs.GetCurrentCategoryIndex());
            }
        }

        private void _UpdateListIfRequired()
        {
            var curElements = CBase.Songs.IsInCategory() ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();
            if (_LastKnownElements == curElements && _LastKnownCategory == CBase.Songs.GetCurrentCategoryIndex())
            {
                return;
            }

            _LastKnownCategory = CBase.Songs.GetCurrentCategoryIndex();
            _LastKnownElements = curElements;
            CBase.Songs.UpdateRandomSongList();
            _UpdateList(true);
        }

        private void _UpdateList(bool force = false)
        {
            var isInCategory = CBase.Songs.IsInCategory();
            var itemCount = isInCategory ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();
            var halfListLength = _ListLength / 2;
            int offset;

            if (_SelectionNr < _Offset && _SelectionNr >= 0)
            {
                if (_SelectionNr - halfListLength >= 0)
                {
                    offset = _SelectionNr - halfListLength;
                }
                else
                {
                    offset = 0;
                }
            }
            else if (_SelectionNr >= _Offset + _ListLength)
            {
                if (_SelectionNr + halfListLength > itemCount)
                {
                    offset = itemCount - _ListLength;
                }
                else
                {
                    offset = _SelectionNr - halfListLength;
                }
            }
            else
            {
                offset = _Offset;
            }

            _UpdateList(offset, force);
        }

        private void _UpdateList(int offset, bool force = false)
        {
            var isInCategory = CBase.Songs.IsInCategory();
            var itemCount = isInCategory ? CBase.Songs.GetNumSongsVisible() : CBase.Songs.GetNumCategories();
            var totalSongNumber = CBase.Songs.GetNumSongs();

            offset = offset.Clamp(0, itemCount - _ListLength, true);

            if (offset == _Offset && !force)
            {
                return;
            }

            Interlocked.Increment(ref _CoverViewportGeneration);

            for (var i = 0; i < _Tiles.Count; i++)
            {
                if (i + offset < itemCount)
                {
                    _Tiles[i].Color = new SColorF(1f, 1f, 1f, 1f);
                    if (isInCategory)
                    {
                        var currentSong = CBase.Songs.GetVisibleSong(i + offset);
                        _Tiles[i].Texture = currentSong.TryGetLoadedSmallCover() ?? _CoverBGTexture;

                        if (CBase.Config.GetSongSorting() == ESongSorting.TR_CONFIG_TITLE_LETTER)
                        {
                            _Texts[i].Text = currentSong.Title + " - " + currentSong.Artist;
                        }
                        else
                        {
                            _Texts[i].Text = currentSong.Artist + " - " + currentSong.Title;
                        }
                    }
                    else
                    {
                        var currentCat = CBase.Songs.GetCategory(i + offset);
                        _Tiles[i].Texture = currentCat.CoverTextureSmall;
                        var num = currentCat.GetNumSongsNotSung();
                        var songOrSongs = num == 1 ? "TR_SCREENSONG_NUMSONG" : "TR_SCREENSONG_NUMSONGS";
                        _Texts[i].Text = currentCat.Name + " " + CBase.Language.Translate(songOrSongs).Replace("%v", num.ToString());
                    }
                }
                else
                {
                    _Tiles[i].Texture = _CoverBGTexture;
                    _Tiles[i].Color.A = 0;
                    _Texts[i].Text = "";
                    _SortTexts[i].Text = "";
                }
            }

            _Offset = offset;
            _UpdateTileSelection();

            if (isInCategory)
            {
                if (force)
                {
                    _CoverRequestPending = false;
                    _ScheduleVisibleCovers();
                }
                else
                {
                    _CoverRequestTimer.Restart();
                    _CoverRequestPending = true;
                }
            }
            else
            {
                _CoverRequestPending = false;
            }
        }

        public override void LoadSkin()
        {
            foreach (var themeable in _SubElements.OfType<IThemeable>())
            {
                themeable.LoadSkin();
            }

            // Those are drawn seperately so they are not in the above list
            _CoverBig.LoadSkin();
            _TextBG.LoadSkin();
            _ScrollBar?.LoadSkin();
            _ScrollBarThumb?.LoadSkin();

            base.LoadSkin();
        }
    }
}