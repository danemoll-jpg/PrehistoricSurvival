using UnityEngine;

namespace Prehistoric
{
    // A seal at its rock. It turns far more tightly than you, but it has to breathe and you do not: after a while under water it goes straight up, and then it hangs still at the surface. Chased, it runs out of air sooner.
    public sealed class Seal : SeaKin
    {
        public enum S { Down, Up, Breathe, Flee } public S State { get; private set; } public bool Eaten { get; private set; } public float Air { get; private set; } = 1; public Vector3 home; public float round = 190; Vector3 goal; float t, zig, scare;
        protected override void Start() { base.Start(); noBreath = true; turnRate = 190; low = 14; New(); } void Set(S s) { State = s; t = 0; } public void Eat() { Eaten = true; Show(false); } public void Back(Vector3 p) { Eaten = false; Show(true); Put(p, Vector3.right); Air = Random.Range(.35f, 1); Set(S.Down); New(); }
        void New() { float a = Random.value * 6.283f, r = Random.Range(MegaLand.I.haulR * 1.5f, round + 60); goal = home + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); goal.y = -Random.Range(70, 170f); goal.y = Mathf.Max(goal.y, River.I.Bed(goal.x, goal.z) + 20); }
        protected override void Update()
        {
            var P = Fluke.I; var R = River.I; if (!P || !R || Eaten) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; scare -= dt; Vector3 me = Middle, you = P.Eye, q = me - you, to = goal; float d = q.magnitude, fast = 34; if (d > 1100) return; bool from = P.Eye.y < me.y - 45 && P.Look.y > .35f; /* from far below it does not see you */ float sees = (State == S.Breathe ? 48 : 74) + 70 * P.Notice; if (from) sees *= .42f;
            if (State != S.Breathe) Air = Mathf.Max(0, Air - dt / (State == S.Flee ? 8 : 17)); if (State is S.Down or S.Breathe && d < sees && scare < 0) { Set(S.Flee); zig = 0; Sfx.At("seal_bark", me, .7f, 260); }
            switch (State)
            {
                case S.Down: if ((goal - me).magnitude < 24 || t > 9) { New(); t = 0; } if (Air <= 0) Set(S.Up); break;
                case S.Up: to = new Vector3(me.x + dir.x * 14, R.level + 20, me.z + dir.z * 14); fast = 46; if (me.y > R.level - 5 * size - 3) { Set(S.Breathe); Blow(); } break;
                case S.Breathe: to = me + Vector3.ProjectOnPlane(dir, Vector3.up); fast = 3; Air = Mathf.Min(1, Air + dt * .24f); if (Air >= .95f) { Set(S.Down); New(); } break;
                case S.Flee: { zig -= dt; if (zig < 0) { zig = Random.Range(.6f, 1.1f); Vector3 o = q.normalized, s = Vector3.Cross(Vector3.up, o) * (Random.value < .5f ? -1 : 1); goal = me + (o + s * Random.Range(.5f, 1.2f) + Vector3.up * Random.Range(-.6f, .2f)).normalized * 90; Vector3 h = goal - home; h.y = 0; if (h.magnitude > round + 130) goal -= h.normalized * 150; } to = goal; fast = d < 110 ? 80 : 56; if (Air <= 0) { scare = 4.2f; Set(S.Up); } else if (d > 190 && t > 2) { Set(S.Down); New(); } break; }
            }
            Vector3 w = (to - me).normalized; { Vector3 h = me - home; h.y = 0; float n = MegaLand.I.haulR + 26; if (h.magnitude < n) w = (w + h.normalized * ((n - h.magnitude) * .12f)).normalized; } Swim(w, fast, dt); body.jawOpen = 0;
        }
    }
}
