using System.Collections.Generic;
using UnityEngine;

namespace Game2048.View
{
    /// <summary>
    /// 统一从 Resources/Art 与 Resources/Fonts 读取美术资源。
    /// 所有方块、按钮、面板、logo 徽章都是真实的 PNG 贴图与 TTF 字体，
    /// 运行时不生成任何图形。
    /// </summary>
    public static class ArtLibrary
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Font _font;
        static Font _fontNarrow;
        static Font _fontDisplay;
        static Font _fontTile;
        static Sprite[] _backgrounds;
        static AudioClip _music;

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            Sprite sprite;
            if (Cache.TryGetValue(name, out sprite)) return sprite;

            // 优先按 Texture2D 加载再包成 Sprite：
            // 这样不依赖贴图的导入类型是 Sprite 还是 Default，新建的图立刻可用。
            var texture = Resources.Load<Texture2D>("Art/" + name);
            if (texture != null)
            {
                sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
            }
            else
            {
                sprite = Resources.Load<Sprite>("Art/" + name);
            }

            if (sprite == null)
            {
                Debug.LogWarning("[2048] 缺少贴图资源: Resources/Art/" + name);
            }

            // 只缓存成功的：首次加载时贴图可能还没导入完，缓存 null 会永久拿不到
            if (sprite != null) Cache[name] = sprite;
            return sprite;
        }

        public static Sprite Board { get { return Get("panel_board"); } }
        public static Sprite Cell { get { return Get("cell_empty"); } }
        public static Sprite CardStatDark { get { return Get("card_stat_dark"); } }
        public static Sprite CardStatDeep { get { return Get("card_stat_deep"); } }
        public static Sprite CardModal { get { return Get("card_modal"); } }
        public static Sprite CardTall { get { return Get("card_tall"); } }
        public static Sprite ButtonGold { get { return Get("button_gold"); } }
        public static Sprite ButtonGoldSmall { get { return Get("button_gold_small"); } }
        public static Sprite ButtonDark { get { return Get("button_dark"); } }
        public static Sprite ButtonGhost { get { return Get("button_ghost"); } }
        public static Sprite Badge { get { return Get("badge_gold"); } }

        public static Sprite BtnPause { get { return Get("btn_pause"); } }
        public static Sprite BtnPlay { get { return Get("btn_play"); } }
        public static Sprite BtnSettings { get { return Get("btn_settings"); } }
        public static Sprite BtnMusic { get { return Get("btn_music"); } }
        public static Sprite BtnSoundOn { get { return Get("btn_sound_on"); } }
        public static Sprite BtnSoundOff { get { return Get("btn_sound_off"); } }
        public static Sprite BtnBack { get { return Get("btn_back"); } }

        public static Sprite CardHome { get { return Get("card_home"); } }

        /// <summary>2048 入口的暗金星空底板。</summary>
        public static Sprite Card2048 { get { return Get("card_2048"); } }
        /// <summary>2048 入口的 2x2 方块缩略图。</summary>
        public static Sprite Thumb2048 { get { return Get("thumb_2048"); } }
        public static Sprite CardLocked { get { return Get("card_locked"); } }
        public static Sprite ThumbLocked { get { return Get("thumb_locked"); } }
        /// <summary>弹球卡的赛博朋克底板。</summary>
        public static Sprite CardPinball { get { return Get("card_pinball"); } }
        /// <summary>弹球缩略图的霓虹边框。</summary>
        public static Sprite ThumbFrame { get { return Get("thumb_frame_cyber"); } }
        public static Sprite CardHomeLocked { get { return Get("card_home_locked"); } }
        public static Sprite Shadow { get { return Get("shadow_soft"); } }

        /// <summary>圆角柔边阴影：形状跟随方块/卡片，不会露出方形边。</summary>
        public static Sprite ShadowRound { get { return Get("shadow_round"); } }
        public static Sprite ShadowWide { get { return Get("shadow_wide"); } }

        /// <summary>白色柔光，用于合并闪光与扩散光环。</summary>
        public static Sprite GlowWhite { get { return Get("glow_white"); } }
        public static Sprite Glow { get { return Get("bg_glow"); } }

        /// <summary>框架首页固定背景，不参与游戏内的风景轮换。</summary>
        public static Sprite HomeBackground { get { return Get("home_bg"); } }

        /// <summary>「俊雨 Game」字标，透明底，可直接当图片用。</summary>
        public static Sprite LogoJunYu { get { return Get("logo_junyu"); } }

        /// <summary>弹球台模块的卡片缩略图。</summary>
        public static Sprite ThumbPinball { get { return Get("thumb_pinball_v2"); } }

        /// <summary>按数值取方块贴图，超出 8192 时复用最高一档。</summary>
        public static Sprite Tile(int value)
        {
            int level = value;
            if (level < 2) level = 2;
            if (level > 8192) level = 8192;

            var sprite = Get("tile_" + level);
            if (sprite == null) sprite = Get("tile_2");
            return sprite;
        }

        /// <summary>
        /// 风景背景图。按 bg_1、bg_2… 连续编号，加载到第一张缺失为止，
        /// 因此往 Resources/Art 里加一张 bg_7.jpg 就会自动参与轮换。
        /// </summary>
        public static Sprite[] Backgrounds
        {
            get
            {
                if (_backgrounds != null) return _backgrounds;

                var list = new List<Sprite>(8);
                for (int i = 1; i <= 24; i++)
                {
                    var sprite = Resources.Load<Sprite>("Art/bg_" + i);
                    if (sprite == null) break;
                    list.Add(sprite);
                }

                _backgrounds = list.ToArray();
                return _backgrounds;
            }
        }

        public static AudioClip Music
        {
            get
            {
                if (_music == null) _music = Resources.Load<AudioClip>("Audio/bgm");
                return _music;
            }
        }

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    // 宋体风格的标题与中文，接近参考图的雕版质感
                    _font = Resources.Load<Font>("Fonts/NotoSerifSC-Bold");
                    if (_font == null) _font = Resources.Load<Font>("Fonts/SourceHanSansCN-Bold");
                    if (_font == null) _font = Resources.Load<Font>("Fonts/KenneyFuture");
                    if (_font == null) _font = UiTheme.SystemFallbackFont;
                }
                return _font;
            }
        }

        public static Font NarrowFont
        {
            get
            {
                if (_fontNarrow == null)
                {
                    _fontNarrow = Resources.Load<Font>("Fonts/NotoSerifSC-Bold");
                    if (_fontNarrow == null) _fontNarrow = Resources.Load<Font>("Fonts/SourceHanSansCN-Bold");
                    if (_fontNarrow == null) _fontNarrow = Font;
                }
                return _fontNarrow;
            }
        }

        /// <summary>数字大标题与分数用的衬线数字（Gelasio = Georgia 风格）。</summary>
        public static Font DisplayFont
        {
            get
            {
                if (_fontDisplay == null)
                {
                    _fontDisplay = Resources.Load<Font>("Fonts/Gelasio-Bold");
                    if (_fontDisplay == null) _fontDisplay = Font;
                }
                return _fontDisplay;
            }
        }

        /// <summary>方块数字用的 Times 风格衬线体。</summary>
        public static Font TileFont
        {
            get
            {
                if (_fontTile == null)
                {
                    _fontTile = Resources.Load<Font>("Fonts/Tinos-Bold");
                    if (_fontTile == null) _fontTile = DisplayFont;
                }
                return _fontTile;
            }
        }

        /// <summary>Resources 加载失败时清空缓存，方便在编辑器里热重载资源。</summary>
        public static void ClearCache()
        {
            Cache.Clear();
            _font = null;
            _fontNarrow = null;
            _fontDisplay = null;
            _fontTile = null;
            _backgrounds = null;
            _music = null;
        }
    }
}
