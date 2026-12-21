using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 作者标识「俊雨」的 logo：金色徽章贴图 + 徽章单字，
    /// 右侧是俊雨字标与游戏工作室副标。
    /// </summary>
    public static class LogoBuilder
    {
        public static RectTransform Build(RectTransform parent, float x, float y, float height, float width)
        {
            var root = UiFactory.TopLeft("Logo", parent, x, y, width, height);

            float badge = height * 0.99f;
            float badgeY = (height - badge) * 0.5f;

            // 徽章贴图（金色雕花边框 + 深色木纹面板，"俊"字已经烘在贴图里）
            var badgeRect = UiFactory.TopLeft("Badge", root, 0f, badgeY, badge, badge);
            UiFactory.AddImage(badgeRect, ArtLibrary.Badge, Color.white, false);
            UiFactory.AddSoftShadow(badgeRect, 1.10f, 0.9f);

            // 字标
            float textX = badge + height * 0.13f;
            float textWidth = Mathf.Max(10f, width - textX);

            int wordmarkSize = Mathf.RoundToInt(height * 0.53f);
            int subtitleSize = Mathf.RoundToInt(height * 0.182f);

            var wordmarkRect = UiFactory.TopLeft("Wordmark", root, textX, height * 0.035f,
                textWidth, wordmarkSize * 1.12f);
            var wordmark = UiFactory.AddText(wordmarkRect, "俊雨", wordmarkSize, UiTheme.Paper,
                TextAnchor.LowerLeft, FontStyle.Bold);
            wordmark.font = ArtLibrary.Font;
            UiFactory.AddTextShadow(wordmarkRect, 0.62f, -4f);

            var subtitleRect = UiFactory.TopLeft("Subtitle", root, textX + 2f, height * 0.635f,
                textWidth, subtitleSize * 1.85f);
            var subtitle = UiFactory.AddText(subtitleRect, "游戏工作室", subtitleSize,
                new Color(0.86f, 0.79f, 0.68f, 0.92f), TextAnchor.UpperLeft, FontStyle.Bold);
            subtitle.font = ArtLibrary.Font;
            UiFactory.AddTextShadow(subtitleRect, 0.5f, -2f);

            return root;
        }
    }
}
