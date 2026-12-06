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
using System.Drawing;
using System.Drawing.Text;
using VocaluxeLib;
using VocaluxeLib.Draw;
using VocaluxeLib.Log;

namespace Vocaluxe.Base.Fonts
{
    class CFontStyle : IDisposable
    {
        private readonly string _FilePath;
        private readonly EStyle _Style;
        public readonly float Outline; //0..1, 0=not outline 1=100% outline
        public readonly SColorF OutlineColor;
        private readonly float _MaxGlyphHeight;
        private readonly Dictionary<int, CGlyph> _Glyphs = new Dictionary<int, CGlyph>();
        private PrivateFontCollection _Fonts;
        private FontFamily _Family;

        public CFontStyle(string file, EStyle style, float outline, SColorF outlineColor)
        {
            _FilePath = file;
            _Style = style;
            Outline = outline;
            OutlineColor = outlineColor;

            switch (CConfig.Config.Graphics.TextureQuality)
            {
                case ETextureQuality.TR_CONFIG_TEXTURE_LOWEST:
                    _MaxGlyphHeight = 20f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_LOW:
                    _MaxGlyphHeight = 40f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_MEDIUM:
                    _MaxGlyphHeight = 60f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_HIGH:
                    _MaxGlyphHeight = 80f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_HIGHEST:
                    _MaxGlyphHeight = 100f;
                    break;
                default:
                    _MaxGlyphHeight = 60f;
                    break;
            }
        }

        private FontStyle _GetSystemFontStyle()
        {
            switch (_Style)
            {
                case EStyle.Normal:
                    return FontStyle.Regular;
                case EStyle.Italic:
                    return FontStyle.Italic;
                case EStyle.Bold:
                    return FontStyle.Bold;
                case EStyle.BoldItalic:
                    return FontStyle.Bold | FontStyle.Italic;
            }

            throw new ArgumentException("Invalid style: " + _Style);
        }

        public Font GetSystemFont(float height)
        {
            if (_Fonts == null)
            {
                _Fonts = new PrivateFontCollection();
                try
                {
                    _Fonts.AddFontFile(_FilePath);
                    _Family = _Fonts.Families[0];
                }
                catch (Exception e)
                {
                    CLog.Error("Error opening font file " + _FilePath + ": " + e.Message);
                }
            }
            return new Font(_Family, height, _GetSystemFontStyle(), GraphicsUnit.Pixel);
        }

        public void DrawGlyph(int codePoint, float fontHeight, float x, float y, float z, SColorF color, bool allMonitors = true)
        {
            CTextureRef texture;
            SRectF rect;
            GetOrAddGlyph(codePoint, fontHeight).GetTextureAndRect(fontHeight, x, y, z, out texture, out rect);
            CDraw.DrawTexture(texture, rect, color, false, allMonitors);
        }

        public void DrawGlyph(int codePoint, float fontHeight, float x, float y, float z, SColorF color, float begin, float end)
        {
            CTextureRef texture;
            SRectF rect;
            GetOrAddGlyph(codePoint, fontHeight).GetTextureAndRect(fontHeight, x, y, z, out texture, out rect);
            CDraw.DrawTexture(texture, rect, color, begin, end);
        }

        public void DrawGlyphReflection(int codePoint, float fontHeight, float x, float y, float z, SColorF color, float rspace, float rheight)
        {
            CTextureRef texture;
            SRectF rect;
            GetOrAddGlyph(codePoint, fontHeight).GetTextureAndRect(fontHeight, x, y, z, out texture, out rect);
            CDraw.DrawTextureReflection(texture, rect, color, rect, rspace, rheight);
        }

        public float GetWidth(int codePoint, float height)
        {
            return GetOrAddGlyph(codePoint, height).GetWidth(height);
        }

        public float GetHeight(int codePoint, float height)
        {
            return GetOrAddGlyph(codePoint, height).GetHeight(height);
        }

        public CGlyph GetOrAddGlyph(int codePoint, float height)
        {
            CGlyph glyph;
            if (!_Glyphs.TryGetValue(codePoint, out glyph))
            {
                float maxHeight = (height < 0 || _MaxGlyphHeight + 50 >= height) ? _MaxGlyphHeight : (float)Math.Round(height / 50) * 50;
                glyph = new CGlyph(codePoint, this, maxHeight);
                _Glyphs.Add(codePoint, glyph);
            }

            if (glyph.MaxHeight + 50 < height)
            {
                glyph.UnloadTexture();
                glyph = new CGlyph(codePoint, this, (float)Math.Round(height / 50) * 50);
                _Glyphs[codePoint] = glyph;
            }

            return glyph;
        }

        private void _UnloadGlyphs()
        {
            foreach (var glyph in _Glyphs.Values)
            {
                glyph.UnloadTexture();
            }

            _Glyphs.Clear();
        }

        private bool _Disposed;

        public void Dispose()
        {
            if (!_Disposed)
            {
                if (_Fonts != null)
                {
                    _Fonts.Dispose();
                    _Fonts = null;
                }

                _UnloadGlyphs();
                _Disposed = true;
            }

            GC.SuppressFinalize(this);
        }
    }
}