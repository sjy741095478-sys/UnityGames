using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Game2048.View;

namespace Game2048.Game
{
    /// <summary>
    /// 弹球的游戏循环：随机挑战目标、连击奖励、送球机制、最高分与结算面板。
    /// 全部运行时注入，不改动 PinballKit 的场景与脚本。
    /// </summary>
    public sealed class PinballGameLoop : MonoBehaviour
    {
        const string BestKey = "PinballBestScore";
        const float ComboWindow = 3f;

        public static PinballGameLoop Instance;

        int _bestScore;
        int _hits;
        int _comboPeak;
        int _ballsLost;
        float _runSeconds;
        bool _ended;
        bool _endHandled;
        int _targetCombo;

        Text _goalLabel;
        Text _resultTitle;
        Text _resultBody;
        Image _resultPanel;

        List<Goal> _goals = new List<Goal>();

        class Goal
        {
            public string Title;
            public string Done;
            public bool Finished;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            _bestScore = PlayerPrefs.GetInt(BestKey, 0);
            RollGoals();
            CreateGoalPanel();

            // 自己的界面都建好之后再收掉原项目的旧 HUD
            PinballSceneFX.HideLegacyHud();

            StartCoroutine(Tick());
        }

        // ---------------------------------------------------------------- 对外接口

        public static void NotifyHit(int delta)
        {
            if (Instance == null) return;
            Instance.OnScoreDelta(delta);
        }

        public static void SetCombo(int combo)
        {
            if (Instance == null) return;
            if (combo > Instance._comboPeak) Instance._comboPeak = combo;
        }

        public static void NotifyBallLost()
        {
            if (Instance == null) return;
            Instance._ballsLost++;
        }

        // ---------------------------------------------------------------- 目标

        void RollGoals()
        {
            // 目标改成台面上的实体目标（见 PinballTargets），这里不再生成文字目标
            _goals.Clear();
        }

        int _finishedGoals;

        void CheckGoals()
        {
            foreach (var g in _goals)
            {
                if (g.Finished) continue;

                bool ok = false;
                if (g.Title.Contains("15")) ok = _hits >= 15;
                else if (g.Title.Contains("x5")) ok = _comboPeak >= 5;
                else if (g.Title.Contains("4000")) ok = _lastScore >= 4000;
                else if (g.Title.Contains("45")) ok = _runSeconds >= 45f;
                else if (g.Title.Contains("掉球")) ok = _ballsLost <= 2 && _ended;

                if (!ok) continue;

                g.Finished = true;
                _finishedGoals++;
                GameMaster.AddScorePublic(300);

                if (_goalLabel != null) RefreshGoalLabel();

                if (_finishedGoals >= 3 && _resultTitle != null)
                {
                    _resultTitle.text = "完美一局!";
                    _resultTitle.color = new Color(1f, 0.85f, 0.2f);
                }
            }
        }

        // ---------------------------------------------------------------- 分数与事件

        int _lastScore;

        public int LastScore { get { return _lastScore; } }

        public void OnScoreDelta(int delta)
        {
            if (delta <= 0) return;
            _hits++;
            CheckGoals();

            // 连击奖励：每达成一档连击送一次额外分
            if (_comboPeak >= 4 && _hits % 8 == 0)
            {
                GameMaster.AddScorePublic(250);
            }
        }

        public static void SetScore(int score)
        {
            if (Instance == null) return;
            Instance.SetScoreInternal(score);
        }

        void SetScoreInternal(int score)
        {
            _lastScore = score;
            CheckGoals();

            // 每 3000 分送一球
        }

        readonly HashSet<int> _bonusGiven = new HashSet<int>();

        void GiveExtraBall()
        {
            var gm = Object.FindAnyObjectByType<GameMaster>();
            if (gm == null) return;

            var field = typeof(GameMaster).GetField("numBalls",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null) return;

            int balls = (int)field.GetValue(gm);
            field.SetValue(gm, balls + 1);

            var textField = typeof(GameMaster).GetField("numBallsText",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var text = textField != null ? textField.GetValue(gm) as Text : null;
            if (text != null) text.text = "Balls: " + (balls + 1);
        }

        // ---------------------------------------------------------------- 结算

        IEnumerator Tick()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.5f);
                _runSeconds += 0.5f;
                CheckGoals();

                if (_ended || _endHandled) continue;

                var gm = Object.FindAnyObjectByType<GameMaster>();
                if (gm == null) continue;

                var field = typeof(GameMaster).GetField("endGame",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field == null) continue;

                bool endGame = (bool)field.GetValue(gm);
                if (!endGame) continue;

