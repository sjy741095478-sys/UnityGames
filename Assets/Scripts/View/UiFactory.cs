using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>统一创建 UI 元素，减少样板代码。</summary>
    public static class UiFactory
    {
        public static RectTransform Create(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));

            // 编辑器预览时动态生成的对象一律不写进场景文件
            if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;

            var rt = (RectTransform)go.transform;
            if (parent != null) rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            return rt;
        }

        /// <summary>顶部对齐：锚点与轴心贴父节点上沿，y 表示距顶部多少单位。</summary>
        public static RectTransform Top(string name, Transform parent, float y, float width, float height, float x = 0f)
        {
            var rt = Create(name, parent);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        public static RectTransform TopLeft(string name, Transform parent, float x, float y, float width, float height)
        {
            var rt = Create(name, parent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        public static RectTransform Fill(string name, Transform parent, float inset = 0f)
        {
            var rt = Create(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced = true)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.type = (sliced && sprite != null && sprite.border != Vector4.zero)
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return image;
        }

        public static Text AddText(RectTransform rt, string content, int fontSize, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var text = rt.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = ArtLibrary.Font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            return text;
        }

        /// <summary>在目标正下方插入一张柔和阴影图，并返回阴影节点。</summary>
        /// <summary>
        /// 投影：直接给目标挂 Unity 原生 Shadow 组件。
        /// 原来用「白色柔边贴图 + 深色 tint」凑，形状对不上、四边露出半透明板。
        /// </summary>
        /// <summary>投影：用圆角柔边阴影图，形状跟随目标圆角。</summary>
        public static RectTransform AddSoftShadow(RectTransform target, float grow = 1.0f, float alpha = 1f, bool wide = false)
        {
            if (target == null || target.parent == null) return null;

            var shadow = Create(target.name + "_Shadow", target.parent);
            shadow.anchorMin = target.anchorMin;
            shadow.anchorMax = target.anchorMax;
            shadow.pivot = target.pivot;

            float w = target.sizeDelta.x;
            float h = target.sizeDelta.y;
            shadow.sizeDelta = new Vector2(w * grow, h * grow);
            shadow.anchoredPosition = target.anchoredPosition + new Vector2(0f, -h * 0.055f);
            shadow.SetSiblingIndex(Mathf.Max(0, target.GetSiblingIndex()));

            var image = AddImage(shadow, ArtLibrary.ShadowRound, new Color(1f, 1f, 1f, 0.9f * Mathf.Clamp01(alpha)), false);
            image.raycastTarget = false;
            return shadow;
        }

        public static Shadow AddTextShadow(RectTransform rt, float alpha = 0.55f, float offsetY = -3f)
        {
            if (rt == null) return null;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(0f, offsetY);
            shadow.useGraphicAlpha = true;
            return shadow;
        }

        public static Button Button(Transform parent, string name, string label, Sprite background,
            float width, float height, Color labelColor, int fontSize)
        {
            var rt = Create(name, parent);
            rt.sizeDelta = new Vector2(width, height);

            var image = AddImage(rt, background, Color.white);
            image.raycastTarget = true;

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            var labelRt = Fill(label + "Label", rt);
            AddText(labelRt, label, fontSize, labelColor, TextAnchor.MiddleCenter, FontStyle.Bold);

            HookClickSound(button);
            return button;
        }

        /// <summary>给按钮挂统一点击音（和滑动音是两套不同的音色）。</summary>
        public static void HookClickSound(Button button)
        {
            if (button == null) return;
            button.onClick.AddListener(PlayClickSound);
        }

        static void PlayClickSound()
        {
            var audio = Game2048.Game.AudioManager.Instance;
            if (audio != null) audio.PlayTap();
        }

        public static void DestroyChildren(Transform parent)
        {
            var children = new List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                children.Add(parent.GetChild(i).gameObject);
            }
            for (int i = 0; i < children.Count; i++)
            {
                Object.Destroy(children[i]);
            }
        }
    }
}
