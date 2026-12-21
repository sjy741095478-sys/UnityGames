using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 合集首页。做成"游戏库"的卡片列表而不是手机桌面图标网格，
    /// 避免在手机上打开后像是在套娃一层桌面。
    /// </summary>
    public sealed class HomeView : MonoBehaviour
    {
        public event Action Play2048Clicked;
        public event Action PlayPinballClicked;

        Text _bestText;
        Text _pinballBestText;

        readonly System.Collections.Generic.List<Image> _thumbImages = new System.Collections.Generic.List<Image>();
        readonly System.Collections.Generic.List<Sprite> _thumbSprites = new System.Collections.Generic.List<Sprite>();

        public void Build(RectTransform page, LayoutPlan plan)
        {
            float width = plan.ContentWidth;
            float cardW = plan.Board;
            float cardH = plan.Board * 0.26f;
            float gap = plan.Board * 0.035f;
            float x = (width - cardW) * 0.5f;

            // ---------------------------------------------------------- 顶部品牌区
            float logoH = plan.Board * 0.19f;
            float y = plan.Board * 0.10f;

            LogoBuilder.Build(page, 0f, y, logoH, width * 0.62f);

            var tagRect = UiFactory.TopLeft("Tagline", page, 0f, y + logoH * 1.35f, width, logoH * 0.32f);
            UiFactory.AddText(tagRect, "精 选 小 游 戏", Mathf.RoundToInt(plan.Board * 0.032f),
                new Color(1f, 0.96f, 0.88f, 0.66f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.AddTextShadow(tagRect, 0.45f, -2f);

            // ---------------------------------------------------------- 卡片列表
            float listTop = y + logoH * 1.35f + logoH * 0.55f;

            // 2048
            _bestText = BuildCard(page, x, listTop, cardW, cardH, "2048", "经典数字合并",
                true, OnPlay2048, ArtLibrary.Thumb2048, ArtLibrary.Card2048,
                new Color(1f, 0.96f, 0.86f), new Color(0.87f, 0.71f, 0.43f),
                new Color(0.98f, 0.85f, 0.55f), false, true);

            // 第二个模块：3D 弹球台
            _pinballBestText = BuildCard(page, x, listTop + cardH + gap, cardW, cardH, "弹球台", "3D 物理弹珠",
                true, OnPlayPinball, ArtLibrary.ThumbPinball, null,
                new Color(0.95f, 0.75f, 1f), new Color(0.55f, 0.95f, 1f),
                new Color(1f, 0.35f, 0.85f), true);

            // 两张卡片都建好之后再统一刷新（放在前面时弹球卡还没创建）
            UpdateBest(SaveSystemBest());

            // 编辑器里贴图可能还在导入，稍后补上缩略图
            StopAllCoroutines();
            StartCoroutine(RefillThumbs());

            // 其余占位
            BuildLockedCard(page, x, listTop + (cardH + gap) * 2f, cardW, cardH, "敬请期待", "开发中");

            // ---------------------------------------------------------- 底部
            var versionRect = UiFactory.TopLeft("Version", page, 0f,
                listTop + (cardH + gap) * 3f + gap * 0.5f, width, cardH * 0.22f);
            UiFactory.AddText(versionRect, "v1.0", Mathf.RoundToInt(plan.Board * 0.024f),
                new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        static int SaveSystemBest()
        {
            return PlayerPrefs.GetInt("sjy2048.best", 0);
        }

        public void UpdateBest(int best)
        {
            if (_bestText != null)
            {
                _bestText.text = best > 0 ? "最高 " + best : "还没玩过";
            }

            if (_pinballBestText != null)
            {
                int pinballBest = PlayerPrefs.GetInt("PinballBestScore", 0);
                _pinballBestText.text = pinballBest > 0 ? "最高 " + pinballBest : "还没玩过";
            }
        }

        // ------------------------------------------------------------------ 卡片

        Text BuildCard(RectTransform page, float x, float y, float w, float h,
            string title, string subtitle, bool unlocked, Action onClick, Sprite thumbnail = null,
            Sprite customCard = null, Color? titleColor = null, Color? subtitleColor = null, Color? bestColor = null,
            bool cyber = false, bool gold = false)
        {
            var card = UiFactory.TopLeft(title + "Card", page, x, y, w, h);

            Image bg;

            if (cyber)
            {
                var pinballCard = ArtLibrary.CardPinball;
                if (pinballCard == null) pinballCard = ArtLibrary.CardHome;
                bg = UiFactory.AddImage(card, pinballCard, Color.white, false);
                bg.type = Image.Type.Simple;
            }
            else
            {
                var cardSprite = customCard != null ? customCard : ArtLibrary.CardHome;
                var cardTint = customCard != null ? Color.white : new Color(0.86f, 0.82f, 0.78f, 1f);
                bg = UiFactory.AddImage(card, cardSprite, cardTint, true);
            }
            bg.raycastTarget = true;
            UiFactory.AddSoftShadow(card, 1.0f, 1f, true);

            // 缩略图：2x2 的糖果方块
            float thumb = h * 0.72f;
            float thumbX = h * 0.14f;
            float thumbY = (h - thumb) * 0.5f;

            var thumbRect = UiFactory.TopLeft("Thumb", card, thumbX, thumbY, thumb, thumb);

            if (thumbnail != null)
            {
                // 有专属缩略图（如弹球台）就直接铺图
                var image = UiFactory.AddImage(thumbRect, thumbnail, Color.white, false);
                image.preserveAspect = true;

                // 编辑器里贴图可能还在导入，先记下来，稍后重试
                _thumbImages.Add(image);
                _thumbSprites.Add(thumbnail);

                if (cyber && ArtLibrary.ThumbFrame != null)
                {
                    var frameRect = UiFactory.TopLeft("ThumbFrame", card, thumbX, thumbY, thumb, thumb);
                    var frame = UiFactory.AddImage(frameRect, ArtLibrary.ThumbFrame, Color.white, false);
                    frame.raycastTarget = false;
                }
            }
            else
            {
                // 默认用 2x2 糖果方块拼一张
                UiFactory.AddImage(thumbRect, ArtLibrary.Board, Color.white, false);

                int[] preview = { 8, 16, 32, 128 };
                float cell = thumb * 0.40f;
                float inner = (thumb - cell * 2f) / 3f;
                for (int i = 0; i < 4; i++)
                {
                    int row = i / 2;
                    int col = i % 2;
                    var tile = UiFactory.TopLeft("T" + i, thumbRect,
                        inner + col * (cell + inner), inner + row * (cell + inner), cell, cell);
                    UiFactory.AddImage(tile, ArtLibrary.Tile(preview[i]), Color.white, false);
                }
            }

            // 文本
            float textX = thumbX + thumb + h * 0.16f;
            float textW = w - textX - h * 0.28f;

            var titleRect = UiFactory.TopLeft("Title", card, textX, cyber ? h * 0.14f : h * 0.18f,
                textW, h * 0.36f);
            var titleLabel = UiFactory.AddText(titleRect, title, Mathf.RoundToInt(h * (cyber ? 0.27f : 0.26f)),
                titleColor.HasValue ? titleColor.Value : UiTheme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (gold) titleLabel.font = ArtLibrary.DisplayFont;
            if (cyber)
            {
                var glow = titleRect.gameObject.AddComponent<Outline>();
                glow.effectColor = new Color(1f, 0.15f, 0.75f, 0.55f);
                glow.effectDistance = new Vector2(2.5f, -2.5f);
                UiFactory.AddTextShadow(titleRect, 0.75f, -4f);
            }
            else if (gold)
            {
                var glow = titleRect.gameObject.AddComponent<Outline>();
                glow.effectColor = new Color(0.42f, 0.26f, 0.05f, 0.65f);
                glow.effectDistance = new Vector2(2f, -2f);
                UiFactory.AddTextShadow(titleRect, 0.65f, -4f);
            }

            var subRect = UiFactory.TopLeft("Sub", card, textX, cyber ? h * 0.50f : h * 0.52f,
                textW, h * 0.2f);
            UiFactory.AddText(subRect, subtitle, Mathf.RoundToInt(h * 0.12f),
                subtitleColor.HasValue ? subtitleColor.Value : UiTheme.InkSoft, TextAnchor.MiddleLeft, FontStyle.Normal);
            if (cyber)
            {
                var glow = subRect.gameObject.AddComponent<Outline>();
                glow.effectColor = new Color(0.2f, 0.9f, 1f, 0.35f);
                glow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            var bestRect = UiFactory.TopLeft("Best", card, textX, cyber ? h * 0.69f : h * 0.70f,
                textW, h * 0.18f);
            var bestText = UiFactory.AddText(bestRect, "", Mathf.RoundToInt(h * 0.115f),
                bestColor.HasValue ? bestColor.Value : UiTheme.GoldLight, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 右侧箭头
            var arrowRect = UiFactory.TopLeft("Arrow", card,
                w - h * 0.22f, (h - h * 0.2f) * 0.5f, h * 0.2f, h * 0.2f);
            UiFactory.AddText(arrowRect, ">", Mathf.RoundToInt(h * 0.2f),
                cyber ? new Color(0.35f, 0.95f, 1f) : UiTheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (cyber)
            {
                var glow = arrowRect.gameObject.AddComponent<Outline>();
                glow.effectColor = new Color(0.2f, 0.9f, 1f, 0.5f);
                glow.effectDistance = new Vector2(2f, -2f);
            }

            if (unlocked)
            {
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
                colors.fadeDuration = 0.08f;
                button.colors = colors;
                button.onClick.AddListener(() =>
                {
                    if (onClick != null) onClick();
                });
                UiFactory.HookClickSound(button);
            }

            return bestText;
        }

        /// <summary>
        /// 延时补图：进编辑器 Play 时贴图可能还在导入，Resources.Load 返回 null，
        /// 卡片一次性构建后就永远是白块。这里过一会儿把空的重新填上。
        /// </summary>
        System.Collections.IEnumerator RefillThumbs()
        {
            for (int pass = 0; pass < 6; pass++)
            {
                yield return new WaitForSeconds(0.25f);

                for (int i = 0; i < _thumbImages.Count; i++)
                {
                    var img = _thumbImages[i];
                    if (img == null) continue;
                    if (img.sprite != null) continue;

                    var spr = ArtLibrary.ThumbPinball;
                    if (spr != null) img.sprite = spr;
                }
            }
        }

        void BuildLockedCard(RectTransform page, float x, float y, float w, float h,
            string title, string subtitle)
        {
            var card = UiFactory.TopLeft(title + "Card", page, x, y, w, h);

            var bg = UiFactory.AddImage(card, ArtLibrary.CardLocked, Color.white, true);
            bg.raycastTarget = false;
            UiFactory.AddSoftShadow(card, 1.0f, 0.8f, true);

            float thumb = h * 0.72f;
            float thumbX = h * 0.14f;
            float thumbY = (h - thumb) * 0.5f;

            var thumbRect = UiFactory.TopLeft("Thumb", card, thumbX, thumbY, thumb, thumb);
            var lockedThumb = ArtLibrary.ThumbLocked;
            if (lockedThumb != null)
            {
                UiFactory.AddImage(thumbRect, lockedThumb, Color.white, false);
            }
            else
            {
                UiFactory.AddImage(thumbRect, null, new Color(0f, 0f, 0f, 0.22f), false);
            }

            float textX = thumbX + thumb + h * 0.16f;
            float textW = w - textX - h * 0.28f;

            var titleRect = UiFactory.TopLeft("Title", card, textX, h * 0.18f, textW, h * 0.34f);
            UiFactory.AddText(titleRect, title, Mathf.RoundToInt(h * 0.24f),
                new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleLeft, FontStyle.Bold);

            var subRect = UiFactory.TopLeft("Sub", card, textX, h * 0.55f, textW, h * 0.22f);
            UiFactory.AddText(subRect, subtitle, Mathf.RoundToInt(h * 0.12f),
                new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft, FontStyle.Normal);

            var tagRect = UiFactory.TopLeft("Lock", card,
                w - h * 0.62f, (h - h * 0.26f) * 0.5f, h * 0.5f, h * 0.26f);
            UiFactory.AddText(tagRect, "锁", Mathf.RoundToInt(h * 0.16f),
                new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        void OnPlay2048()
        {
            if (Play2048Clicked != null) Play2048Clicked();
        }

        void OnPlayPinball()
        {
            if (PlayPinballClicked != null) PlayPinballClicked();
        }
    }
}
