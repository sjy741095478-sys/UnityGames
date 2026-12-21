using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 胜利 / 失败弹窗。全屏遮罩 + 居中卡片，带淡入与轻微放大。
    /// </summary>
    public sealed class OverlayView : MonoBehaviour
    {
        CanvasGroup _group;
        RectTransform _card;
        Text _title;
        Text _subtitle;
        Text _scoreValue;
        Button _primary;
        Button _secondary;
        Text _primaryLabel;
        Text _secondaryLabel;

        Action _primaryAction;
        Action _secondaryAction;
        Coroutine _fade;

        public bool IsVisible { get; private set; }

        /// <summary>当前显示的是暂停面板（而不是胜负结算）。</summary>
        public bool IsPausedPanel { get; private set; }

        public void Build(RectTransform parent, LayoutPlan plan)
        {
            var root = (RectTransform)transform;
            root.SetParent(parent, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var scrim = UiFactory.Fill("Scrim", root);
            var scrimImage = UiFactory.AddImage(scrim, null, new Color(0.05f, 0.04f, 0.03f, 0.62f));
            scrimImage.raycastTarget = true;

            float cardWidth = plan.Board * 0.86f;
            float cardHeight = plan.Board * 0.56f;

            _card = UiFactory.Create("Card", root);
            UiFactory.AddSoftShadow(_card, 1.05f, 1f);
            _card.anchorMin = new Vector2(0.5f, 0.5f);
            _card.anchorMax = new Vector2(0.5f, 0.5f);
            _card.pivot = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = new Vector2(cardWidth, cardHeight);
            _card.anchoredPosition = Vector2.zero;

            var cardShadow = UiFactory.Create("CardShadow", root);
            cardShadow.anchorMin = new Vector2(0.5f, 0.5f);
            cardShadow.anchorMax = new Vector2(0.5f, 0.5f);
            cardShadow.pivot = new Vector2(0.5f, 0.5f);
            cardShadow.sizeDelta = new Vector2(cardWidth * 1.12f, cardHeight * 1.14f);
            cardShadow.anchoredPosition = new Vector2(0f, -cardHeight * 0.04f);
            cardShadow.SetSiblingIndex(_card.GetSiblingIndex());

            var cardBg = UiFactory.AddImage(_card, ArtLibrary.CardModal, Color.white, true);
            cardBg.raycastTarget = true;

            float pad = cardHeight * 0.1f;

            var titleRt = UiFactory.Top("Title", _card, cardHeight * 0.1f, cardWidth - pad * 2f, cardHeight * 0.19f);
            _title = UiFactory.AddText(titleRt, "你赢了！", Mathf.RoundToInt(plan.Board * 0.088f),
                UiTheme.GoldDeep, TextAnchor.MiddleCenter, FontStyle.Bold);

            var subtitleRt = UiFactory.Top("Subtitle", _card, cardHeight * 0.1f + cardHeight * 0.2f,
                cardWidth - pad * 2f, cardHeight * 0.085f);
            _subtitle = UiFactory.AddText(subtitleRt, "拼出了 2048 方块",
                Mathf.RoundToInt(plan.Board * 0.040f), UiTheme.InkSoft, TextAnchor.MiddleCenter, FontStyle.Normal);

            var scoreLabelRt = UiFactory.Top("ScoreLabel", _card, cardHeight * 0.1f + cardHeight * 0.295f,
                cardWidth - pad * 2f, cardHeight * 0.07f);
            UiFactory.AddText(scoreLabelRt, "得分", Mathf.RoundToInt(plan.Board * 0.038f),
                UiTheme.InkSoft.WithAlpha(0.75f), TextAnchor.MiddleCenter, FontStyle.Bold);

            var scoreValueRt = UiFactory.Top("ScoreValue", _card, cardHeight * 0.1f + cardHeight * 0.355f,
                cardWidth - pad * 2f, cardHeight * 0.14f);
            _scoreValue = UiFactory.AddText(scoreValueRt, "0", Mathf.RoundToInt(plan.Board * 0.078f),
                UiTheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            float buttonH = cardHeight * 0.165f;
            float buttonW = (cardWidth - pad * 2f - pad * 0.45f) * 0.5f;
            float buttonY = cardHeight - cardHeight * 0.105f - buttonH;

            _secondary = UiFactory.Button(_card, "SecondaryButton", "新游戏", ArtLibrary.ButtonGhost,
                buttonW, buttonH, UiTheme.Ink, Mathf.RoundToInt(plan.Board * 0.040f));
            var secondaryRt = (RectTransform)_secondary.transform;
            secondaryRt.anchorMin = new Vector2(0f, 1f);
            secondaryRt.anchorMax = new Vector2(0f, 1f);
            secondaryRt.pivot = new Vector2(0f, 1f);
            secondaryRt.anchoredPosition = new Vector2(pad, -buttonY);
            secondaryRt.sizeDelta = new Vector2(buttonW, buttonH);
            _secondaryLabel = _secondary.GetComponentInChildren<Text>();
            _secondary.onClick.AddListener(() =>
            {
                var action = _secondaryAction;
                Hide();
                if (action != null) action();
            });

            _primary = UiFactory.Button(_card, "PrimaryButton", "继续游戏", ArtLibrary.ButtonGoldSmall,
                buttonW, buttonH, new Color(0.30f, 0.18f, 0.03f), Mathf.RoundToInt(plan.Board * 0.040f));
            var primaryRt = (RectTransform)_primary.transform;
            primaryRt.anchorMin = new Vector2(0f, 1f);
            primaryRt.anchorMax = new Vector2(0f, 1f);
            primaryRt.pivot = new Vector2(0f, 1f);
            primaryRt.anchoredPosition = new Vector2(pad + buttonW + pad * 0.45f, -buttonY);
            primaryRt.sizeDelta = new Vector2(buttonW, buttonH);
            _primaryLabel = _primary.GetComponentInChildren<Text>();
            _primary.onClick.AddListener(() =>
            {
                var action = _primaryAction;
                Hide();
                if (action != null) action();
            });
        }

        public void ShowWin(int score, Action keepGoing, Action newGame)
        {
            IsPausedPanel = false;
            _title.text = "你赢了！";
            _title.color = UiTheme.GoldLight;
            _subtitle.text = "拼出了 2048 方块";
            _primaryLabel.text = "继续游戏";
            _secondaryLabel.text = "新游戏";
            _primaryAction = keepGoing;
            _secondaryAction = newGame;
            _scoreValue.text = score.ToString();
            Reveal();
        }

        public void ShowGameOver(int score, Action restart)
        {
            IsPausedPanel = false;
            _title.text = "游戏结束";
            _title.color = UiTheme.Ink;
            _subtitle.text = "没有可以移动的方块了";
            _primaryLabel.text = "再来一局";
            _secondaryLabel.text = "新游戏";
            _primaryAction = restart;
            _secondaryAction = restart;
            _scoreValue.text = score.ToString();
            Reveal();
        }

        /// <summary>暂停面板：主按钮继续，次按钮重开。</summary>
        public void ShowPaused(int score, Action resume, Action newGame)
        {
            IsPausedPanel = true;
            _title.text = "已暂停";
            _title.color = UiTheme.Ink;
            _subtitle.text = "休息一下";
            _primaryLabel.text = "继续";
            _secondaryLabel.text = "新游戏";
            _primaryAction = resume;
            _secondaryAction = newGame;
            _scoreValue.text = score.ToString();
            Reveal();
        }

#if UNITY_EDITOR
        /// <summary>编辑器预览用：不跑协程，直接把暂停面板摆出来。</summary>
        public void PreviewShowPaused(int score)
        {
            gameObject.SetActive(true);
            IsPausedPanel = true;
            IsVisible = true;
            _title.text = "已暂停";
            _title.color = UiTheme.Ink;
            _subtitle.text = "休息一下";
            _primaryLabel.text = "继续";
            _secondaryLabel.text = "新游戏";
            _scoreValue.text = score.ToString();
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
            _card.localScale = Vector3.one;
        }
#endif

        void Reveal()
        {
            IsVisible = true;
            _group.blocksRaycasts = true;
            _group.interactable = true;

            if (_fade != null) StopCoroutine(_fade);
            _card.localScale = new Vector3(0.92f, 0.92f, 1f);
            _fade = StartCoroutine(FadeRoutine(1f, 1f));
        }

        public void Hide()
        {
            if (!IsVisible) return;
            IsVisible = false;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeRoutine(0f, 1.04f));
        }

        IEnumerator FadeRoutine(float targetAlpha, float targetScale)
        {
            float startAlpha = _group.alpha;
            Vector3 startScale = _card.localScale == Vector3.zero ? Vector3.one : _card.localScale;
            float duration = 0.18f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                _group.alpha = Mathf.Lerp(startAlpha, targetAlpha, eased);
                float scale = Mathf.Lerp(startScale.x, targetScale, eased);
                _card.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            _group.alpha = targetAlpha;
            _card.localScale = new Vector3(targetScale, targetScale, 1f);
            _fade = null;
        }
    }
}
