using UnityEngine;

namespace Prehistoric
{
    // From the pause page: everything the chapter has told you so far, the newest on top.
    public sealed class Messages : Paint
    {
        static Messages me; static int shut = -1; int top; float held; bool stick, more; public static bool Up => me != null || shut == Time.frameCount;
        public static void Open() { if (me) return; me = new GameObject("Messages").AddComponent<Messages>(); Sfx.Play("pickup", .4f); }
        protected override void Awake() { float per = PerMetre; base.Awake(); PerMetre = per; }
        void OnDestroy() { foreach (var t in new[] { vig, disc, soft, arrow }) Destroy(t); if (me == this) me = null; }
        void Update()
        {
            int y = Pad.Level; var mv = Pad.Move; if (mv.magnitude < .4f) { stick = false; held = 0; } else if (mv.magnitude > .6f) { held += Time.unscaledDeltaTime; if (!stick || held > .4f) { if (stick) held -= .12f; stick = true; y = (int)Mathf.Sign(mv.y); } }
            if (y > 0 && top > 0 || y < 0 && more) { top -= y; Sfx.Play("pickup", .3f); } if (Pad.Back || Pad.Use || Pad.Pause) { shut = Time.frameCount; me = null; Destroy(gameObject); }
        }
        void OnGUI()
        {
            GUI.depth = -100; if (Event.current.type != EventType.Repaint) return; float W = Begin(), H = 1080, x = W / 2 - 640, y = 130; Box(new Rect(0, 0, W, H), new Color(.035f, .045f, .04f)); small.alignment = TextAnchor.MiddleCenter; Text(new Rect(W / 2 - 600, 40, 1200, 60), "What you have been told", big, new Color(1, .88f, .55f));
            var L = Words.Log; if (L.Count == 0) Text(new Rect(W / 2 - 600, 300, 1200, 60), "Nothing yet.", mid, Cream); mid.alignment = TextAnchor.MiddleLeft; more = false;
            for (int i = L.Count - 1 - top; i >= 0; i--) { float h = mid.CalcHeight(new GUIContent(L[i].s), 1240); if (y + h > H - 110 && i < L.Count - 1 - top) { more = true; break; } Box(new Rect(x, y + h / 2 - 5, 10, 10), new Color(1, .84f, .52f), disc); Text(new Rect(x + 36, y, 1240, h), L[i].s, mid, i == L.Count - 1 ? Color.white : Cream); y += h + 20; }
            mid.alignment = TextAnchor.MiddleCenter; if (top > 0) Point(new Vector2(x + 1310, 150), -90, -11, 24, Cream); if (more) Point(new Vector2(x + 1310, H - 130), 90, -11, 24, Cream);
            Text(new Rect(W / 2 - 600, H - 66, 1200, 36), $"{(more || top > 0 ? Pad.N("Left stick or D-pad", "Up, down") + ": older and newer        " : "")}{Pad.N("B", "Esc")}: back", small, new Color(.76f, .73f, .66f)); small.alignment = TextAnchor.MiddleLeft;
        }
    }
}
