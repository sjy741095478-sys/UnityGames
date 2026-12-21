using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 每帧兜底：强制相机占满全屏、背板贴在相机正前方。
    /// 防止场景里其他脚本或初始化顺序把视口改小，导致画面偏右、边上露色。
    /// </summary>
    public sealed class PinballViewportGuard : MonoBehaviour
    {
        Camera _cam;

        void OnGUI()
        {
            var lines = PinballSceneFX.BootLog;
            if (lines == null || lines.Count == 0) return;

            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = Mathf.RoundToInt(Screen.height * 0.014f);
            style.alignment = TextAnchor.LowerRight;
            style.normal.textColor = new Color(1f, 1f, 1f, 0.75f);

            // 先扫一遍：全部正常就直接返回，不构建字符串、不产生分配
            bool anyFail = false;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Contains("FAIL")) { anyFail = true; break; }
            }
            if (!anyFail) return;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Count; i++) sb.Append(lines[i]).Append('\n');

            var rect = new Rect(Screen.width * 0.02f, Screen.height * 0.55f,
                Screen.width * 0.96f, Screen.height * 0.42f);
            GUI.Label(rect, sb.ToString(), style);
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            var full = new Rect(0f, 0f, 1f, 1f);
            if (_cam.rect != full) _cam.rect = full;

        }
    }
}
