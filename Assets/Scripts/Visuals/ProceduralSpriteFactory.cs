using System.Collections.Generic;
using UnityEngine;
using LiquidSort.Data;

namespace LiquidSort.Visuals
{
    public struct TubeVisualSet
    {
        public Sprite Mask;
        public Sprite BackGlass;
        public Sprite FrontGlass;
        public Sprite Preview;
    }

    /// <summary>
    /// Generates crisp, anti-aliased procedural sprites for glass vessels, UI panels, icons, and lab background.
    /// </summary>
    public static class ProceduralSpriteFactory
    {
        private static readonly Dictionary<TubeStyleType, TubeVisualSet> TubeCache = new Dictionary<TubeStyleType, TubeVisualSet>();
        private static readonly Dictionary<string, Sprite> PanelCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<BoosterType, Sprite> BoosterIconCache = new Dictionary<BoosterType, Sprite>();
        private static Sprite _whiteSprite;
        private static Sprite _circleSprite;
        private static Sprite _gearSprite;
        private static Sprite _labBgSprite;
        private static Sprite _spotlightSprite;
        private static Sprite _coinSprite;
        private static Sprite _arrowLeftSprite;
        private static Sprite _arrowRightSprite;
        private static Sprite _freezeTimerBarSprite;
        private static Sprite _freezeVignetteSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            TubeCache.Clear();
            PanelCache.Clear();
            BoosterIconCache.Clear();
            _whiteSprite = null;
            _circleSprite = null;
            _gearSprite = null;
            _labBgSprite = null;
            _spotlightSprite = null;
            _coinSprite = null;
            _arrowLeftSprite = null;
            _arrowRightSprite = null;
            _freezeTimerBarSprite = null;
            _freezeVignetteSprite = null;
        }

        public static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _whiteSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = size * 0.48f;
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01((r - d) * 0.9f + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _circleSprite;
        }

