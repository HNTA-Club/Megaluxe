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
using System.Linq;
using SkiaSharp;
using VocaluxeLib;
using VocaluxeLib.Draw;
using VocaluxeLib.Log;

namespace Vocaluxe.Base.Fonts
{
    class CFontStyle : IDisposable
    {
        private const int _MaxCachedGlyphs = 1024;

        private readonly string _FilePath;
        public readonly float Outline; //0..1, 0=not outline 1=100% outline
        public readonly SColorF OutlineColor;
        private readonly float _MaxGlyphHeight;
        private readonly Dictionary<int, (CGlyph Glyph, LinkedListNode<int> Node)> _Glyphs = new Dictionary<int, (CGlyph, LinkedListNode<int>)>();
        private readonly LinkedList<int> _GlyphLru = new LinkedList<int>();
        private readonly object _TypefaceLock = new object();
        private SKTypeface _Typeface;
        private bool _TypefaceLoaded;
        private readonly Dictionary<int, SKTypeface> _FallbackTypefaces = new Dictionary<int, SKTypeface>();
        private static readonly object _FallbackFamiliesLock = new object();
        private static readonly Dictionary<string, SKTypeface> _FallbackFamilies = new Dictionary<string, SKTypeface>();
        private readonly Dictionary<SKTypeface, SKFont> _GlyphCheckFonts = new Dictionary<SKTypeface, SKFont>();

        public CFontStyle(string file, float outline, SColorF outlineColor)
        {
            _FilePath = file;
            Outline = outline;
            OutlineColor = outlineColor;

            switch (CConfig.Config.Graphics.TextureQuality)
            {
                case ETextureQuality.TR_CONFIG_TEXTURE_LOWEST:
                    _MaxGlyphHeight = 40f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_LOW:
                    _MaxGlyphHeight = 60f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_MEDIUM:
                    _MaxGlyphHeight = 80f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_HIGH:
                    _MaxGlyphHeight = 120f;
                    break;
                case ETextureQuality.TR_CONFIG_TEXTURE_HIGHEST:
                    _MaxGlyphHeight = 160f;
                    break;
                default:
                    _MaxGlyphHeight = 80f;
                    break;
            }
        }

        public SKTypeface GetTypeface()
        {
            if (!_TypefaceLoaded)
            {
                lock (_TypefaceLock)
                {
                    if (_Disposed)
                    {
                        return SKTypeface.Default;
                    }

                    if (!_TypefaceLoaded)
                    {
                        try
                        {
                            var loaded = SKTypeface.FromFile(_FilePath);
                            if (loaded == null)
                            {
                                CLog.Error("Error opening font file " + _FilePath);
                            }

                            _Typeface = loaded;
                        }
                        catch (Exception e)
                        {
                            CLog.Error("Error opening font file " + _FilePath + ": " + e.Message);
                        }
                        finally
                        {
                            _TypefaceLoaded = true;
                        }
                    }
                }
            }

            lock (_TypefaceLock)
            {
                return !_Disposed && _Typeface != null ? _Typeface : SKTypeface.Default;
            }
        }

        public SKTypeface GetTypeface(char chr)
        {
            return GetTypeface((int)chr);
        }

        public SKTypeface GetTypeface(int codePoint)
        {
            var typeface = GetTypeface();
            if (_ContainsGlyph(typeface, codePoint))
            {
                return typeface;
            }

            lock (_FallbackTypefaces)
            {
                if (_Disposed)
                {
                    return typeface;
                }

                SKTypeface fallback;
                if (!_FallbackTypefaces.TryGetValue(codePoint, out fallback))
                {
                    lock (_FallbackFamiliesLock)
                    {
                        fallback = _FallbackFamilies.Values.FirstOrDefault(known => _ContainsGlyph(known, codePoint));
                    }

                    if (fallback != null)
                    {
                        _FallbackTypefaces.Add(codePoint, fallback);
                        return fallback;
                    }

                    fallback = SKFontManager.Default.MatchCharacter(typeface.FamilyName, typeface.FontStyle, null, codePoint);
                    if (fallback != null && !_ContainsGlyph(fallback, codePoint))
                    {
                        fallback.Dispose();
                        fallback = null;
                    }

                    if (fallback != null)
                    {
                        lock (_FallbackFamiliesLock)
                        {
                            SKTypeface known;
                            if (_FallbackFamilies.TryGetValue(fallback.FamilyName, out known))
                            {
                                fallback.Dispose();
                                fallback = known;
                            }
                            else
                            {
                                _FallbackFamilies.Add(fallback.FamilyName, fallback);
                            }
                        }
                    }

                    _FallbackTypefaces.Add(codePoint, fallback);
                }

                return fallback ?? typeface;
            }
        }

        private bool _ContainsGlyph(SKTypeface typeface, int codePoint)
        {
            if (typeface == null)
            {
                return false;
            }

            lock (_GlyphCheckFonts)
            {
                if (_Disposed)
                {
                    return false;
                }

                SKFont font;
                if (!_GlyphCheckFonts.TryGetValue(typeface, out font))
                {
                    font = new SKFont(typeface);
                    _GlyphCheckFonts[typeface] = font;
                }

                return font.ContainsGlyph(codePoint);
            }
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
            (CGlyph Glyph, LinkedListNode<int> Node) entry;
            if (!_Glyphs.TryGetValue(codePoint, out entry))
            {
                var maxHeight = height < 0 || _MaxGlyphHeight + 50 >= height ? _MaxGlyphHeight : (float)Math.Round(height / 50) * 50;
                var created = new CGlyph(codePoint, this, maxHeight);
                var node = _GlyphLru.AddFirst(codePoint);
                entry = (created, node);
                _Glyphs.Add(codePoint, entry);

                while (_Glyphs.Count > _MaxCachedGlyphs && _GlyphLru.Last != null)
                {
                    var evictKey = _GlyphLru.Last.Value;
                    _GlyphLru.RemoveLast();
                    if (_Glyphs.TryGetValue(evictKey, out var evicted))
                    {
                        _Glyphs.Remove(evictKey);
                        evicted.Glyph.UnloadTexture();
                    }
                }
            }
            else
            {
                _GlyphLru.Remove(entry.Node);
                _GlyphLru.AddFirst(entry.Node);

                if (entry.Glyph.MaxHeight + 50 < height)
                {
                    entry.Glyph.UnloadTexture();
                    var replacement = new CGlyph(codePoint, this, (float)Math.Round(height / 50) * 50);
                    entry = (replacement, entry.Node);
                    _Glyphs[codePoint] = entry;
                }
            }

            return entry.Glyph;
        }

        private void _UnloadGlyphs()
        {
            foreach (var entry in _Glyphs.Values)
            {
                entry.Glyph.UnloadTexture();
            }

            _Glyphs.Clear();
            _GlyphLru.Clear();
        }

        private bool _Disposed;

        public void Dispose()
        {
            lock (_TypefaceLock)
            {
                lock (_FallbackTypefaces)
                {
                    lock (_GlyphCheckFonts)
                    {
                        if (_Disposed)
                        {
                            return;
                        }

                        _Disposed = true;

                        foreach (var font in _GlyphCheckFonts.Values)
                        {
                            font.Dispose();
                        }

                        _GlyphCheckFonts.Clear();
                    }

                    _FallbackTypefaces.Clear();
                }

                if (_Typeface != null)
                {
                    _Typeface.Dispose();
                    _Typeface = null;
                }
            }

            _UnloadGlyphs();
            GC.SuppressFinalize(this);
        }
    }
}