using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.Gameplay
{
    /// <summary>
    /// Manages the 2D board layout, pointer selection, pour animations, undo stack, and win detection.
    /// </summary>
    public class BoardController : MonoBehaviour
    {
        public static BoardController Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        private readonly List<TubeView> _tubes = new List<TubeView>();
        private readonly Stack<MoveRecord> _undoStack = new Stack<MoveRecord>();

        private TubeView _selectedTube;
        private bool _isPouring;
        private SpriteRenderer _pourStream;
        private int _extraTubesAdded;

        public bool CanUndo => _undoStack.Count > 0 && !_isPouring;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            var streamGo = new GameObject("PourStream");
            streamGo.transform.SetParent(transform, false);
            _pourStream = streamGo.AddComponent<SpriteRenderer>();
            _pourStream.sprite = ProceduralSpriteFactory.GetWhiteSprite();
            _pourStream.sortingOrder = 45;
            _pourStream.enabled = false;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                SubscribeToGameManager();
            }
        }

        private void Start()
        {
            SubscribeToGameManager();
        }

        private bool _subscribed;
        private void SubscribeToGameManager()
        {
            if (_subscribed || GameManager.Instance == null) return;
            _subscribed = true;
            GameManager.Instance.OnLevelStarted += HandleLevelStarted;
            GameManager.Instance.OnTubeStyleChanged += ApplyTubeStyleToAll;
            GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelStarted -= HandleLevelStarted;
                GameManager.Instance.OnTubeStyleChanged -= ApplyTubeStyleToAll;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            bool showBoard = state == GameState.Playing || state == GameState.Paused || state == GameState.LevelComplete || state == GameState.GameOver || state == GameState.EventGuide;
            foreach (var tube in _tubes)
            {
                if (tube != null) tube.gameObject.SetActive(showBoard);
            }
            if (!showBoard)
            {
                _pourStream.enabled = false;
            }
        }

        private void HandleLevelStarted(LevelConfig config)
        {
            StopAllCoroutines();
            _isPouring = false;
            _selectedTube = null;
            _pourStream.enabled = false;
            _undoStack.Clear();
            _extraTubesAdded = 0;

            BuildBoard(config);
        }

        public void ClearBoard()
        {
            for (int i = 0; i < _tubes.Count; i++)
            {
                if (_tubes[i] != null) Destroy(_tubes[i].gameObject);
            }
            _tubes.Clear();
            _undoStack.Clear();
            _selectedTube = null;
        }

        private void BuildBoard(LevelConfig config)
        {
            ClearBoard();
            if (config == null) return;

            int count = config.InitialTubes.Count;
            TubeStyleType style = GameManager.Instance != null ? GameManager.Instance.SelectedTubeStyle : SaveSystem.SelectedTubeStyle;

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Tube_{i}");
                go.transform.SetParent(transform, false);
                var tv = go.AddComponent<TubeView>();
                tv.Initialize(i, new TubeState(config.InitialTubes[i]), style, Vector3.zero, 1f);
                _tubes.Add(tv);
            }

            RelayoutTubes();
        }

        private void RelayoutTubes()
        {
            int count = _tubes.Count;
            if (count == 0) return;

            // Portrait layout: <=4 -> 1 row, 5..8 -> 2 rows, 9+ -> 3 rows
            int rows = count <= 4 ? 1 : (count <= 8 ? 2 : 3);
            int maxCols = Mathf.CeilToInt(count / (float)rows);

            Camera cam = Camera.main;
            float camHalfH = cam != null ? cam.orthographicSize : 5f;
            float camHalfW = cam != null ? camHalfH * cam.aspect : 2.81f;

            float usableW = camHalfW * 1.80f;
            float usableH = camHalfH * 0.88f;

            float spacingX = Mathf.Min(1.90f, usableW / Mathf.Max(1f, maxCols));
            float scaleByW = (spacingX * 0.80f) / 2.0f;
            float scaleByH = usableH / (rows * 3.15f);
            float scale = Mathf.Clamp(Mathf.Min(scaleByW, scaleByH), 0.36f, 0.74f);

            float rowSpacingY = 3.10f * scale + 0.14f;
            float centerYOffset = 0.82f;

            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                int remainingTubes = count - idx;
                int remainingRows = rows - r;
                int rowLen = Mathf.CeilToInt(remainingTubes / (float)remainingRows);

                float y = centerYOffset + ((rows - 1) * 0.5f - r) * rowSpacingY;
                for (int c = 0; c < rowLen && idx < count; c++)
                {
                    float x = (c - (rowLen - 1) * 0.5f) * spacingX;
                    Vector3 pos = new Vector3(x, y, 0f);
                    _tubes[idx].SetHomePosition(pos, scale);
                    _tubes[idx].transform.position = pos;
                    idx++;
                }
            }
        }

        public bool AddExtraEmptyTube()
        {
            if (_isPouring || _extraTubesAdded >= 2) return false;
            _extraTubesAdded++;

            int newIdx = _tubes.Count;
            TubeStyleType style = GameManager.Instance != null ? GameManager.Instance.SelectedTubeStyle : SaveSystem.SelectedTubeStyle;
            var go = new GameObject($"Tube_{newIdx}");
            go.transform.SetParent(transform, false);
            var tv = go.AddComponent<TubeView>();
            tv.Initialize(newIdx, new TubeState(), style, Vector3.zero, 1f);
            _tubes.Add(tv);

            RelayoutTubes();
            StartCoroutine(SlideInTubeRoutine(tv));
            return true;
        }

        private IEnumerator SlideInTubeRoutine(TubeView tv)
        {
            Vector3 target = tv.HomePosition;
            Vector3 start = target + new Vector3(4.5f, 0f, 0f);
            tv.transform.position = start;
            float t = 0f;
            float dur = 0.28f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / dur);
                tv.transform.position = Vector3.Lerp(start, target, u);
                yield return null;
            }
            tv.transform.position = target;
        }

        public bool TriggerHintMove()
        {
            if (_isPouring) return false;

            TubeView bestFrom = null;
            TubeView bestTo = null;
            int bestScore = int.MinValue;

            for (int i = 0; i < _tubes.Count; i++)
            {
                TubeState src = _tubes[i].State;
                if (src.IsEmpty || src.IsSolved) continue;

                for (int j = 0; j < _tubes.Count; j++)
                {
                    if (i == j) continue;
                    TubeState dst = _tubes[j].State;
                    if (!src.CanProductivelyPourInto(dst)) continue;

                    int moveScore = 0;
                    if (!dst.IsEmpty)
                    {
                        moveScore += 50;
                        if (dst.Count + Mathf.Min(src.TopColorCount, dst.FreeSpace) == TubeState.MaxCapacity && dst.IsUniform)
                            moveScore += 40;
                    }
                    else
                    {
                        moveScore += 10;
                    }
                    if (src.IsUniform && dst.IsEmpty) moveScore -= 100;

                    if (moveScore > bestScore)
                    {
                        bestScore = moveScore;
                        bestFrom = _tubes[i];
                        bestTo = _tubes[j];
                    }
                }
            }

            if (bestFrom != null && bestTo != null)
            {
                if (_selectedTube != null)
                {
                    _selectedTube.SetSelected(false);
                    _selectedTube = null;
                }
                StartCoroutine(HintAutoPourRoutine(bestFrom, bestTo));
                return true;
            }
            return false;
        }

        private IEnumerator HintAutoPourRoutine(TubeView from, TubeView to)
        {
            _isPouring = true;

            // Beat 1 (0.0s -> 0.35s): Anticipation / Eye-guiding Golden Rim + Magic Arc
            from.PlayGoldenHighlight(0.45f);
            to.PlayGoldenHighlight(0.45f);

            Vector3 startPos = from.GetRimWorldPos(to.HomePosition.x >= from.HomePosition.x ? 1f : -1f);
            Vector3 endPos = to.HomePosition + new Vector3(0f, 1.3f * to.BaseScale, 0f);
            Vector3 apex = (startPos + endPos) * 0.5f + new Vector3(0f, 1.35f, 0f);

            Sprite circle = ProceduralSpriteFactory.GetCircleSprite();
            var arcHead = new GameObject("HintArcHead");
            var arcSr = arcHead.AddComponent<SpriteRenderer>();
            arcSr.sprite = circle;
            arcSr.color = new Color(1f, 0.85f, 0.25f, 1f);
            arcSr.sortingOrder = 70;
            arcHead.transform.localScale = Vector3.one * 0.26f;

            float t = 0f;
            float beat1Dur = 0.35f;
            while (t < beat1Dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / beat1Dur);
                // Quadratic Bezier arc
                Vector3 p = (1f - u) * (1f - u) * startPos + 2f * (1f - u) * u * apex + u * u * endPos;
                arcHead.transform.position = p;

                if (Random.value < 0.45f)
                {
                    SpawnGoldenSpark(p, 0.14f);
                }
                yield return null;
            }
            Destroy(arcHead);

            // Beat 2 (0.35s -> 0.95s): Auto-Pour slightly slower with golden ripple at target rim
            yield return StartCoroutine(PourRoutine(from, to, durationScale: 1.18f, isHint: true));

            // Beat 3 (0.95s -> 1.2s): Payoff golden star burst
            to.PlayGoldenBurst();
            AudioManager.Instance?.PlayGoldEarned();
        }

        private void SpawnGoldenSpark(Vector3 pos, float size)
        {
            var go = new GameObject("HintSpark");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetCircleSprite();
            sr.color = new Color(1f, 0.88f, 0.3f, 0.9f);
            sr.sortingOrder = 68;
            go.transform.localScale = Vector3.one * size;
            StartCoroutine(FadeOutAndDestroy(go, sr, 0.25f));
        }

        private IEnumerator FadeOutAndDestroy(GameObject go, SpriteRenderer sr, float dur)
        {
            float t = 0f;
            Color c = sr.color;
            while (t < dur)
            {
                t += Time.deltaTime;
                c.a = 1f - (t / dur);
                sr.color = c;
                yield return null;
            }
            Destroy(go);
        }

        public void SwapTwoRandomTubes()
        {
            if (_tubes.Count < 2 || _isPouring) return;
            int a = Random.Range(0, _tubes.Count);
            int b = Random.Range(0, _tubes.Count);
            if (a == b) b = (a + 1) % _tubes.Count;
            StartCoroutine(SwapRoutine(_tubes[a], _tubes[b]));
        }

        private IEnumerator SwapRoutine(TubeView a, TubeView b)
        {
            Vector3 posA = a.HomePosition;
            Vector3 posB = b.HomePosition;
            a.SetHomePosition(posB, a.BaseScale);
            b.SetHomePosition(posA, b.BaseScale);

            float t = 0f;
            float dur = 0.35f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / dur);
                a.transform.position = Vector3.Lerp(posA, posB, u);
                b.transform.position = Vector3.Lerp(posB, posA, u);
                yield return null;
            }
            a.transform.position = posB;
            b.transform.position = posA;
        }

        public void SetBlindDye(bool active)
        {
            for (int i = 0; i < _tubes.Count; i++)
            {
                if (_tubes[i] != null) _tubes[i].SetBlindDye(active);
            }
        }

        public void ApplyTubeStyleToAll(TubeStyleType style)
        {
            for (int i = 0; i < _tubes.Count; i++)
            {
                if (_tubes[i] != null)
                {
                    _tubes[i].ApplyStyle(style);
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            if (_isPouring) return;

            if (TryGetPointerDown(out Vector2 screenPos))
            {
                // Ignore clicks over UI elements
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                Camera cam = Camera.main;
                if (cam == null) return;

                Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
                Collider2D hit = Physics2D.OverlapPoint(new Vector2(world.x, world.y));
                if (hit != null)
                {
                    TubeView clicked = hit.GetComponent<TubeView>();
                    if (clicked != null)
                    {
                        HandleTubeClicked(clicked);
                    }
                }
                else if (_selectedTube != null)
                {
                    _selectedTube.SetSelected(false);
                    _selectedTube = null;
                    AudioManager.Instance?.PlayDeselect();
                }
            }
        }

        private bool TryGetPointerDown(out Vector2 screenPos)
        {
            Pointer ptr = Pointer.current;
            if (ptr != null && ptr.press.wasPressedThisFrame)
            {
                screenPos = ptr.position.ReadValue();
                return true;
            }

            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }

            screenPos = default;
            return false;
        }

        private void HandleTubeClicked(TubeView clicked)
        {
            if (_selectedTube == null)
            {
                if (clicked.State.IsEmpty)
                {
                    AudioManager.Instance?.PlayInvalid();
                    return;
                }
                _selectedTube = clicked;
                _selectedTube.SetSelected(true);
                AudioManager.Instance?.PlaySelect();
                return;
            }

            if (_selectedTube == clicked)
            {
                _selectedTube.SetSelected(false);
                _selectedTube = null;
                AudioManager.Instance?.PlayDeselect();
                return;
            }

            if (_selectedTube.State.CanPourInto(clicked.State))
            {
                TubeView from = _selectedTube;
                _selectedTube = null;
                StartCoroutine(PourRoutine(from, clicked));
            }
            else
            {
                _selectedTube.SetSelected(false);
                _selectedTube = null;
                clicked.PlayShake();
                AudioManager.Instance?.PlayInvalid();
            }
        }

        private IEnumerator PourRoutine(TubeView from, TubeView to, float durationScale = 1f, bool isHint = false)
        {
            _isPouring = true;
            from.SetSelected(false);
            from.SetSortingOrder(50);

            int colorId = from.State.TopColor;
            int amount = Mathf.Min(from.State.TopColorCount, to.State.FreeSpace);

            // Determine pour direction (tilt toward target)
            float dir = (to.HomePosition.x >= from.HomePosition.x) ? 1f : -1f;
            float tiltAngle = -dir * 52f;
            Vector3 pourAnchor = to.HomePosition + new Vector3(-dir * 1.15f * to.BaseScale, 1.85f * from.BaseScale, 0f);

            Vector3 startPos = from.transform.position;
            Quaternion startRot = from.transform.rotation;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, tiltAngle);

            // 1. Move & tilt
            float moveDur = 0.18f * durationScale;
            float t = 0f;
            while (t < moveDur)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / moveDur);
                from.transform.position = Vector3.Lerp(startPos, pourAnchor, u);
                from.transform.rotation = Quaternion.Slerp(startRot, targetRot, u);
                yield return null;
            }

            // 2. Pour liquid stream & transfer units smoothly
            AudioManager.Instance?.PlayPour();
            _pourStream.enabled = true;
            _pourStream.color = isHint
                ? Color.Lerp(LiquidColorPalette.GetColor(colorId), new Color(1f, 0.86f, 0.3f), 0.35f)
                : LiquidColorPalette.GetColor(colorId);

            // Update logical state now, but animate visual fill smoothly
            from.State.PourInto(to.State);
            _undoStack.Push(new MoveRecord(from.Index, to.Index, colorId, amount));

            float pourDur = 0.28f * durationScale;
            t = 0f;
            while (t < pourDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / pourDur);

                Vector3 lipPos = from.GetRimWorldPos(dir);
                Vector3 targetSurface = to.GetTopSurfaceWorldPos();
                Vector3 mid = (lipPos + targetSurface) * 0.5f;
                float streamLen = Vector3.Distance(lipPos, targetSurface);

                _pourStream.transform.position = mid;
                _pourStream.transform.localScale = new Vector3(0.11f * from.BaseScale, Mathf.Max(0.1f, streamLen), 1f);
                Vector3 delta = targetSurface - lipPos;
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f;
                _pourStream.transform.rotation = Quaternion.Euler(0f, 0f, angle);

                if (isHint && Random.value < 0.35f)
                {
                    SpawnGoldenSpark(to.HomePosition + new Vector3(Random.Range(-0.3f, 0.3f) * to.BaseScale, 1.25f * to.BaseScale, 0f), 0.12f);
                }

                from.RefreshLiquidVisuals(1f - u * 0.15f);
                to.RefreshLiquidVisuals(u);
                yield return null;
            }

            _pourStream.enabled = false;
            from.RefreshLiquidVisuals(1f);
            to.RefreshLiquidVisuals(1f);

            // 3. Return to home
            float retDur = 0.16f * durationScale;
            t = 0f;
            while (t < retDur)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / retDur);
                from.transform.position = Vector3.Lerp(pourAnchor, from.HomePosition, u);
                from.transform.rotation = Quaternion.Slerp(targetRot, Quaternion.identity, u);
                yield return null;
            }

            from.transform.position = from.HomePosition;
            from.transform.rotation = Quaternion.identity;
            from.SetSortingOrder(0);
            _isPouring = false;

            if (!to.State.IsEmpty && to.State.IsSolved)
            {
                to.PlayCompleteCelebration();
                AudioManager.Instance?.PlayTubeComplete();

                if (EventManager.Instance != null && EventManager.Instance.IsGoldenCatalystActive)
                {
                    GameManager.Instance?.AddGold(15);
                    AudioManager.Instance?.PlayGoldEarned();
                }
            }

            CheckWinCondition();
        }

        public void UndoMove()
        {
            if (_isPouring || _undoStack.Count == 0) return;

            if (_selectedTube != null)
            {
                _selectedTube.SetSelected(false);
                _selectedTube = null;
            }

            MoveRecord rec = _undoStack.Pop();
            TubeView from = _tubes[rec.FromIndex];
            TubeView to = _tubes[rec.ToIndex];

            for (int i = 0; i < rec.Amount; i++)
            {
                if (to.State.Colors.Count > 0)
                {
                    to.State.Colors.RemoveAt(to.State.Colors.Count - 1);
                    from.State.Colors.Add(rec.ColorId);
                }
            }

            from.RefreshLiquidVisuals(1f);
            to.RefreshLiquidVisuals(1f);
            AudioManager.Instance?.PlayClick();
        }

        private void CheckWinCondition()
        {
            for (int i = 0; i < _tubes.Count; i++)
            {
                if (!_tubes[i].State.IsSolved)
                {
                    CheckDeadlock();
                    return;
                }
            }

            AudioManager.Instance?.PlayLevelWin();
            GameManager.Instance?.CompleteCurrentLevel();
        }

        private void CheckDeadlock()
        {
            for (int i = 0; i < _tubes.Count; i++)
            {
                TubeState src = _tubes[i].State;
                if (src.IsEmpty) continue;

                for (int j = 0; j < _tubes.Count; j++)
                {
                    if (i == j) continue;
                    if (src.CanProductivelyPourInto(_tubes[j].State))
                    {
                        return;
                    }
                }
            }

            int solvedNonEmpty = 0;
            for (int i = 0; i < _tubes.Count; i++)
            {
                if (!_tubes[i].State.IsEmpty && _tubes[i].State.IsSolved)
                {
                    solvedNonEmpty++;
                }
            }

            GameManager.Instance?.TriggerGameOver("Không còn nước đi hợp lệ!", solvedNonEmpty);
        }
    }
}