        public static TubeVisualSet GetTubeVisuals(TubeStyleType style)
        {
            if (TubeCache.TryGetValue(style, out TubeVisualSet cached) && cached.FrontGlass != null && cached.Mask != null)
            {
                return cached;
            }

            const int w = 256;
            const int h = 384;
            const float ppu = 128f;

            var maskTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var backTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var frontTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var previewTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

            Color[] previewColors =
            {
                LiquidColorPalette.GetColor(2), // Beaker: Neon Green (Img 6)
                LiquidColorPalette.GetColor(8), // TestTube: Red (Img 2)
                LiquidColorPalette.GetColor(0), // Erlenmeyer: Cyan (Img 5)
                LiquidColorPalette.GetColor(5)  // RoundFlask: Royal Blue (Img 7)
            };
            Color sampleColor = previewColors[Mathf.Clamp((int)style, 0, previewColors.Length - 1)];
            Color sampleTopMeniscus = Color.Lerp(sampleColor, Color.white, 0.32f);
            TubeStyleInfo info = TubeStyleInfo.GetInfo(style);

            for (int py = 0; py < h; py++)
            {
                float ny = (py / (float)(h - 1)) - 0.5f; // -0.5 .. +0.5
                for (int px = 0; px < w; px++)
                {
                    float nx = ((px / (float)(w - 1)) - 0.5f) * (w / (float)h) * 1.5f; // normalized aspect-friendly X
                    float sdfInterior = EvaluateVesselInteriorSDF(style, nx, ny);
                    float sdfRim = EvaluateVesselRimSDF(style, nx, ny);

                    // 1. Mask (pure white inside interior)
                    float insideAlpha = Mathf.Clamp01(-sdfInterior * 200f + 0.5f);
                    maskTex.SetPixel(px, py, new Color(1f, 1f, 1f, insideAlpha));

                    // 2. Back glass (dark-navy translucent glass interior matching reference)
                    Color backCol = new Color(0.24f, 0.27f, 0.42f, insideAlpha * 0.46f);
                    backTex.SetPixel(px, py, backCol);

                    // 3. Front glass: crisp white outline + 3D oval rim + smooth left glossy reflection
                    float wallBand = Mathf.Clamp01(1f - Mathf.Abs(sdfInterior - 0.007f) / 0.011f);
                    if (ny > 0.405f && Mathf.Abs(nx) < GetOpenMouthHalfWidth(style))
                    {
                        wallBand = 0f;
                    }

                    float rimAlpha = Mathf.Clamp01(-sdfRim * 240f + 0.5f);

                    // Smooth left-side vertical/curved specular highlight matching reference images
                    float mouthW = GetOpenMouthHalfWidth(style);
                    float leftWallX = GetLeftWallApproxX(style, ny);
                    float glossOffset = nx - (leftWallX + 0.055f);
                    float glossBand = (glossOffset > -0.025f && glossOffset < 0.035f && ny < 0.38f && ny > -0.37f)
                        ? (1f - Mathf.Abs(glossOffset - 0.005f) / 0.03f)
                        : 0f;
                    float glossAlpha = insideAlpha * Mathf.Clamp01(glossBand) * 0.28f;

                    // 3D oval rim shading
                    float rimHole = EvaluateVesselRimHoleSDF(style, nx, ny);
                    float rimHoleAlpha = Mathf.Clamp01(-rimHole * 240f + 0.5f);
                    Color rimOuterCol = Color.Lerp(new Color(0.76f, 0.84f, 0.94f, 1f), Color.white, Mathf.Clamp01(0.55f + (ny - 0.435f) * 20f));
                    Color rimCol = Color.Lerp(rimOuterCol, new Color(0.20f, 0.24f, 0.38f, 1f), rimHoleAlpha * 0.72f);

                    Color outlineColor = new Color(0.90f, 0.94f, 1f, 1f);

                    Color frontCol = new Color(1f, 1f, 1f, glossAlpha);
                    if (wallBand > 0.001f)
                    {
                        frontCol = BlendOver(frontCol, new Color(outlineColor.r, outlineColor.g, outlineColor.b, wallBand * 0.96f));
                    }
                    if (rimAlpha > 0.001f)
                    {
                        frontCol = BlendOver(frontCol, new Color(rimCol.r, rimCol.g, rimCol.b, rimAlpha));
                    }
                    frontTex.SetPixel(px, py, frontCol);

                    // 4. Preview sprite (back + vibrant liquid + top meniscus + front)
                    Color prevCol = backCol;
                    float fillTop = info.LiquidTopNorm * 0.96f;
                    if (insideAlpha > 0.001f && ny >= info.LiquidBottomNorm - 0.02f && ny <= fillTop)
                    {
                        bool isMeniscus = ny > fillTop - 0.032f;
                        Color liq = isMeniscus ? sampleTopMeniscus : sampleColor;
                        liq.a = insideAlpha;
                        prevCol = BlendOver(prevCol, liq);
                    }
                    prevCol = BlendOver(prevCol, frontCol);
                    previewTex.SetPixel(px, py, prevCol);
                }
            }

            maskTex.Apply();
            backTex.Apply();
            frontTex.Apply();
            previewTex.Apply();

            var set = new TubeVisualSet
            {
                Mask = Sprite.Create(maskTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu),
                BackGlass = Sprite.Create(backTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu),
                FrontGlass = Sprite.Create(frontTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu),
                Preview = Sprite.Create(previewTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu)
            };

            TubeCache[style] = set;
            return set;
        }

        private static float GetOpenMouthHalfWidth(TubeStyleType style)
        {
            switch (style)
            {
                case TubeStyleType.Beaker: return 0.30f;
                case TubeStyleType.TestTube: return 0.21f;
                case TubeStyleType.ErlenmeyerFlask: return 0.13f;
                case TubeStyleType.RoundFlask: return 0.13f;
                default: return 0.28f;
            }
        }

