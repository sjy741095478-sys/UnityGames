using UnityEngine;

namespace Game2048.View
{
    /// <summary>
    /// 全局配色与文字颜色。图形元素的外观来自 Resources/Art 下的贴图，
    /// 这里只保留「图片之外还需要用代码指定」的颜色。
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color PageBg = Hex("1E1712");
        public static readonly Color PageBgDeep = Hex("140F0B");
        public static readonly Color Ink = Hex("F3E6D0");
        public static readonly Color InkSoft = Hex("C9B08C");
        public static readonly Color Paper = Hex("F8E8C8");

        public static readonly Color Gold = Hex("E0B45E");
        public static readonly Color GoldDeep = Hex("8A5A22");
        public static readonly Color GoldLight = Hex("F3D394");

        static readonly Color[] TileTextColors =
        {
            Hex("4A3524"), // 2
            Hex("4A3524"), // 4
            Hex("46301C"), // 8
            Hex("FFF4E2"), // 16
            Hex("FFF4E2"), // 32
            Hex("FFF4E2"), // 64
            Hex("FFF8E8"), // 128
            Hex("FFF8E8"), // 256
            Hex("FFF8E8"), // 512
            Hex("FFF8E8"), // 1024
            Hex("FFF8E8"), // 2048
            Hex("FFEED0"), // 4096
            Hex("FFEED0"), // 8192+
        };

        /// <summary>按数值取方块上的数字颜色，与贴图配色对应。</summary>
        public static Color TileTextColor(int value)
        {
            int index = 0;
            int v = value;
            while (v > 2)
            {
                v /= 2;
                index++;
            }
            return TileTextColors[Mathf.Clamp(index, 0, TileTextColors.Length - 1)];
        }

        static Font _fallbackFont;

        /// <summary>
        /// 内置字体兜底。正常情况下不会用到，因为 Resources/Fonts 里有 Kenney Future。
        /// </summary>
        public static Font SystemFallbackFont
        {
            get
            {
                if (_fallbackFont != null) return _fallbackFont;

                _fallbackFont = TryBuiltin("LegacyRuntime.ttf");
                if (_fallbackFont == null) _fallbackFont = TryBuiltin("Arial.ttf");
                if (_fallbackFont == null)
                {
                    try
                    {
                        _fallbackFont = Font.CreateDynamicFontFromOSFont(
                            new[] { "Arial", "Segoe UI", "Microsoft YaHei" }, 64);
                    }
                    catch
                    {
                        _fallbackFont = null;
                    }
                }
                return _fallbackFont;
            }
        }

        static Font TryBuiltin(string name)
        {
            try
            {
                return Resources.GetBuiltinResource<Font>(name);
            }
            catch
            {
                return null;
            }
        }

        public static Color Hex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString("#" + hex, out color)) return color;
            return Color.magenta;
        }

        public static Color WithAlpha(this Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
