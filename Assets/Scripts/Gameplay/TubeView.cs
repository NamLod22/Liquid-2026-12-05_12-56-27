using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.Gameplay
{
    /// <summary>
    /// Visual representation of a single liquid container with isolated SpriteMask via SortingGroup.
    /// </summary>
    public class TubeView : MonoBehaviour
    {
        public int Index { get; private set; }
        public TubeState State { get; private set; }
        public TubeStyleType Style { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public float BaseScale { get; private set; } = 1f;

        private SortingGroup _sortingGroup;
        private SpriteRenderer _backGlass;
        private SpriteMask _mask;
        private SpriteRenderer[] _layers = new SpriteRenderer[TubeState.MaxCapacity];
        private SpriteRenderer _meniscus;
        private SpriteRenderer _frontGlass;
        private SpriteRenderer _selectionGlow;
        private BoxCollider2D _collider;

        private Coroutine _selectCoroutine;
        private Coroutine _shakeCoroutine;
        private bool _isBlindDye;

        // World dimensions of the 256x384 sprite at PPU 128 => 2.0 x 3.0 units
        private const float SpriteWorldWidth = 2.0f;
        private const float SpriteWorldHeight = 3.0f;

        public void Initialize(int index, TubeState state, TubeStyleType style, Vector3 homePos, float scale)
        {
            Index = index;
            State = state;
            HomePosition = homePos;
            BaseScale = scale;

            transform.position = homePos;
            transform.localScale = Vector3.one * scale;
            transform.rotation = Quaternion.identity;

            EnsureComponents();
            ApplyStyle(style);
            RefreshLiquidVisuals();
        }

        private void EnsureComponents()
        {
            if (_sortingGroup != null) return;

            _sortingGroup = gameObject.AddComponent<SortingGroup>();
            _sortingGroup.sortingOrder = 0;

            _collider = gameObject.AddComponent<BoxCollider2D>();
            _collider.size = new Vector2(1.9f, 2.95f);

            // Selection glow behind tube
            var glowGo = new GameObject("SelectionGlow");
            glowGo.transform.SetParent(transform, false);
            _selectionGlow = glowGo.AddComponent<SpriteRenderer>();
            _selectionGlow.sprite = ProceduralSpriteFactory.GetCircleSprite();
            _selectionGlow.color = new Color(0.25f, 0.92f, 0.95f, 0.0f);
            _selectionGlow.sortingOrder = -1;
            glowGo.transform.localScale = new Vector3(2.4f, 3.3f, 1f);

            // Back glass
            var backGo = new GameObject("BackGlass");
            backGo.transform.SetParent(transform, false);
            _backGlass = backGo.AddComponent<SpriteRenderer>();
            _backGlass.sortingOrder = 0;

            // SpriteMask (isolated by SortingGroup)
            var maskGo = new GameObject("LiquidMask");
            maskGo.transform.SetParent(transform, false);
            _mask = maskGo.AddComponent<SpriteMask>();
            _mask.isCustomRangeActive = true;
            _mask.backSortingOrder = 1;
            _mask.frontSortingOrder = 4;

            Sprite white = ProceduralSpriteFactory.GetWhiteSprite();

            // 4 liquid layers (bottom-to-top)
            for (int i = 0; i < TubeState.MaxCapacity; i++)
            {
                var layerGo = new GameObject($"LiquidLayer_{i}");
                layerGo.transform.SetParent(transform, false);
                var sr = layerGo.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                sr.sortingOrder = 2;
                sr.enabled = false;
                _layers[i] = sr;
            }

            // Meniscus highlight on top surface
            var menGo = new GameObject("Meniscus");
            menGo.transform.SetParent(transform, false);
            _meniscus = menGo.AddComponent<SpriteRenderer>();
            _meniscus.sprite = white;
            _meniscus.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _meniscus.sortingOrder = 3;
            _meniscus.enabled = false;

            // Front glass (outline + rim + glossy reflection)
            var frontGo = new GameObject("FrontGlass");
            frontGo.transform.SetParent(transform, false);
            _frontGlass = frontGo.AddComponent<SpriteRenderer>();
            _frontGlass.sortingOrder = 5;
        }

        public void ApplyStyle(TubeStyleType style)
        {
            Style = style;
            TubeVisualSet visuals = ProceduralSpriteFactory.GetTubeVisuals(style);
            _backGlass.sprite = visuals.BackGlass;
            _mask.sprite = visuals.Mask;
            _frontGlass.sprite = visuals.FrontGlass;
            RefreshLiquidVisuals();
        }

        public void SetHomePosition(Vector3 newHome, float newScale)
        {
            HomePosition = newHome;
            BaseScale = newScale;
            transform.localScale = Vector3.one * newScale;
        }

        public void SetBlindDye(bool active)
        {
            _isBlindDye = active;
            RefreshLiquidVisuals(1f);
        }

        public void RefreshLiquidVisuals(float topLayerFillFraction = 1f)
        {
            if (State == null) return;

            TubeStyleInfo info = TubeStyleInfo.GetInfo(Style);
            float bottomY = info.LiquidBottomNorm * SpriteWorldHeight;
            float topY = info.LiquidTopNorm * SpriteWorldHeight;
            float totalHeight = topY - bottomY;
            float unitHeight = totalHeight / TubeState.MaxCapacity;

            int count = State.Count;
            for (int i = 0; i < TubeState.MaxCapacity; i++)
            {
                SpriteRenderer sr = _layers[i];
                if (i < count)
                {
                    float frac = (i == count - 1) ? Mathf.Clamp01(topLayerFillFraction) : 1f;
                    if (frac <= 0.005f)
                    {
                        sr.enabled = false;
                        continue;
                    }

                    sr.enabled = true;
                    float h = unitHeight * frac;
                    // Slight overlap (+0.015f) eliminates hairline seams between same-color layers
                    float drawH = h + 0.015f;
                    float centerY = bottomY + i * unitHeight + h * 0.5f;

                    Color layerColor = (_isBlindDye && i < count - 1)
                        ? new Color(0.29f, 0.31f, 0.42f, 1f)
                        : LiquidColorPalette.GetColor(State.Colors[i]);
                    sr.color = layerColor;
                    sr.transform.localPosition = new Vector3(0f, centerY, 0f);
                    sr.transform.localScale = new Vector3(SpriteWorldWidth * 1.15f, drawH, 1f);
                }
                else
                {
                    sr.enabled = false;
                }
            }

            // Meniscus highlight at top of topmost liquid
            if (count > 0 && topLayerFillFraction > 0.05f)
            {
                int topIdx = count - 1;
                float topFrac = Mathf.Clamp01(topLayerFillFraction);
                float surfaceY = bottomY + (topIdx + topFrac) * unitHeight;
                _meniscus.enabled = true;
                _meniscus.color = LiquidColorPalette.GetMeniscusHighlight(State.Colors[topIdx]);
                _meniscus.transform.localPosition = new Vector3(0f, surfaceY - 0.02f, 0f);
                _meniscus.transform.localScale = new Vector3(SpriteWorldWidth * 1.15f, 0.04f, 1f);
            }
            else
            {
                _meniscus.enabled = false;
            }
        }

        public Vector3 GetTopSurfaceWorldPos()
        {
            TubeStyleInfo info = TubeStyleInfo.GetInfo(Style);
            float bottomY = info.LiquidBottomNorm * SpriteWorldHeight;
            float topY = info.LiquidTopNorm * SpriteWorldHeight;
            float unitHeight = (topY - bottomY) / TubeState.MaxCapacity;
            float localY = bottomY + State.Count * unitHeight;
            return transform.TransformPoint(new Vector3(0f, localY, 0f));
        }

        public Vector3 GetRimWorldPos(float tiltDirSign)
        {
            TubeStyleInfo info = TubeStyleInfo.GetInfo(Style);
            Vector3 localRim = new Vector3(info.PourLipOffsetX * SpriteWorldWidth * tiltDirSign, info.PourLipOffsetY * SpriteWorldHeight, 0f);
            return transform.TransformPoint(localRim);
        }

        public void SetSortingOrder(int order)
        {
            if (_sortingGroup != null)
            {
                _sortingGroup.sortingOrder = order;
            }
        }

        public void SetSelected(bool selected)
        {
            if (_selectCoroutine != null) StopCoroutine(_selectCoroutine);
            _selectCoroutine = StartCoroutine(AnimateSelection(selected));
        }

        private IEnumerator AnimateSelection(bool selected)
        {
            Vector3 startPos = transform.position;
            Vector3 targetPos = selected ? HomePosition + new Vector3(0f, 0.32f * BaseScale, 0f) : HomePosition;
            float startGlow = _selectionGlow.color.a;
            float targetGlow = selected ? 0.28f : 0f;

            float duration = 0.12f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / duration);
                transform.position = Vector3.Lerp(startPos, targetPos, u);
                Color gc = _selectionGlow.color;
                gc.a = Mathf.Lerp(startGlow, targetGlow, u);
                _selectionGlow.color = gc;
                yield return null;
            }
            transform.position = targetPos;
            Color finalGc = _selectionGlow.color;
            finalGc.a = targetGlow;
            _selectionGlow.color = finalGc;
        }

        public void PlayShake()
        {
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            float duration = 0.22f;
            float t = 0f;
            Vector3 origin = transform.position;
            while (t < duration)
            {
                t += Time.deltaTime;
                float decay = 1f - (t / duration);
                float offsetX = Mathf.Sin(t * 55f) * 0.09f * BaseScale * decay;
                transform.position = origin + new Vector3(offsetX, 0f, 0f);
                yield return null;
            }
            transform.position = HomePosition;
        }

        public void PlayCompleteCelebration()
        {
            StartCoroutine(CompleteRoutine());
        }

        public void PlayGoldenHighlight(float duration)
        {
            StartCoroutine(GoldenHighlightRoutine(duration));
        }

        private IEnumerator GoldenHighlightRoutine(float duration)
        {
            Color origGlow = _selectionGlow.color;
            Color gold = new Color(1f, 0.83f, 0.23f, 0.55f);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = t / duration;
                float punch = Mathf.Sin(Mathf.Min(1f, u * 2.2f) * Mathf.PI) * 0.08f;
                transform.localScale = Vector3.one * (BaseScale * (1f + punch));
                _selectionGlow.color = Color.Lerp(gold, new Color(gold.r, gold.g, gold.b, 0f), u * u);
                yield return null;
            }
            transform.localScale = Vector3.one * BaseScale;
            _selectionGlow.color = new Color(0.25f, 0.92f, 0.95f, 0f);
        }

        public void PlayGoldenBurst()
        {
            Sprite circle = ProceduralSpriteFactory.GetCircleSprite();
            for (int i = 0; i < 6; i++)
            {
                var sparkGo = new GameObject("HintStar");
                sparkGo.transform.position = transform.position + new Vector3(Random.Range(-0.45f, 0.45f) * BaseScale, 1.15f * BaseScale, 0f);
                var sr = sparkGo.AddComponent<SpriteRenderer>();
                sr.sprite = circle;
                sr.color = new Color(1f, 0.88f, 0.28f, 1f);
                sr.sortingOrder = 65;
                float s = Random.Range(0.14f, 0.26f) * BaseScale;
                sparkGo.transform.localScale = Vector3.one * s;
                StartCoroutine(FloatSparkle(sparkGo.transform, sr));
            }
        }

        private IEnumerator CompleteRoutine()
        {
            // Spawn 6 celebratory sparkle dots rising from the tube rim
            Sprite circle = ProceduralSpriteFactory.GetCircleSprite();
            Color col = State.Count > 0 ? LiquidColorPalette.GetColor(State.Colors[0]) : Color.white;

            for (int i = 0; i < 6; i++)
            {
                var sparkGo = new GameObject("Sparkle");
                sparkGo.transform.position = transform.position + new Vector3(Random.Range(-0.4f, 0.4f) * BaseScale, 0.9f * BaseScale, 0f);
                var sr = sparkGo.AddComponent<SpriteRenderer>();
                sr.sprite = circle;
                sr.color = Color.Lerp(col, Color.white, 0.45f);
                sr.sortingOrder = 60;
                float s = Random.Range(0.12f, 0.22f) * BaseScale;
                sparkGo.transform.localScale = Vector3.one * s;
                StartCoroutine(FloatSparkle(sparkGo.transform, sr));
            }

            // Gentle pop scale
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                float p = Mathf.Sin((t / 0.2f) * Mathf.PI);
                transform.localScale = Vector3.one * (BaseScale * (1f + p * 0.09f));
                yield return null;
            }
            transform.localScale = Vector3.one * BaseScale;
        }

        private IEnumerator FloatSparkle(Transform tr, SpriteRenderer sr)
        {
            Vector3 vel = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(1.2f, 2.2f), 0f);
            float t = 0f;
            float dur = 0.55f;
            Color c = sr.color;
            while (t < dur)
            {
                t += Time.deltaTime;
                tr.position += vel * Time.deltaTime;
                c.a = 1f - (t / dur);
                sr.color = c;
                yield return null;
            }
            Destroy(tr.gameObject);
        }
    }
}