                _ended = true;
                StartCoroutine(ShowResultPanel(gm));
            }
        }

        IEnumerator ShowResultPanel(GameMaster gm)
        {
            // 黑洞特效会把 timeScale 调到 0.5，结算时必须拉回来
            Time.timeScale = 1f;
            // 拖住原项目的 3 秒跳转，让结算面板能看完
            _endHandled = true;
            var field = typeof(GameMaster).GetField("endGameTimer",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            bool record = _lastScore > _bestScore;
            if (record)
            {
                _bestScore = _lastScore;
                PlayerPrefs.SetInt(BestKey, _bestScore);
                PlayerPrefs.Save();
            }

            if (_resultPanel != null)
            {
                _resultPanel.gameObject.SetActive(true);
                if (_resultTitle != null)
                {
                    _resultTitle.text = record ? "新纪录!" : "本局结束";
                    _resultTitle.color = record ? new Color(1f, 0.82f, 0.2f) : new Color(0.8f, 0.92f, 1f);
                }
                if (_resultBody != null)
                {
                    _resultBody.text = string.Format(
                        "得分  {0}\n最高  {1}\n连击峰值  x{2}\n目标  {3}/3",
                        _lastScore, _bestScore, _comboPeak, _finishedGoals);
                }
            }

            // 一直压住原项目的跳转计时器，直到玩家点「再来一局」或「返回首页」
            while (true)
            {
                if (field != null && gm != null) field.SetValue(gm, 1f);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- UI

        Text _flashText;

        void CreateGoalPanel()
        {
            var canvas = PinballSceneFX.FindRootCanvas();
            if (canvas == null) return;

            // 场景 Canvas 有 CanvasScaler，按它的缩放反向补偿，否则字会被缩得很小
            float ui = canvas.scaleFactor > 0.01f ? 1f / canvas.scaleFactor : 1f;
            ui = Mathf.Clamp(ui, 1f, 3f);

            var go = new GameObject("GoalPanel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)go.transform;
            // 右上角，与左上角返回按钮对称，不遮挡台面
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(430f * ui, 88f * ui);
            rect.anchoredPosition = new Vector2(-30f * ui, -42f * ui);

            // 半透明底板：顶上紫色装饰会压住文字，加个底衬保证可读
            var plate = go.GetComponent<Image>();
            plate.color = new Color(0f, 0f, 0f, 0.42f);
            plate.raycastTarget = false;

            // Text 必须放在子节点：同一个 GameObject 只能有一个 Graphic（Image / Text 互斥）
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            _goalLabel = labelGo.AddComponent<Text>();
            _goalLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _goalLabel.fontSize = Mathf.RoundToInt(40f * ui);
            _goalLabel.alignment = TextAnchor.MiddleCenter;
            _goalLabel.color = new Color(0.62f, 0.92f, 1f, 0.92f);
            _goalLabel.raycastTarget = false;
            RefreshGoalLabel();

            CreateResultPanel(canvas);
            CreateFlashLabel(canvas);
        }

        void RefreshGoalLabel()
        {
            if (_goalLabel == null) return;

            int hit = 0;
            int total = 3;
            if (PinballTargets.Instance != null)
            {
                hit = PinballTargets.Instance.Hit;
                if (PinballTargets.Instance.Total > 0) total = PinballTargets.Instance.Total;
            }

            _goalLabel.text = hit >= total && total > 0
                ? "<color=#FFD24A>✓ 台面目标全清 " + total + "/" + total + "</color>"
                : "台面目标  " + hit + " / " + total;
        }

        /// <summary>当前目标连击倍率（连续撞中目标递增）。</summary>
        public static int TargetMultiplier
        {
            get { return Instance != null ? Mathf.Clamp(1 + Instance._targetCombo, 1, 4) : 1; }
        }

        public static void BumpTargetCombo()
        {
            if (Instance != null) Instance._targetCombo++;
        }

        /// <summary>台面上的实体目标被撞掉一个。</summary>
        public void OnFieldTargetHit(int hit, int total)
        {
            RefreshGoalLabel();

            if (hit >= total && total > 0)
            {
                GameMaster.AddScorePublic(2000);
                PinballSfx.AllCleared();
                ShowFlash("目标全清 +2000");
            }
        }

        void CreateResultPanel(Canvas canvas)
        {
            float ui = canvas != null && canvas.scaleFactor > 0.01f ? Mathf.Clamp(1f / canvas.scaleFactor, 1f, 3f) : 1f;
            var panel = new GameObject("ResultPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            panel.transform.SetAsLastSibling();

            var rect = (RectTransform)panel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _resultPanel = panel.GetComponent<Image>();
            _resultPanel.raycastTarget = false;

            // 底：背板画压暗，比纯黑更有氛围
            var art = Resources.Load<Sprite>("Art/backglass");
            if (art != null)
            {
                _resultPanel.sprite = art;
                _resultPanel.color = new Color(1f, 1f, 1f, 0.38f);
                _resultPanel.type = Image.Type.Simple;
            }
            else
            {
                _resultPanel.color = new Color(0f, 0f, 0f, 0.82f);
            }

            panel.SetActive(false);

            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(panel.transform, false);
            var tRect = (RectTransform)titleGo.transform;
            tRect.anchorMin = new Vector2(0.5f, 0.72f);
            tRect.anchorMax = new Vector2(0.5f, 0.72f);
            tRect.sizeDelta = new Vector2(900f, 130f);
            _resultTitle = titleGo.AddComponent<Text>();
            _resultTitle.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _resultTitle.fontSize = Mathf.RoundToInt(96f * ui);
            _resultTitle.fontStyle = FontStyle.Bold;
            _resultTitle.alignment = TextAnchor.MiddleCenter;
            _resultTitle.raycastTarget = false;

            var retryGo = new GameObject("Retry", typeof(RectTransform));
            retryGo.transform.SetParent(panel.transform, false);
            var rRect = (RectTransform)retryGo.transform;
            rRect.anchorMin = new Vector2(0.5f, 0.18f);
            rRect.anchorMax = new Vector2(0.5f, 0.18f);
            rRect.sizeDelta = new Vector2(420f, 110f);
            var retry = UiFactory.Button(retryGo.transform, "RetryButton", "再来一局",
                Game2048.View.ArtLibrary.ButtonGold, 420f, 110f, Color.white, 52);
            retry.onClick.AddListener(() => { Time.timeScale = 1f; SceneManager.LoadScene("PinBallGame"); });

            var exitGo = new GameObject("Exit", typeof(RectTransform));
            exitGo.transform.SetParent(panel.transform, false);
            var eRect = (RectTransform)exitGo.transform;
            eRect.anchorMin = new Vector2(0.5f, 0.06f);
            eRect.anchorMax = new Vector2(0.5f, 0.06f);
            eRect.sizeDelta = new Vector2(420f, 110f);
            var exit = UiFactory.Button(exitGo.transform, "ExitButton", "返回首页",
                Game2048.View.ArtLibrary.ButtonGhost, 420f, 110f, Color.white, 52);
            exit.onClick.AddListener(() => { Time.timeScale = 1f; SceneManager.LoadScene("Main"); });

            var bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(panel.transform, false);
            var bRect = (RectTransform)bodyGo.transform;
            bRect.anchorMin = new Vector2(0.5f, 0.42f);
            bRect.anchorMax = new Vector2(0.5f, 0.42f);
            bRect.sizeDelta = new Vector2(900f, 420f);
            _resultBody = bodyGo.AddComponent<Text>();
            _resultBody.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _resultBody.fontSize = Mathf.RoundToInt(46f * ui);
            _resultBody.alignment = TextAnchor.MiddleCenter;
            _resultBody.lineSpacing = 1.4f;
            _resultBody.color = new Color(0.8f, 0.95f, 1f, 0.96f);
            _resultBody.raycastTarget = false;
        }

        void CreateFlashLabel(Canvas canvas)
        {
            float ui = canvas != null && canvas.scaleFactor > 0.01f ? Mathf.Clamp(1f / canvas.scaleFactor, 1f, 3f) : 1f;
            var go = new GameObject("FlashLabel", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0.62f);
            rect.anchorMax = new Vector2(0.5f, 0.62f);
            rect.sizeDelta = new Vector2(700f, 100f);

            _flashText = go.AddComponent<Text>();
            _flashText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _flashText.fontSize = Mathf.RoundToInt(50f * ui);
            _flashText.fontStyle = FontStyle.Bold;
            _flashText.alignment = TextAnchor.MiddleCenter;
            _flashText.color = new Color(0.45f, 0.95f, 1f);
            _flashText.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            _flashText.enabled = false;
        }

        public void ShowFlash(string message)
        {
            if (_flashText == null) return;
            _flashText.text = message;
            _flashText.enabled = true;
            StopCoroutine("HideFlash");
            StartCoroutine(HideFlash());
        }

        IEnumerator HideFlash()
        {
            yield return new WaitForSeconds(1.6f);
            if (_flashText != null) _flashText.enabled = false;
        }

        // ---------------------------------------------------------------- 场景挂载

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "PinBallGame") return;
            if (Object.FindAnyObjectByType<PinballGameLoop>() != null) return;

            new GameObject("GameLoop").AddComponent<PinballGameLoop>();
        }
    }
}
