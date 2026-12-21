using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 界面外壳：顶栏（作者 logo + 标题 + 暂停/设置）、
    /// 信息栏（分数 / 最高 / 计时）、主按钮与底部提示。
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        Text _scoreValue;
        Text _bestValue;
        Text _timeValue;
        Image _pauseImage;

        RectTransform _scoreCard;

        Button _newGameButton;

        Coroutine _scorePop;
        Vector3 _scoreCardScale = Vector3.one;
        int _lastSecond = -1;

        public event Action NewGameClicked;
        public event Action PauseClicked;
        public event Action SettingsClicked;

        public void Build(RectTransform content, LayoutPlan plan)
        {
            BuildTopBar(content, plan);
            BuildInfoBar(content, plan);
            BuildButtons(content, plan);
            BuildHint(content, plan);
            SetTime(0f);
        }

        // ------------------------------------------------------------------ 顶栏

        void BuildTopBar(RectTransform content, LayoutPlan plan)
        {
            // 左侧留白：给 App 框架层的返回按钮让位
            float navInset = plan.Board * 0.115f;
            var bar = UiFactory.TopLeft("TopBar", content, navInset, plan.TopBarY,
                plan.TopBarWidth - navInset, plan.TopBarHeight);

            float buttonSize = plan.TopBarHeight * 0.76f;
            float gap = buttonSize * 0.12f;
            float rightInset = plan.TopBarWidth * 0.037f;

            // 作者 logo
            LogoBuilder.Build(bar, 0f, 0f, plan.TopBarHeight, plan.TopBarWidth * 0.40f);

            // 设置（卡通图标按钮）
            var settingsRect = UiFactory.Create("SettingsButton", bar);
            var settingsImage = UiFactory.AddImage(settingsRect, ArtLibrary.BtnSettings, Color.white, false);
            settingsImage.raycastTarget = true;
            var settings = settingsRect.gameObject.AddComponent<Button>();
            settings.targetGraphic = settingsImage;
            settingsRect.anchorMin = new Vector2(1f, 0.5f);
            settingsRect.anchorMax = new Vector2(1f, 0.5f);
            settingsRect.pivot = new Vector2(1f, 0.5f);
            settingsRect.anchoredPosition = new Vector2(-rightInset, 0f);
            settingsRect.sizeDelta = new Vector2(buttonSize, buttonSize);
            settings.onClick.AddListener(() =>
            {
                if (SettingsClicked != null) SettingsClicked();
            });
            UiFactory.HookClickSound(settings);

            // 暂停（卡通图标按钮）
            var pauseRect = UiFactory.Create("PauseButton", bar);
            _pauseImage = UiFactory.AddImage(pauseRect, ArtLibrary.BtnPause, Color.white, false);
            _pauseImage.raycastTarget = true;
            var pause = pauseRect.gameObject.AddComponent<Button>();
            pause.targetGraphic = _pauseImage;
            pauseRect.anchorMin = new Vector2(1f, 0.5f);
            pauseRect.anchorMax = new Vector2(1f, 0.5f);
            pauseRect.pivot = new Vector2(1f, 0.5f);
            pauseRect.anchoredPosition = new Vector2(-(buttonSize + gap + rightInset), 0f);
            pauseRect.sizeDelta = new Vector2(buttonSize, buttonSize);
            pause.onClick.AddListener(() =>
            {
                if (PauseClicked != null) PauseClicked();
            });
            UiFactory.HookClickSound(pause);

            // 标题
            float titleRight = buttonSize * 2f + gap + plan.TopBarHeight * 0.16f + rightInset;
            var titleRect = UiFactory.Create("Title", bar);
            titleRect.anchorMin = new Vector2(1f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 0.5f);
            titleRect.pivot = new Vector2(1f, 0.5f);
            titleRect.sizeDelta = new Vector2(plan.TopBarWidth * 0.30f, plan.TopBarHeight);
            titleRect.anchoredPosition = new Vector2(-titleRight, 0f);
            // 奶油色衬线大字 + 深棕描边和投影；横向轻微压缩，接近参考图的窄体大字
            titleRect.localScale = new Vector3(0.96f, 1f, 1f);
            var title = UiFactory.AddText(titleRect, "2048", Mathf.RoundToInt(plan.TitleFontSize),
                UiTheme.Paper, TextAnchor.MiddleRight, FontStyle.Bold);
            title.font = ArtLibrary.TileFont;
            var titleOutline = titleRect.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.20f, 0.11f, 0.05f, 0.55f);
            titleOutline.effectDistance = new Vector2(2.4f, -2.4f);
            UiFactory.AddTextShadow(titleRect, 0.55f, -6f);
        }

        // ------------------------------------------------------------------ 信息栏

        void BuildInfoBar(RectTransform content, LayoutPlan plan)
        {
            float w = plan.InfoCardWidth;
            float h = plan.InfoHeight;
            float gap = plan.InfoCardGap;
            float totalW = w * 3f + gap * 2f;
            float startX = (plan.ContentWidth - totalW) * 0.5f;

            _scoreCard = UiFactory.TopLeft("ScoreCard", content, startX, plan.InfoY, w, h);
            UiFactory.AddSoftShadow(_scoreCard, 1.0f, 1f, true);
            UiFactory.AddImage(_scoreCard, ArtLibrary.CardStatDark, Color.white, false);
            _scoreValue = BuildCardContent(_scoreCard, "分数", plan, UiTheme.Paper, new Color(0.85f, 0.77f, 0.64f));

            var bestCard = UiFactory.TopLeft("BestCard", content, startX + w + gap, plan.InfoY, w, h);
            UiFactory.AddSoftShadow(bestCard, 1.0f, 1f, true);
            UiFactory.AddImage(bestCard, ArtLibrary.CardStatDeep, Color.white, false);
            _bestValue = BuildCardContent(bestCard, "最高", plan, new Color(0.94f, 0.78f, 0.46f),
                new Color(0.79f, 0.82f, 0.63f));

            var timeCard = UiFactory.TopLeft("TimeCard", content, startX + (w + gap) * 2f, plan.InfoY, w, h);
            UiFactory.AddSoftShadow(timeCard, 1.0f, 1f, true);
            UiFactory.AddImage(timeCard, ArtLibrary.CardStatDark, Color.white, false);
            _timeValue = BuildCardContent(timeCard, "时间", plan, UiTheme.Paper, new Color(0.85f, 0.77f, 0.64f));

            _scoreCardScale = _scoreCard.localScale;
        }

        Text BuildCardContent(RectTransform card, string label, LayoutPlan plan, Color valueColor, Color labelColor)
        {
            float w = card.sizeDelta.x;
            float h = card.sizeDelta.y;

            var labelRect = UiFactory.TopLeft("Label", card, 0f, h * 0.055f, w, h * 0.36f);
            var labelText = UiFactory.AddText(labelRect, label, Mathf.RoundToInt(plan.InfoLabelFontSize),
                labelColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            labelText.font = ArtLibrary.Font;

            var valueRect = UiFactory.TopLeft("Value", card, 0f, h * 0.39f, w, h * 0.54f);
            var valueText = UiFactory.AddText(valueRect, "0", Mathf.RoundToInt(plan.InfoValueFontSize),
                valueColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            valueText.font = ArtLibrary.DisplayFont;
            UiFactory.AddTextShadow(valueRect, 0.55f, -4f);
            return valueText;
        }

        // ------------------------------------------------------------------ 按钮

        void BuildButtons(RectTransform content, LayoutPlan plan)
        {
            float h = plan.ButtonHeight;
            float startX = (plan.ContentWidth - plan.Board) * 0.5f;

            // 只有一个主按钮：占满整行宽度
            _newGameButton = UiFactory.Button(content, "NewGameButton", "新游戏", ArtLibrary.ButtonGold,
                plan.Board, h, new Color(0.30f, 0.18f, 0.03f), Mathf.RoundToInt(plan.ButtonFontSize));
            var newRect = (RectTransform)_newGameButton.transform;
            newRect.anchorMin = new Vector2(0f, 1f);
            newRect.anchorMax = new Vector2(0f, 1f);
            newRect.pivot = new Vector2(0f, 1f);
            newRect.anchoredPosition = new Vector2(startX, -plan.ButtonY);
            newRect.sizeDelta = new Vector2(plan.Board, h);
            UiFactory.AddSoftShadow(newRect, 1.06f, 1f, true);
            _newGameButton.onClick.AddListener(() =>
            {
                if (NewGameClicked != null) NewGameClicked();
            });
        }

        void BuildHint(RectTransform content, LayoutPlan plan)
        {
            float h = plan.HintHeight;
            float startX = (plan.ContentWidth - plan.Board) * 0.5f;

            var hintRect = UiFactory.TopLeft("Hint", content, startX, plan.HintY, plan.Board, h);
            UiFactory.AddText(hintRect, "滑动屏幕移动方块", Mathf.RoundToInt(plan.HintFontSize),
                new Color(1f, 1f, 1f, 0.92f), TextAnchor.MiddleCenter, FontStyle.Normal);
            UiFactory.AddTextShadow(hintRect, 0.55f, -3f);
        }

        // ------------------------------------------------------------------ 更新

        public void SetScore(int score, int best, bool animate)
        {
            if (_scoreValue != null) _scoreValue.text = score.ToString();
            if (_bestValue != null) _bestValue.text = best.ToString();

            if (animate && _scoreCard != null) PlayScorePop();
        }

        public void SetTime(float seconds)
        {
            if (_timeValue == null) return;

            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            if (total == _lastSecond) return;
            _lastSecond = total;

            int minutes = total / 60;
            int secs = total % 60;
            _timeValue.text = minutes.ToString("00") + ":" + secs.ToString("00");
        }

        /// <summary>撤销按钮已移除，保留接口避免调用处改动。</summary>
        public void SetUndoAvailable(bool available)
        {
        }

        public void SetPaused(bool paused)
        {
            if (_pauseImage == null) return;
            _pauseImage.sprite = paused ? ArtLibrary.BtnPlay : ArtLibrary.BtnPause;
        }

        void PlayScorePop()
        {
            if (_scorePop != null) StopCoroutine(_scorePop);
            _scorePop = StartCoroutine(PopRoutine());
        }

        IEnumerator PopRoutine()
        {
            float duration = 0.22f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = 1f + 0.08f * Mathf.Sin(t * Mathf.PI);
                _scoreCard.localScale = _scoreCardScale * scale;
                yield return null;
            }

            _scoreCard.localScale = _scoreCardScale;
            _scorePop = null;
        }
    }
}
