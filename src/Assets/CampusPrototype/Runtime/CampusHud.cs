using UnityEngine;

namespace HocKyDauTien.Prototype
{
    public sealed class CampusHud : MonoBehaviour
    {
        public CampusPlayer player;
        public CampusCamera view;
        GUIStyle title, subtitle, hint, button, tagStyle;
        Font font;

        void InitializeStyles()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 24);
            title = new GUIStyle(GUI.skin.label) { font = font, fontSize = 23, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0.96f, 0.94f, 0.86f);
            subtitle = new GUIStyle(title) { fontSize = 13, fontStyle = FontStyle.Normal };
            subtitle.normal.textColor = new Color(0.76f, 0.83f, 0.72f);
            hint = new GUIStyle(subtitle) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            hint.normal.textColor = new Color(0.96f, 0.94f, 0.86f);
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 13, padding = new RectOffset(12, 12, 8, 8) };
            tagStyle = new GUIStyle(hint) { fontSize = 12, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            if (player == null || view == null) return;
            if (title == null) InitializeStyles();
            float scale = Mathf.Clamp(Screen.width / 1440f, 0.7f, 1.4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            Panel(new Rect(24, 22, 356, 78));
            GUI.Label(new Rect(42, 31, 330, 35), "HỌC KỲ ĐẦU TIÊN", title);
            GUI.Label(new Rect(43, 66, 330, 24), "Cơ sở Đông Hòa · 32-bit Hi-Bit", subtitle);
            Panel(new Rect(width - 472, 22, 448, 56));
            if (GUI.Button(new Rect(width - 462, 32, 138, 34), view.overview ? "F  ·  Đi theo" : "F  ·  Toàn cảnh", button)) view.ToggleOverview();
            if (GUI.Button(new Rect(width - 316, 32, 138, 34), view.dioramaPerspective ? "V  ·  2.5D" : "V  ·  32-bit", button)) view.TogglePerspective();
            if (GUI.Button(new Rect(width - 170, 32, 136, 34), "R  ·  Về cổng", button)) player.ResetToEntrance();
            Panel(new Rect((width - 890) / 2, height - 66, 890, 42));
            GUI.Label(new Rect((width - 880) / 2, height - 65, 880, 40), "WASD / Mũi tên · Đi lại      Shift · Chạy nhanh      F · Toàn cảnh      V · 32-bit / 2.5D      R · Về cổng      Esc · Tạm dừng", hint);
            if (view.overview)
            {
                Landmark(new Vector2(-30.5f, 0.0f), "TÒA B", scale);
                Landmark(new Vector2(-19.0f, 0.0f), "TÒA C · THƯ VIỆN", scale);
                Landmark(new Vector2(-7.5f, 11.2f), "CĂN-TIN", scale);
                Landmark(new Vector2(4.0f, 12.6f), "TÒA B4.2", scale);
                Landmark(new Vector2(16.8f, 2.0f), "VƯỜN ĐIỀU", scale);
                Landmark(new Vector2(24.8f, -1.4f), "HỒ TRUNG TÂM", scale);
                Landmark(new Vector2(24.8f, 11.2f), "NHÀ THỂ DỤC", scale);
                Landmark(new Vector2(28.5f, -18.2f), "NHÀ ĐIỀU HÀNH", scale);
            }
            if (player.Paused)
            {
                Panel(new Rect(width / 2 - 150, height / 2 - 65, 300, 130));
                GUI.Label(new Rect(width / 2 - 140, height / 2 - 48, 280, 30), "ĐANG TẠM DỪNG", hint);
                if (GUI.Button(new Rect(width / 2 - 90, height / 2, 180, 38), "Tiếp tục", button)) player.SetPaused(false);
            }
            GUI.matrix = Matrix4x4.identity;
        }

        void Landmark(Vector2 world, string text, float scale)
        {
            var point = view.GetComponent<Camera>().WorldToScreenPoint(world);
            var rect = new Rect(point.x / scale - 68, (Screen.height - point.y) / scale + 6, 136, 24);
            Panel(rect);
            GUI.Label(rect, text, tagStyle);
        }

        static void Panel(Rect rect)
        {
            var previous = GUI.color;
            GUI.color = new Color(0.12f, 0.19f, 0.16f, 0.91f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