        private static float EvaluateVesselInteriorSDF(TubeStyleType style, float x, float y)
        {
            switch (style)
            {
                case TubeStyleType.Beaker:
                    // Wide cylindrical body with rounded bottom corners
                    return SdRoundBox(x, y - 0.01f, 0.31f, 0.43f, 0.07f);

                case TubeStyleType.TestTube:
                    // Narrow tall tube with full semicircular U-bottom
                    return SdRoundBox(x, y - 0.01f, 0.22f, 0.43f, 0.21f);

                case TubeStyleType.ErlenmeyerFlask:
                    // Narrow neck above y=0.14, conical body below down to y=-0.42
                    return SdErlenmeyer(x, y);

                case TubeStyleType.RoundFlask:
                    // Narrow neck above y=0.12, circular bulb centered at (0, -0.14)
                    float neck = SdRoundBox(x, y - 0.28f, 0.135f, 0.16f, 0.02f);
                    float bulb = Vector2.Distance(new Vector2(x, y), new Vector2(0f, -0.14f)) - 0.30f;
                    return SmoothMin(neck, bulb, 0.05f);

                default:
                    return SdRoundBox(x, y, 0.30f, 0.43f, 0.06f);
            }
        }

        private static float GetLeftWallApproxX(TubeStyleType style, float y)
        {
            switch (style)
            {
                case TubeStyleType.Beaker: return -0.31f;
                case TubeStyleType.TestTube: return -0.22f;
                case TubeStyleType.ErlenmeyerFlask:
                    if (y > 0.14f) return -0.135f;
                    float t = Mathf.Clamp01((y + 0.42f) / 0.56f);
                    return -Mathf.Lerp(0.35f, 0.135f, t);
                case TubeStyleType.RoundFlask:
                    if (y > 0.12f) return -0.135f;
                    float dy = y + 0.14f;
                    float r = 0.28f;
                    float under = Mathf.Max(0f, r * r - dy * dy);
                    return -Mathf.Sqrt(under);
                default: return -0.25f;
            }
        }

        private static float EvaluateVesselRimHoleSDF(TubeStyleType style, float x, float y)
        {
            float halfW = GetOpenMouthHalfWidth(style) * 0.92f;
            float rx = x / halfW;
            float ry = (y - 0.435f) / 0.014f;
            return (Mathf.Sqrt(rx * rx + ry * ry) - 1f) * 0.02f;
        }

        private static float EvaluateVesselRimSDF(TubeStyleType style, float x, float y)
        {
            float halfW;
            switch (style)
            {
                case TubeStyleType.Beaker: halfW = 0.36f; break;
                case TubeStyleType.TestTube: halfW = 0.28f; break;
                case TubeStyleType.ErlenmeyerFlask: halfW = 0.185f; break;
                case TubeStyleType.RoundFlask: halfW = 0.185f; break;
                default: halfW = 0.35f; break;
            }
            float rx = x / halfW;
            float ry = (y - 0.435f) / 0.028f;
            return (Mathf.Sqrt(rx * rx + ry * ry) - 1f) * 0.03f;
        }

        private static float SdRoundBox(float x, float y, float bx, float by, float r)
        {
            float dx = Mathf.Abs(x) - (bx - r);
            float dy = Mathf.Abs(y) - (by - r);
            float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outDist + inDist - r;
        }

        private static float SdErlenmeyer(float x, float y)
        {
            // Neck from y=0.14..0.44, halfWidth=0.135; Cone from y=-0.42..0.14, halfWidth 0.37 -> 0.135
            float neck = SdRoundBox(x, y - 0.29f, 0.135f, 0.15f, 0.02f);

            float t = Mathf.Clamp01((y - (-0.42f)) / (0.14f - (-0.42f)));
            float coneHalfW = Mathf.Lerp(0.37f, 0.135f, t);
            float dx = Mathf.Abs(x) - coneHalfW;
            float dyBottom = -0.42f - y;
            float dyTop = y - 0.16f;
            float dy = Mathf.Max(dyBottom, dyTop);
            float cone = Mathf.Max(dx * 0.92f, dy);

            return SmoothMin(neck, cone, 0.035f) - 0.015f;
        }

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        public static Sprite GetRoundedPanelSprite(
            int width,
            int height,
            int radius,
            Color topColor,
            Color bottomColor,
            Color borderColor,
            bool glossyHighlight)
        {
            string key = $"{width}x{height}_{radius}_{ColorUtility.ToHtmlStringRGBA(topColor)}_{ColorUtility.ToHtmlStringRGBA(bottomColor)}_{ColorUtility.ToHtmlStringRGBA(borderColor)}_{glossyHighlight}";
            if (PanelCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH) - 1f);

