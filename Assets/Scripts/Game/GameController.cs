using System.Collections;
using System.Collections.Generic;
using Game2048.Controls;
using Game2048.Core;
using Game2048.View;
using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 把规则、表现、输入、声音与计时粘在一起。
    /// 负责移动动画时序、分数与计时维护、多步撤销、暂停与设置面板。
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        const float MoveDuration = 0.085f;
        const int UndoLimit = 5;

        GameBoard _board;
        BoardView _view;
        HudView _hud;
        OverlayView _overlay;
        SettingsPanel _settings;
        BackgroundView _background;
        AudioManager _audio;
        SwipeDetector _input;

        readonly List<UndoSnapshot> _undo = new List<UndoSnapshot>();

        bool _initialized;
        bool _inGame;
        bool _pendingIntro;
        bool _busy;

        /// <summary>请求返回合集首页。</summary>
        public event System.Action BackToHome;
        bool _winAcknowledged;
        bool _paused;
        bool _gameOver;
        bool _ready;
        float _elapsed;

        public void Initialize(GameBoard board, BoardView view, HudView hud, OverlayView overlay,
            SettingsPanel settings, BackgroundView background, AudioManager audio, SwipeDetector input)
        {
            _board = board;
            _view = view;
            _hud = hud;
            _overlay = overlay;
            _settings = settings;
            _background = background;
            _audio = audio;
            _input = input;

            _hud.NewGameClicked += NewGame;
            _hud.PauseClicked += TogglePause;
            _hud.SettingsClicked += OpenSettings;

            _settings.SfxToggled += ToggleSfx;
            _settings.MusicToggled += ToggleMusic;
            _settings.Closed += OnSettingsClosed;

            _input.Swiped += OnSwipe;
            _input.UndoRequested += Undo;
            _input.RestartRequested += NewGame;
            _input.PauseRequested += GoBack;

            _initialized = true;
        }

        void Start()
        {
            // 场景里可能残留旧版本留下的空组件，它们没走过 Initialize，直接移除
            if (!_initialized)
            {
                enabled = false;
                Destroy(this);
                return;
            }

            _ready = true;
            _background.SetFollowProgress(SaveSystem.BackgroundRotate);
            LoadOrNew();
        }

        void OnDestroy()
        {
            if (_hud != null)
            {
                _hud.NewGameClicked -= NewGame;
                _hud.PauseClicked -= TogglePause;
                _hud.SettingsClicked -= OpenSettings;
            }
            if (_settings != null)
            {
                _settings.SfxToggled -= ToggleSfx;
                _settings.MusicToggled -= ToggleMusic;
                _settings.Closed -= OnSettingsClosed;
            }
            if (_input != null)
            {
                _input.Swiped -= OnSwipe;
                _input.UndoRequested -= Undo;
                _input.RestartRequested -= NewGame;
                _input.PauseRequested -= GoBack;
            }
        }

        /// <summary>切到后台（安卓按下 Home、收到来电等）时立刻落盘，防止进程被回收丢进度。</summary>
        /// <summary>从首页进入 2048 关卡。</summary>
        public void EnterGame()
        {
            _inGame = true;
            if (_input != null) _input.InputLocked = false;
            if (_hud != null) _hud.SetPaused(false);
            if (_overlay != null) _overlay.Hide();
            RefreshHud(false);

            if (_pendingIntro)
            {
                _pendingIntro = false;
                _view.AnimateIn();
            }

            if (_gameOver)
            {
                ShowGameOver();
            }
        }

        /// <summary>退回复合集首页：停表并保存。</summary>
        public void ExitToHome()
        {
            _inGame = false;
            if (_input != null) _input.InputLocked = true;
            if (_overlay != null) _overlay.Hide();

            // 还没读档（Start 未执行）或编辑器预览时不要保存，否则会把进度覆盖成空盘
            if (_initialized && _ready) Save();
        }

        /// <summary>框架层的返回：优先关弹窗/设置，否则回到首页。</summary>
        public void GoBack()
        {
            if (_overlay.IsVisible && _overlay.IsPausedPanel)
            {
                Resume();
                return;
            }
            if (_settings.IsVisible)
            {
                _settings.Hide();
                return;
            }
            if (BackToHome != null) BackToHome();
        }

        void OnApplicationPause(bool paused)
        {
            if (!_initialized || !paused) return;
            Save();
        }

        /// <summary>退出应用时再存一次，作为最后保险。</summary>
        void OnApplicationQuit()
        {
            if (!_initialized) return;
            Save();
        }

        void Update()
        {
            if (!_initialized || !Application.isPlaying || !_inGame) return;
            if (!_ready || _paused || _gameOver) return;
            if (_overlay.IsVisible) return;
            if (_settings.IsVisible) return;

            _elapsed += Time.unscaledDeltaTime;
            _hud.SetTime(_elapsed);
        }

        // ------------------------------------------------------------------ 局面

        void LoadOrNew()
        {
            var state = SaveSystem.Load();

            if (state != null
                && state.values != null
                && state.values.Length == GameBoard.Size * GameBoard.Size
                && HasAnyTile(state.values))
            {
                _board.LoadValues(state.values, state.score);
                _winAcknowledged = state.winAcknowledged;
                _elapsed = state.elapsed;

                _undo.Clear();
                if (state.undo != null)
                {
                    for (int i = 0; i < state.undo.Length; i++)
                    {
                        var snap = state.undo[i];
                        if (snap == null || snap.values == null) continue;
                        if (snap.values.Length != GameBoard.Size * GameBoard.Size) continue;
                        _undo.Add(snap);
                    }
                }

                _view.SyncAll(_board);
                _hud.SetTime(_elapsed);
                RefreshHud(false);

                if (!_board.CanMove())
                {
                    ShowGameOver();
                }
                return;
            }

            NewGame();
        }

        static bool HasAnyTile(int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] > 0) return true;
            }
            return false;
        }

        public void NewGame()
        {
            if (!_ready) return;

            _board.Reset();
            _board.SpawnRandom();
            _board.SpawnRandom();

            _winAcknowledged = false;
            _paused = false;
            _gameOver = false;
            _busy = false;
            _elapsed = 0f;
            _undo.Clear();

            _overlay.Hide();
            _input.InputLocked = false;
            _hud.SetPaused(false);

            _view.SyncAll(_board);
            _hud.SetTime(0f);
            RefreshHud(false);
            Save();

            if (_inGame) _view.AnimateIn();
            else _pendingIntro = true;
        }

        public void Undo()
        {
            if (!_ready || _busy) return;
            if (_overlay.IsVisible || _settings.IsVisible) return;
            if (_undo.Count == 0) return;

            var snapshot = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);

            _board.LoadValues(snapshot.values, snapshot.score);
            _elapsed = snapshot.elapsed;
            _gameOver = false;

            _overlay.Hide();
            _input.InputLocked = false;

            _view.SyncAll(_board);
            _hud.SetTime(_elapsed);
            RefreshHud(false);
            Save();
        }

        // ------------------------------------------------------------------ 移动

        void OnSwipe(Direction direction)
        {
            if (!_inGame) return;
            if (!_ready || _busy || _paused || _gameOver) return;
            if (_overlay.IsVisible || _settings.IsVisible) return;

            var before = _board.SnapshotValues();
            int beforeScore = _board.Score;
            float beforeTime = _elapsed;

            var result = _board.Move(direction);

            if (!result.Changed)
            {
                _view.PlayRejected(direction);
                _audio.PlaySlide();
                return;
            }

            _undo.Add(new UndoSnapshot { values = before, score = beforeScore, elapsed = beforeTime });
            while (_undo.Count > UndoLimit) _undo.RemoveAt(0);

            StartCoroutine(AnimateMove(result));
        }

        IEnumerator AnimateMove(MoveResult result)
        {
            _busy = true;

            _view.PlayMotions(result, MoveDuration);
            yield return new WaitForSeconds(MoveDuration);

            _view.CommitMove(_board, result);

            if (result.MergedAny) _audio.PlayMerge();
            else _audio.PlaySlide();

            if (result.Spawned != null) _audio.PlaySpawn();

            RefreshHud(result.ScoreGained > 0);

            _busy = false;

            if (result.ReachedWinValue && !_winAcknowledged)
            {
                _winAcknowledged = true;
                ShowWin();
                yield break;
            }

            if (!_board.CanMove())
            {
                ShowGameOver();
                yield break;
            }

            Save();
        }

        // ------------------------------------------------------------------ 面板

        void TogglePause()
        {
            if (!_ready) return;
            if (_settings.IsVisible) return;

            if (_paused)
            {
                Resume();
            }
            else if (!_overlay.IsVisible)
            {
                Pause();
            }
        }

        void Pause()
        {
            if (_gameOver) return;

            _paused = true;
            _input.InputLocked = true;
            _hud.SetPaused(true);
            _overlay.ShowPaused(_board.Score, Resume, NewGame);
        }

        void Resume()
        {
            _paused = false;
            _input.InputLocked = false;
            _hud.SetPaused(false);
            _overlay.Hide();
        }

        void OpenSettings()
        {
            if (!_ready) return;

            _input.InputLocked = true;
            _settings.SetStates(_audio.SfxEnabled, _audio.MusicEnabled);
            _settings.Show();
        }

        void OnSettingsClosed()
        {
            if (_paused) return;
            if (_overlay.IsVisible) return;
            _input.InputLocked = false;
        }

        void ToggleSfx()
        {
            _audio.SetSfxEnabled(!_audio.SfxEnabled);
            _settings.SetStates(_audio.SfxEnabled, _audio.MusicEnabled);
        }

        void ToggleMusic()
        {
            _audio.SetMusicEnabled(!_audio.MusicEnabled);
            _settings.SetStates(_audio.SfxEnabled, _audio.MusicEnabled);
        }

        // ------------------------------------------------------------------ 结束

        void ShowWin()
        {
            _input.InputLocked = true;
            _overlay.ShowWin(_board.Score, OnKeepPlaying, NewGame);
            _audio.PlayWin();
            Save();
        }

        void ShowGameOver()
        {
            _gameOver = true;
            _input.InputLocked = true;
            _overlay.ShowGameOver(_board.Score, NewGame);
            _audio.PlayOver();
            Save();
        }

        void OnKeepPlaying()
        {
            _input.InputLocked = false;
            Save();
        }

        // ------------------------------------------------------------------ 其它

        void RefreshHud(bool animate)
        {
            int best = SaveSystem.BestScore;
            if (_board.Score > best)
            {
                best = _board.Score;
                SaveSystem.BestScore = best;
            }

            _hud.SetScore(_board.Score, best, animate);
            _hud.SetUndoAvailable(_undo.Count > 0);
            _background.OnProgress(_board.MaxTile);
        }

        void Save()
        {
            // 退出 Play 时场景对象已被销毁，这时 _board 可能为 null，直接跳过保存
            if (_board == null) return;

            var state = new GameState
            {
                values = _board.SnapshotValues(),
                score = _board.Score,
                elapsed = _elapsed,
                winAcknowledged = _winAcknowledged,
                undo = _undo.ToArray()
            };
            SaveSystem.Save(state);
        }
    }
}
