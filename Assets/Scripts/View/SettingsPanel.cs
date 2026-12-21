using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 设置面板：音效、音乐、背景自动轮换三个开关，外加手动换一张背景。
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        CanvasGroup _group;
        RectTransform _card;

        Text _sfxState;
        Text _musicState;

        public event Action SfxToggled;
        public event Action MusicToggled;
        public event Action Closed;

        public bool IsVisible { get; private set; }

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

            // 遮罩：点空白处关闭
            var scrim = UiFactory.Fill("Scrim", root);
            var scrimImage = UiFactory.AddImage(scrim, null, new Color(0.04f, 0.035f, 0.03f, 0.62f));
            scrimImage.raycastTarget = true;
            var scrimButton = scrim.gameObject.AddComponent<Button>();
            scrimButton.transition = Selectable.Transition.None;
            scrimButton.onClick.AddListener(Hide);

            float cardWidth = plan.Board * 0.88f;
            float cardHeight = plan.Board * 0.58f;

            _card = UiFactory.Create("Card", root);
            UiFactory.AddSoftShadow(_card, 1.05f, 1f);
            _card.anchorMin = new Vector2(0.5f, 0.5f);
            _card.anchorMax = new Vector2(0.5f, 0.5f);
            _card.pivot = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = new Vector2(cardWidth, cardHeight);
            _card.anchoredPosition = Vector2.zero;

            var shadow = UiFactory.Create("CardShadow", root);
            shadow.anchorMin = new Vector2(0.5f, 0.5f);
            shadow.anchorMax = new Vector2(0.5f, 0.5f);
            shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(cardWidth * 1.12f, cardHeight * 1.14f);
            shadow.anchoredPosition = new Vector2(0f, -cardHeight * 0.04f);
            shadow.SetSiblingIndex(_card.GetSiblingIndex());

            var cardImage = UiFactory.AddImage(_card, ArtLibrary.CardTall, Color.white, true);
            cardImage.raycastTarget = true;

            float pad = cardWidth * 0.09f;
            float titleH = cardHeight * 0.16f;
            float rowH = cardHeight * 0.13f;
            float toggleW = cardWidth * 0.26f;
            float toggleH = rowH * 0.72f;

            var titleRect = UiFactory.Top("Title", _card, cardHeight * 0.06f, cardWidth - pad * 2f, titleH);
            UiFactory.AddText(titleRect, "设 置", Mathf.RoundToInt(plan.Board * 0.062f),
                UiTheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);

            float y = cardHeight * 0.06f + titleH + cardHeight * 0.02f;

            _sfxState = BuildRow(_card, "音效", ref y, rowH, pad, toggleW, toggleH,
                plan.Board, () => { if (SfxToggled != null) SfxToggled(); });
            _musicState = BuildRow(_card, "背景音乐", ref y, rowH, pad, toggleW, toggleH,
                plan.Board, () => { if (MusicToggled != null) MusicToggled(); });

            float wideH = rowH * 0.92f;
            // 关闭
            var closeButton = UiFactory.Button(_card, "CloseButton", "关闭", ArtLibrary.ButtonGoldSmall,
                cardWidth - pad * 2f, wideH, new Color(0.30f, 0.18f, 0.03f), Mathf.RoundToInt(plan.Board * 0.03f));
            var closeRect = (RectTransform)closeButton.transform;
            closeRect.anchorMin = new Vector2(0f, 0f);
            closeRect.anchorMax = new Vector2(0f, 0f);
            closeRect.pivot = new Vector2(0f, 0f);
            closeRect.anchoredPosition = new Vector2(pad, pad * 0.7f);
            closeRect.sizeDelta = new Vector2(cardWidth - pad * 2f, wideH);
            closeButton.onClick.AddListener(Hide);
        }

        Text BuildRow(RectTransform card, string label, ref float y, float rowH,
            float pad, float toggleW, float toggleH, float board, Action onClick)
        {
            float cardWidth = card.sizeDelta.x;

            var labelRect = UiFactory.TopLeft(label + "Label", card, pad, y, cardWidth - pad * 2f - toggleW, rowH);
            UiFactory.AddText(labelRect, label, Mathf.RoundToInt(board * 0.032f),
                UiTheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);

            var button = UiFactory.Button(card, label + "Toggle", "ON", ArtLibrary.ButtonGhost,
                toggleW, toggleH, UiTheme.Ink, Mathf.RoundToInt(board * 0.028f));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-pad, -(y + (rowH - toggleH) * 0.5f));
            rect.sizeDelta = new Vector2(toggleW, toggleH);
            button.onClick.AddListener(() => onClick());

            y += rowH;

            return button.GetComponentInChildren<Text>();
        }

        public void SetStates(bool sfx, bool music)
        {
            ApplyState(_sfxState, sfx);
            ApplyState(_musicState, music);
        }

#if UNITY_EDITOR
        /// <summary>编辑器预览用：不经协程直接显示设置面板。</summary>
        public void PreviewShow()
        {
            gameObject.SetActive(true);
            IsVisible = true;
            SetStates(true, true);
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
            _card.localScale = Vector3.one;
        }
#endif

        static void ApplyState(Text label, bool on)
        {
            if (label == null) return;
            label.text = on ? "开" : "关";
            label.color = on ? UiTheme.Ink : UiTheme.InkSoft;
        }

        public void Show()
        {
            if (IsVisible) return;
            IsVisible = true;
            _group.blocksRaycasts = true;
            _group.interactable = true;
            StopAllCoroutines();
            StartCoroutine(Fade(1f, 1f));
        }

        public void Hide()
        {
            if (!IsVisible) return;
            IsVisible = false;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            StopAllCoroutines();
            StartCoroutine(Fade(0f, 1.04f));
            if (Closed != null) Closed();
        }

        IEnumerator Fade(float targetAlpha, float targetScale)
        {
            float startAlpha = _group.alpha;
            Vector3 startScale = _card.localScale == Vector3.zero ? Vector3.one : _card.localScale;
            if (targetAlpha > 0.5f && startAlpha < 0.01f)
            {
                _card.localScale = Vector3.one * 0.92f;
                startScale = _card.localScale;
            }

            float duration = 0.16f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _group.alpha = Mathf.Lerp(startAlpha, targetAlpha, eased);
                float s = Mathf.Lerp(startScale.x, targetScale, eased);
                _card.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            _group.alpha = targetAlpha;
            _card.localScale = new Vector3(targetScale, targetScale, 1f);
        }
    }
}