            for (int y = 0; y < height; y++)
            {
                float grad = y / (float)(height - 1);
                Color bodyBase = Color.Lerp(bottomColor, topColor, grad);

                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - halfW;
                    float py = y + 0.5f - halfH;
                    float dx = Mathf.Abs(px) - (halfW - r);
                    float dy = Mathf.Abs(py) - (halfH - r);
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;

                    float alpha = Mathf.Clamp01(-dist + 0.7f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = bodyBase;
                    if (glossyHighlight && grad > 0.56f && dist < -2.5f)
                    {
                        float shine = Mathf.InverseLerp(0.56f, 0.92f, grad) * 0.25f;
                        col = Color.Lerp(col, Color.white, shine);
                    }

                    if (borderColor.a > 0.01f && dist > -3.0f)
                    {
                        float borderT = Mathf.Clamp01((dist + 3.0f) / 1.5f);
                        col = Color.Lerp(col, borderColor, borderT * borderColor.a);
                    }

                    col.a *= alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            int b = Mathf.Max(4, radius);
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            PanelCache[key] = sprite;
            return sprite;
        }

        public static Sprite GetGearSprite()
        {
            if (_gearSprite != null) return _gearSprite;
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    // 8 gear teeth
                    float toothWave = Mathf.Cos(angle * 8f);
                    float outerR = 30f + Mathf.Clamp(toothWave * 6.5f, -3.5f, 6.5f);
                    float innerHoleR = 11.5f;

                    float outerA = Mathf.Clamp01((outerR - dist) * 0.8f + 0.5f);
                    float innerA = Mathf.Clamp01((dist - innerHoleR) * 0.8f + 0.5f);
                    float a = outerA * innerA;

                    tex.SetPixel(x, y, new Color(0.08f, 0.22f, 0.05f, a));
                }
            }
            tex.Apply();
            _gearSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _gearSprite;
        }

        public static Sprite GetLabBackgroundSprite()
        {
            if (_labBgSprite != null) return _labBgSprite;
            const int w = 512;
            const int h = 288;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color bgBase = new Color(0.055f, 0.055f, 0.149f, 1f); // #0E0E26
            Color blobCol = new Color(0.095f, 0.102f, 0.259f, 1f); // #181A42

            Vector3[] blobs =
            {
                new Vector3(0.14f, 0.78f, 0.26f),
                new Vector3(0.84f, 0.80f, 0.28f),
                new Vector3(0.58f, 0.18f, 0.32f),
                new Vector3(0.12f, 0.15f, 0.20f)
            };

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    Color col = bgBase;

                    for (int i = 0; i < blobs.Length; i++)
                    {
                        float d = Vector2.Distance(new Vector2(nx * 1.77f, ny), new Vector2(blobs[i].x * 1.77f, blobs[i].y));
                        if (d < blobs[i].z)
                        {
                            float t = Mathf.SmoothStep(0f, 1f, 1f - (d / blobs[i].z) * 0.25f);
                            col = Color.Lerp(col, blobCol, t * 0.75f);
                            break;
                        }
                    }
                    tex.SetPixel(x, y, col);
                }
            }

            // Draw subtle chemistry hexagon rings
            DrawHexagon(tex, 130, 82, 34, new Color(1f, 1f, 1f, 0.035f));
            DrawHexagon(tex, 188, 114, 34, new Color(1f, 1f, 1f, 0.035f));
            DrawHexagon(tex, 368, 210, 38, new Color(1f, 1f, 1f, 0.035f));
            DrawHexagon(tex, 428, 174, 32, new Color(1f, 1f, 1f, 0.03f));

            tex.Apply();
            _labBgSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 28.8f);
            return _labBgSprite;
        }

        private static void DrawHexagon(Texture2D tex, int cx, int cy, int radius, Color col)
        {
            Vector2[] pts = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius);
            }
            for (int i = 0; i < 6; i++)
            {
                DrawLine(tex, pts[i], pts[(i + 1) % 6], col);
            }
        }

        private static void DrawLine(Texture2D tex, Vector2 a, Vector2 b, Color col)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                int px = Mathf.RoundToInt(p.x);
                int py = Mathf.RoundToInt(p.y);
                for (int oy = -1; oy <= 1; oy++)
                {
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        int tx = px + ox;
                        int ty = py + oy;
                        if (tx >= 0 && tx < tex.width && ty >= 0 && ty < tex.height)
                        {
                            Color existing = tex.GetPixel(tx, ty);
                            tex.SetPixel(tx, ty, BlendOver(existing, col));
                        }
                    }
                }
            }
        }

        public static Sprite GetSpotlightOverlaySprite()
        {
            if (_spotlightSprite != null) return _spotlightSprite;
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float c = (size - 1) * 0.5f;
            float innerR = size * 0.022f;
            float outerR = size * 0.042f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.SmoothStep(0f, 1.0f, Mathf.InverseLerp(innerR, outerR, d));
                    tex.SetPixel(x, y, new Color(0.01f, 0.01f, 0.03f, a));
                }
            }
            tex.Apply();
            _spotlightSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _spotlightSprite;
        }

        public static Sprite GetFreezeTimerBarSprite()
        {
            if (_freezeTimerBarSprite != null) return _freezeTimerBarSprite;
            _freezeTimerBarSprite = LoadResourceSprite("Boosters/vfx_freeze_timer_bar_v2", new Vector4(64f, 44f, 64f, 44f));
            return _freezeTimerBarSprite;
        }

        public static Sprite GetFreezeVignetteSprite()
        {
            if (_freezeVignetteSprite != null) return _freezeVignetteSprite;
            _freezeVignetteSprite = LoadResourceSprite("Boosters/vfx_freeze_screen_vignette", Vector4.zero);
            return _freezeVignetteSprite;
        }

        private static Sprite LoadResourceSprite(string resourcePath, Vector4 border)
        {
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null) return sp;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            }
            return null;
        }

        public static Sprite GetBoosterIconSprite(BoosterType type)
        {
            if (BoosterIconCache.TryGetValue(type, out Sprite cached) && cached != null) return cached;

            string resPath = type == BoosterType.ExtraTube ? "Boosters/booster_add_tube"
                : type == BoosterType.FreezeTime ? "Boosters/booster_freeze_time"
                : "Boosters/booster_hint";

            Sprite loaded = LoadResourceSprite(resPath, Vector4.zero);
            if (loaded != null)
            {
                BoosterIconCache[type] = loaded;
                return loaded;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) - 0.5f;
                    Color col = Color.clear;

                    if (type == BoosterType.ExtraTube)
                    {
                        // Mini glossy test tube + green '+' badge
                        float tubeD = SdRoundBox(nx + 0.08f, ny + 0.03f, 0.14f, 0.34f, 0.13f);
                        float rimD = SdRoundBox(nx + 0.08f, ny - 0.32f, 0.18f, 0.035f, 0.025f);
                        float insideA = Mathf.Clamp01(-tubeD * 140f + 0.5f);
                        float wallBand = Mathf.Clamp01(1f - Mathf.Abs(tubeD - 0.015f) / 0.025f);
                        float rimA = Mathf.Clamp01(-rimD * 140f + 0.5f);

                        if (insideA > 0.01f)
                        {
                            Color baseGlass = new Color(0.18f, 0.24f, 0.45f, insideA * 0.55f);
                            if (ny < 0.10f)
                            {
                                baseGlass = BlendOver(baseGlass, new Color(0.09f, 0.85f, 0.84f, insideA));
                            }
                            col = baseGlass;
                        }
                        if (wallBand > 0.01f) col = BlendOver(col, new Color(0.95f, 0.98f, 1f, wallBand));
                        if (rimA > 0.01f) col = BlendOver(col, new Color(0.92f, 0.96f, 1f, rimA));

                        // Green '+' badge top-right
                        float px = nx - 0.20f;
                        float py = ny - 0.16f;
                        float badgeD = Vector2.Distance(new Vector2(px, py), Vector2.zero) - 0.16f;
                        float badgeA = Mathf.Clamp01(-badgeD * 140f + 0.5f);
                        if (badgeA > 0.01f)
                        {
                            bool inPlus = (Mathf.Abs(px) < 0.035f && Mathf.Abs(py) < 0.10f) || (Mathf.Abs(py) < 0.035f && Mathf.Abs(px) < 0.10f);
                            Color bCol = inPlus ? Color.white : new Color(0.15f, 0.86f, 0.24f, 1f);
                            bCol.a = badgeA;
                            col = BlendOver(col, bCol);
                        }
                    }
                    else if (type == BoosterType.FreezeTime)
                    {
                        // Icy-cyan 6-pointed snowflake crystal
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float ang = Mathf.Atan2(ny, nx);
                        float spoke = Mathf.Abs(Mathf.Sin(ang * 3f));
                        float arm = Mathf.Clamp01((0.055f - spoke * r) * 110f) * Mathf.Clamp01((0.40f - r) * 80f);
                        float branch = Mathf.Clamp01((0.04f - Mathf.Abs(r - 0.24f)) * 90f) * Mathf.Clamp01((0.25f - Mathf.Abs(Mathf.Cos(ang * 3f))) * 6f);
                        float core = Mathf.Clamp01((0.12f - r) * 100f);
                        float a = Mathf.Clamp01(Mathf.Max(arm, Mathf.Max(branch, core)));
                        if (a > 0.01f)
                        {
                            Color ice = Color.Lerp(new Color(0.15f, 0.88f, 1f, 1f), Color.white, core * 0.75f);
                            ice.a = a;
                            col = ice;
                        }
                    }
                    else if (type == BoosterType.Hint)
                    {
                        // Glowing golden lightbulb
                        float bulbD = Vector2.Distance(new Vector2(nx, ny - 0.09f), Vector2.zero) - 0.23f;
                        float neckD = SdRoundBox(nx, ny + 0.14f, 0.11f, 0.09f, 0.03f);
                        float baseD = SdRoundBox(nx, ny + 0.28f, 0.10f, 0.07f, 0.03f);
                        float glassD = SmoothMin(bulbD, neckD, 0.04f);

                        float glassA = Mathf.Clamp01(-glassD * 140f + 0.5f);
                        float baseA = Mathf.Clamp01(-baseD * 140f + 0.5f);

                        if (glassA > 0.01f)
                        {
                            float centerGlow = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny - 0.09f), Vector2.zero) / 0.23f);
                            Color bCol = Color.Lerp(new Color(1f, 0.78f, 0.12f, 1f), new Color(1f, 0.98f, 0.75f, 1f), centerGlow * 0.85f);
                            bCol.a = glassA;
                            col = bCol;
                        }
                        if (baseA > 0.01f)
                        {
                            col = BlendOver(col, new Color(0.35f, 0.40f, 0.54f, baseA));
                        }
                    }

                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            BoosterIconCache[type] = sp;
            return sp;
        }

        public static Sprite GetCoinSprite()
        {
            if (_coinSprite != null) return _coinSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float outerA = Mathf.Clamp01((29f - d) * 0.9f + 0.5f);
                    if (outerA <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    Color col = d > 23f
                        ? new Color(0.95f, 0.65f, 0.08f, 1f)
                        : new Color(1.00f, 0.86f, 0.22f, 1f);
                    if (d < 16f && Mathf.Abs(x - c) < 4f && Mathf.Abs(y - c) < 12f)
                    {
                        col = new Color(1f, 0.96f, 0.72f, 1f);
                    }
                    col.a *= outerA;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            _coinSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _coinSprite;
        }

        public static Sprite GetArrowSprite(bool right)
        {
            if (right && _arrowRightSprite != null) return _arrowRightSprite;
            if (!right && _arrowLeftSprite != null) return _arrowLeftSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) - 0.5f;
                    float ny = (y / (float)(size - 1)) - 0.5f;
                    if (!right) nx = -nx;

                    // Bold right arrow: shaft + triangle head
                    bool inShaft = nx >= -0.28f && nx <= 0.08f && Mathf.Abs(ny) <= 0.11f;
                    bool inHead = nx >= 0.02f && nx <= 0.30f && Mathf.Abs(ny) <= (0.30f - nx) * 0.95f;
                    float a = (inShaft || inHead) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(0.06f, 0.22f, 0.04f, a));
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            if (right) _arrowRightSprite = sp;
            else _arrowLeftSprite = sp;
            return sp;
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.0001f) return Color.clear;
            float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a;
            float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a;
            float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a;
            return new Color(r, g, b, a);
        }
    }
}
