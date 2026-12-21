using UnityEngine;

namespace Game2048.View
{
    /// <summary>
    /// 竖屏布局计算。比例参照参考图：顶栏约在 16% 高度处，
    /// 信息栏紧随其后，棋盘占屏幕宽度的 74%，
    /// 主按钮与提示位于棋盘下方并和棋盘同宽。
    /// 所有尺寸都以画布宽度为基准推导，长屏短屏都能得到一致的视觉比例。
    /// </summary>
    public struct LayoutPlan
    {
        public float Board;
        public float ContentWidth;
        public float ContentHeight;

        public float TopBarY;
        public float TopBarHeight;
        public float TopBarWidth;

        public float InfoY;
        public float InfoHeight;
        public float InfoCardWidth;
        public float InfoCardGap;

        public float BoardY;

        public float ButtonY;
        public float ButtonHeight;
        public float ButtonGap;

        public float HintY;
        public float HintHeight;

        public float TitleFontSize;
        public float InfoValueFontSize;
        public float InfoLabelFontSize;
        public float ButtonFontSize;
        public float HintFontSize;

        public static LayoutPlan Compute(float canvasWidth, float canvasHeight)
        {
            var plan = new LayoutPlan();

            float margin = canvasWidth * 0.05f;
            float board = canvasWidth * 0.74f;

            float topBarH = canvasWidth * 0.128f;
            float infoH = canvasWidth * 0.116f;
            float buttonH = canvasWidth * 0.100f;
            float hintH = canvasWidth * 0.048f;

            float gapTopInfo = canvasWidth * 0.089f;
            float gapInfoBoard = canvasWidth * 0.095f;
            float gapBoardButton = canvasWidth * 0.093f;
            float gapButtonHint = canvasWidth * 0.065f;

            float total = topBarH + gapTopInfo + infoH + gapInfoBoard + board
                        + gapBoardButton + buttonH + gapButtonHint + hintH;

            // 多出来的高度按参考图的比例分布：上方略多于下方
            float free = Mathf.Max(0f, canvasHeight - total);
            float padTop = free * 0.56f;

            float cursor = padTop;

            plan.TopBarY = cursor;
            plan.TopBarHeight = topBarH;
            plan.TopBarWidth = canvasWidth - margin * 2f;
            cursor += topBarH + gapTopInfo;

            plan.InfoY = cursor;
            plan.InfoHeight = infoH;
            cursor += infoH + gapInfoBoard;

            plan.BoardY = cursor;
            cursor += board + gapBoardButton;

            plan.ButtonY = cursor;
            plan.ButtonHeight = buttonH;
            cursor += buttonH + gapButtonHint;

            plan.HintY = cursor;
            plan.HintHeight = hintH;

            plan.Board = board;
            plan.ContentWidth = canvasWidth - margin * 2f;
            plan.ContentHeight = Mathf.Max(canvasHeight, cursor + hintH + free * 0.44f);

            plan.InfoCardGap = board * 0.018f;
            plan.InfoCardWidth = (board - plan.InfoCardGap * 2f) / 3f;
            plan.ButtonGap = board * 0.03f;

            plan.TitleFontSize = Mathf.RoundToInt(canvasWidth * 0.098f);
            plan.InfoValueFontSize = Mathf.RoundToInt(canvasWidth * 0.062f);
            plan.InfoLabelFontSize = Mathf.RoundToInt(canvasWidth * 0.034f);
            plan.ButtonFontSize = Mathf.RoundToInt(canvasWidth * 0.040f);
            plan.HintFontSize = Mathf.RoundToInt(canvasWidth * 0.034f);

            return plan;
        }
    }
}
