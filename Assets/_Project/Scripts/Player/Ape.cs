using UnityEngine;

namespace Prehistoric
{
    // The early ape: heavy, no tail, strong hands. On wide limbs it walks on all fours (Climber, seven times the size). Each trigger is a hand: hold it, and that hand takes the bark you look at, or the first it can reach.
    // Hanging by the hands you swing with the left stick, look up and push forward to pull yourself up, and let go to drop. Thin branches (Limber) bend under you.
    public sealed class Ape : Climber
    {
        public static new Ape I { get; private set; } public const float Size = 7.5f, Arm = 7.2f, Reach = 11.5f, Chest = 3.6f, Save = 24; /* in a fall you can throw yourself this far to catch something */ public System.Action<int> Gripped, Slipped; public System.Action Pulled; public float Strength = 1; public int Grips { get; private set; }
        public struct Hand { public bool on, wants; public Transform t; public Vector3 at, n; public Limber limb; public float rope, since; public bool block; /* let go: the trigger has to come up first */ public Vector3 P => t ? t.TransformPoint(at) : at; public Vector3 N => t ? t.TransformDirection(n) : n; }
        public readonly Hand[] hand = new Hand[2]; public bool Holding => hand[0].on || hand[1].on; public bool Hanging => !Grounded && Holding; public bool Mounting => mount > 0; public Limber Under { get; private set; }
        /// <summary>Where a hand would go now.</summary>
        public bool HasSpot { get; private set; } public Vector3 Spot { get; private set; } public Vector3 SpotN { get; private set; } Transform spotT; Limber spotL; public static readonly System.Collections.Generic.List<Limber> limbers = new System.Collections.Generic.List<Limber>();
        Vector3 bow; float mount, tired; Vector3 mFrom, mTo, mN, seatAt; Transform seat, mOn; static readonly RaycastHit[] hits = new RaycastHit[16];
        protected override float Tall => .42f; protected override float EyeAt => .73f; protected override float EyeFwd => .20f;
        protected override bool Balances => false; protected override bool Exact => !Before; protected override bool Guides => false; /* it has its own ways, see below */
        protected override void Awake() { S = Size; base.Awake(); I = this; if (Chapters.ApeGift == 0) Strength = 1.4f; walk = 15; run = 38; gravity = 62; jumpUp = 21; jumpOut = 21; Pad.Hands = true; limbers.Clear(); limbers.AddRange(FindObjectsByType<Limber>()); }
        void OnDestroy() => Pad.Hands = false;
        public new void Place(Vector3 p, Vector3 fwd) { Release(0); Release(1); mount = 0; seat = null; base.Place(p, fwd); }
        /// <summary>Knocked off its feet.</summary>
        public void Push(Vector3 v) { Release(0); Release(1); mount = 0; Grounded = false; seat = null; Under = null; air = 0; grabWait = .25f; transform.position += Vector3.up * 1.5f; vel = v; }
        public Vector3 Heart => transform.position + smoothUp * Chest;
        public void Release(int i) { hand[i].on = false; hand[i].wants = false; hand[i].block = true; }
        public void LoseGrip() { for (int i = 0; i < 2; i++) if (hand[i].on) { Release(i); Slipped?.Invoke(i); } tired = 1.2f; }

        protected override void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f); if (dt <= 0) return; if (Grounded && seat) { Vector3 d = seat.TransformPoint(seatAt) - transform.position; if (d.sqrMagnitude < 25) transform.position += d; }
            tired -= dt; Seek(); if (CanStep) { var c = spotT.GetComponentInChildren<CapsuleCollider>(); Keep(c ? c.transform : spotT, Spot + Vector3.up * (c ? c.radius : .3f), Vector3.up); } else if (CanCross) Keep(spotT, Spot, SpotN); for (int i = 0; i < 2; i++) Fingers(i, !Locked && tired <= 0 && (i == 0 ? Pad.Left : Pad.Right), dt);
            if (Grounded && Up.y < -.3f && !Holding && Stamina < .03f) { Grounded = false; air = 0; vel = Up * 6; }
            on = null; bool was = Grounded; base.Update(); if (Grounded && Up.y < -.3f) Stamina = Mathf.Max(0, Stamina - dt * .20f); // clinging under a limb is work; a trunk always holds you, so that a tired ape can still get away
            if (Grounded && was && Holding) Tether();
            if (Grounded && on) { seat = on; seatAt = seat.InverseTransformPoint(transform.position); } else if (!Grounded) seat = null; Under = Grounded && seat ? seat.GetComponentInParent<Limber>() : null;
            if (!Before && Grounded && !Under && Ground != "litter" && Woods.I) { Vector3 fl = Woods.Floor(transform.position); if (transform.position.y < fl.y - 1.2f) { Turn(Quaternion.FromToRotation(Up, Vector3.up)); transform.position = fl; Ground = "litter"; seat = null; vel = Vector3.zero; } } /* down a root, and never on under the ground */
            if (!Foot(dt)) Clamber(dt);
            // where the weight goes: on the feet, or shared by the hands
            if (Under) Under.Load(transform.position, Holding ? .55f : 1); int n = (hand[0].on ? 1 : 0) + (hand[1].on ? 1 : 0); if (!Grounded) foreach (var h in hand) if (h.on && h.limb) h.limb.Load(h.P, 1f / n);
        }

        // ---------------------------------------------------------------- on a wide limb
        float across1; /// <summary>A limb is round: without this the feet drift down its side, and the view and the steering turn with them. Going along it you stay on top; over its side only when you keep pushing that way.</summary>
        protected override Vector3 Balance(Vector3 want, float dt)
        {
            OnLimb = false; if (Before || Ground == "litter" || Holding || !Woods.I || !Woods.I.Limb(transform.position, out _, out var ax, out var tp) || Mathf.Abs(Vector3.Dot(Up, ax)) > .6f) { across1 = 0; return want; } float high = Vector3.Dot(Up, tp); if (high < .1f) return want; /* hanging on below is allowed: the eagle cannot reach you there */
            OnLimb = true; axis = ax; top = tp; Vector3 al = Vector3.ProjectOnPlane(ax, Up).normalized, side = Vector3.Cross(al, Up).normalized; if (Vector3.Dot(side, tp) < 0) side = -side; float all = want.magnitude, s = Vector3.Dot(want, side), off = Vector3.Angle(Up, tp), k = Mathf.Clamp01((off - 6) / 24);
            if (all < 1) { across1 = 0; return off > 25 ? side * (walk * .4f * k) : want; } if (Mathf.Abs(s) > .8f * all) { across1 += dt; if (s > 0 || across1 > .45f) return want; return want - side * (s * Mathf.Clamp01((.9f - high) / .2f)); }
            across1 = 0; Vector3 go = al * (Mathf.Sign(Vector3.Dot(want, al)) * all); return Vector3.Lerp(want, go, .75f) - side * (Mathf.Min(s, 0) * .25f) + side * (all * .6f * k);
        }

        // ---------------------------------------------------------------- up a trunk
        /// <summary>Is there free air all the way from a to b? Bark has only one side for a ray, so both ways are looked along.</summary>
        public static bool Before; /* for a test that compares: without the two checks of 0.33 */ static bool Clear(Vector3 a, Vector3 b) => Before || !Physics.Linecast(a, b, ~(1 << 2), QueryTriggerInteraction.Ignore) && !Physics.Linecast(b, a, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float foot; /// <summary>On the ground, walking up to a trunk: both hands on the bark in front of you, and up. Never round it or past it.</summary>
        bool Foot(float dt)
        {
            Vector2 mv = Locked ? Vector2.zero : Pad.Move; if (Before || !Grounded || Holding || mount > 0 || mv.magnitude < .5f || !Woods.I || Ground != "litter" && (Up.y < .55f || transform.position.y > Woods.Floor(transform.position).y + 9) /* the roots are still the ground */) { foot = 0; return false; }
            Vector3 f = Vector3.ProjectOnPlane(Fwd, Vector3.up).normalized, d = (f * mv.y + Vector3.Cross(Vector3.up, f) * mv.x).normalized, p = transform.position; Vector3 sd = Vector3.Cross(Vector3.up, d) * 3; if (!Bark(p + Vector3.up * 3.4f, d, 6.5f, out var h) && !Bark(p + Vector3.up * 3.4f + sd, d, 6.5f, out h) && !Bark(p + Vector3.up * 3.4f - sd, d, 6.5f, out h)) /* as wide as its shoulders */ { foot = 0; return false; } if ((foot += dt) < .12f) return false; Vector3 into = -Vector3.ProjectOnPlane(h.normal, Vector3.up).normalized;
            for (float up = 9; up > 4; up -= 1.6f) { Vector3 o = p + Vector3.up * up; if (Clear(p + Vector3.up * 3.4f, o) && Bark(o, into, 13, out var g) && Clear(o, g.point + g.normal * .5f)) { h = g; break; } }
            foot = 0; GoTo(h); across = true; Grounded = false; seat = null; Climbs++; return true;
        }
        bool Bark(Vector3 o, Vector3 d, float l, out RaycastHit h) => Physics.SphereCast(o, .5f, d, out h, l, mask, QueryTriggerInteraction.Ignore) && Name(h) != "litter" && h.normal.y < .75f && h.normal.y > -.5f && Vector3.Dot(h.normal, d) < -.35f && !h.collider.GetComponentInParent<Limber>() && h.collider.bounds.size.y > 12; public int Climbs { get; private set; }

        // ---------------------------------------------------------------- on a thin branch
        /// <summary>A thin branch is a path: you go along it and cannot slip off its side. At the thin end the feet step over to whatever is near enough.</summary>
        protected override void Crawl(float dt)
        {
            var l = Under; if (!l || l.Broken) { base.Crawl(dt); return; } Vector3 p = transform.position; float a = l.Along(p, out var q); var piece = l.Piece(p); Vector3 z = piece.forward; float go = Vector3.Dot(vel, z); if (Speed > 1 && Mathf.Abs(go) < Speed * .45f) go = 0; /* pushing across it does nothing */ else if (Speed > 1) go = Mathf.Sign(go) * Speed;
            go *= Mathf.Lerp(1, .55f, a); float na = l.Along(q + z * (go * dt), out var nq); if (!seat) { base.Crawl(dt); return; }
            var np = l.Piece(nq); Vector3 up = Vector3.ProjectOnPlane(Vector3.up, np.forward).normalized; if (up.sqrMagnitude < .5f) up = Up; Turn(Quaternion.FromToRotation(Up, Vector3.Slerp(Up, up, 1 - Mathf.Exp(-dt * 14)))); var c = np.GetComponentInChildren<CapsuleCollider>(); transform.position = nq + up * (c ? c.radius : .3f); on = c ? c.transform : np; Ground = "bark"; vel = z * go + Vector3.zero; Speed = Mathf.Abs(go);
            Vector2 mv = Locked ? Vector2.zero : Pad.Move; Vector3 push = Vector3.ProjectOnPlane(cam.transform.forward * mv.y + cam.transform.right * mv.x, Vector3.up); offWay = mv.magnitude > .5f && (Mathf.Abs(go) < 1 || a < .05f && go < 0) ? offWay + dt : 0;
            if (na > .86f && go > .5f) StepOver(nq, z); else if (offWay > .3f && push.sqrMagnitude > .05f) { offWay = .1f; StepOver(nq, push, 3); } // along it, or off to the side on to what is near
        }
        void StepOver(Vector3 tip, Vector3 z, int k0 = 1)
        {
            if (Holding || Under && Under == Stay) return; Vector3 f = Vector3.ProjectOnPlane(z, Vector3.up).normalized; for (int k = k0; k <= 11; k++) for (int s = 0; s < 5; s++)
            {
                Vector3 o = tip + Quaternion.AngleAxis((s + 1) / 2 * (s % 2 == 0 ? 26 : -26), Vector3.up) * f * (k * 1.0f) + Vector3.up * 8; if (!Physics.SphereCast(o, .5f, Vector3.down, out var h, 15, mask, QueryTriggerInteraction.Ignore) || h.normal.y < .5f || h.distance < .1f || Name(h) == "litter" || h.collider.GetComponentInParent<Limber>() == Under) continue; if (Physics.CheckSphere(h.point + Vector3.up * 3.4f, 1.4f, mask, QueryTriggerInteraction.Ignore)) continue; GoTo(h); Grounded = false; Under = null; seat = null; return;
            }
        }
        public Limber Stay; /* on this one you stop at the thin end: somebody needs you there */ float stuckT, noGo, offWay, cameT; Vector3 wasAt, cameFrom; bool across; public int Clambers { get; private set; }
        /// <summary>Where a limb meets the trunk, or over a bump: when pushing on brings you nowhere, the hands find the next bark and pull you over.</summary>
        void Clamber(float dt)
        {
            Vector2 mv = Locked ? Vector2.zero : Pad.Move; if (!Grounded || Under || Holding || mount > 0 || mv.magnitude < .5f) { noGo = stuckT = 0; wasAt = transform.position; return; } if ((transform.position - wasAt).magnitude > 1.6f) { wasAt = transform.position; noGo = stuckT = 0; } if ((noGo += dt) < .28f) return; noGo = 0; bool hard = (stuckT += .28f) > .8f; /* nothing helped so far: reach further, and squeeze */
            Vector3 f = Vector3.ProjectOnPlane(Fwd, Up).normalized, r = Vector3.Cross(Up, f), d = (f * mv.y + r * mv.x).normalized, p = transform.position; float look = Vector3.Dot(cam.transform.forward, Up); RaycastHit h;
            bool Try(Vector3 o, Vector3 dir, float l, float more) { if (!Clear(p + Up * 2.4f, o) /* never from inside the wood, or from behind it */) { h = default; return false; } if (!Physics.SphereCast(o, .5f, dir, out h, l, mask, QueryTriggerInteraction.Ignore) || Vector3.Angle(h.normal, Up) < 12 && (h.point - p).magnitude < 2.5f) return false; if (more > 0) { Vector3 g = Vector3.ProjectOnPlane(Up * Mathf.Sign(look + .3f) + d * .3f, h.normal).normalized; if (Physics.SphereCast(h.point + g * more + h.normal * 2.5f, .5f, -h.normal, out var h2, 5, mask, QueryTriggerInteraction.Ignore) && Vector3.Angle(h2.normal, h.normal) < 60) h = h2; } if ((h.point - p).magnitude < 1.7f || !hard && Time.time - cameT < 4 && (h.point - cameFrom).magnitude < 2.6f /* not straight back again */ || Physics.CheckSphere(h.point + h.normal * 2.6f, hard ? .3f : .9f, mask, QueryTriggerInteraction.Ignore) || !Way(p, h.point, h.normal)) return false; cameFrom = p; cameT = Time.time; GoTo(h); across = true; Grounded = false; seat = null; Clambers++; return true; }
            for (int s = 0; s < (hard ? 9 : 5); s++) { Vector3 e = Quaternion.AngleAxis((s + 1) / 2 * (s % 2 == 0 ? 24 : -24), Up) * d; if (hard && (Try(p + Up * 3, e, 11, 4) || Try(p + Up * 3, (e + Up * .8f).normalized, 11, 3))) return; if (Try(p + Up * 2.4f, e, 6.5f, 3) || Try(p + Up * 2.4f, e, 6.5f, 0) || Try(p + Up * 4.2f, e, 7.5f, 1.5f) || Try(p + Up * 3.2f + e * 4.5f, -Up, 9, 0) || Try(p - Up * 2.5f + e * 4.5f, -e, 6, 0)) return; }
            for (int s = 0; s < 3; s++) { Vector3 e = Quaternion.AngleAxis((s + 1) / 2 * (s % 2 == 0 ? 24 : -24), Up) * d; for (float w = 3.5f; w < 11; w += 1.5f) if (Try(p + Up * 4 + e * w, -Up, 15, 0)) return; } // a gap an arm can reach across
        }
        /// <summary>The body can get there without going through anything: straight, or in a bow over an edge.</summary>
        bool Way(Vector3 p, Vector3 q, Vector3 n) { Vector3 a = p + Up * 2.4f, b = q + n * 2.4f; if (Clear(a, b)) return true; Vector3 m = (a + b) / 2 + (Up + n).normalized * 4.5f; return Clear(a, m) && Clear(m, b); }
        void GoTo(RaycastHit h) => GoTo(h.collider.transform, h.point, h.normal);
        void GoTo(Transform t, Vector3 pt, Vector3 nn) { across = false; bow = (Up + nn).normalized; mount = 1; mFrom = transform.position; mOn = t; mTo = mOn.InverseTransformPoint(pt); mN = nn; Pulled?.Invoke(); }

        // ---------------------------------------------------------------- the hands
        /// <summary>Out on a thin branch, not only on the thick end of it.</summary>
        public bool OnThin => Under && Under.Along(transform.position, out _) > .15f; Transform kT; Vector3 kP, kN; float kTime = -9; /* the step over that was offered last: the eye wanders off the mark just as you press, and a leap into the air is not what you asked for */ void Keep(Transform t, Vector3 p, Vector3 n) { kT = t; kP = t.InverseTransformPoint(p); kN = n; kTime = Time.time; } static Transform TreeOf(Transform t) { while (t && t.parent && t.parent.name != "Trees") t = t.parent; return t; }
        /// <summary>The jump button would take you across to the limb of another tree you look at.</summary>
        public bool CanCross => Grounded && !Holding && mount <= 0 && HasSpot && !spotL && seat && SpotN.y > .5f && Ground != "litter" && (Under || TreeOf(spotT) != TreeOf(seat));
        /// <summary>The jump button would take you on to the thin branch you look at.</summary>
        public bool CanStep => Grounded && !Holding && mount <= 0 && HasSpot && spotL && spotL != Under && !spotL.Broken;
        void Seek()
        {
            HasSpot = false; if (Locked) return; Vector3 e = Eye, f = cam.transform.forward, h0 = Heart; float best = 1e9f;
            foreach (var l in limbers)
            {   // thin branches are easy to miss: take the point nearest to the line of sight
                if (!l || (l.transform.position - e).sqrMagnitude > 110 * 110) continue; for (float t = 2; t < Reach + 2; t += 1.1f) { float a = l.Along(e + f * t, out var q); Vector3 d = q - e; float m = d.magnitude; if ((q - h0).magnitude > Reach || m < 1.4f || a <= 0) continue; float g = Vector3.Angle(f, d); if (g > 24 || g + m * .4f > best) continue; if (Under == l && Grounded && (q - transform.position).magnitude < 4) continue; best = g + m * .4f; HasSpot = true; Spot = q; SpotN = Vector3.up; spotT = l.Piece(q); spotL = l; }
            }
            if (best < 12) return; if (Physics.SphereCast(e, .55f, f, out var h, Reach + 1, mask, QueryTriggerInteraction.Ignore) && Name(h) != "litter" && (h.point - h0).magnitude < Reach) { HasSpot = true; Spot = h.point; SpotN = h.normal; spotT = h.collider.transform; spotL = h.collider.GetComponentInParent<Limber>(); }
            if (HasSpot || Grounded || Holding || mount > 0) return; // falling: a hand held out takes whatever comes past
            Vector3 fl = Vector3.ProjectOnPlane(f, Vector3.up).normalized; best = 1e9f; Vector3 ahead = h0 + vel * .12f; for (int k = 0; k < 24; k++) { Vector3 d = (Quaternion.AngleAxis(k * 45, Vector3.up) * fl + Vector3.up * (k < 8 ? .3f : k < 16 ? -.4f : -1.4f)).normalized; if (Physics.SphereCast(h0, .8f, d, out h, Save, mask, QueryTriggerInteraction.Ignore) && Name(h) != "litter" && h.distance < best) { best = h.distance; HasSpot = true; Spot = h.point; SpotN = h.normal; spotT = h.collider.transform; spotL = h.collider.GetComponentInParent<Limber>(); } }
            foreach (var l in limbers) { if (!l || (l.transform.position - h0).sqrMagnitude > 80 * 80) continue; l.Along(ahead, out var q); float m = (q - h0).magnitude; if (m < Save && m - 5 < best) { best = m - 5; HasSpot = true; Spot = q; SpotN = Vector3.up; spotT = l.Piece(q); spotL = l; } }
        }
        void Fingers(int i, bool press, float dt)
        {
            ref var h = ref hand[i]; if (!press) h.block = false; if (h.block) press = false; h.wants = press; if (!press) { h.on = false; return; } if (h.on) { h.since += dt; if (h.limb && h.limb.Broken && h.limb.Along(h.P, out _) >= .49f) { h.on = false; Slipped?.Invoke(i); } return; }
            if (!HasSpot || mount > 0) return; ref var o = ref hand[1 - i]; if (o.on && (o.P - Spot).magnitude < 1.1f) return; h.on = true; h.since = 0; h.t = spotT; h.at = spotT ? spotT.InverseTransformPoint(Spot) : Spot; h.n = spotT ? spotT.InverseTransformDirection(SpotN) : SpotN; h.limb = spotL; h.rope = Mathf.Clamp((Spot - Heart).magnitude, 2.5f, Grounded ? Reach : Save); Grips++; Gripped?.Invoke(i);
        }
        /// <summary>Standing with a hand held: no further than the arm; a push beyond it swings you off.</summary>
        void Tether()
        {
            for (int i = 0; i < 2; i++) { if (!hand[i].on) continue; Vector3 d = Heart - hand[i].P; float m = d.magnitude; if (m <= Reach) { hand[i].rope = Mathf.Max(m, Arm * .6f); continue; } Vector2 mv = Locked ? Vector2.zero : Pad.Move; if (mv.magnitude > .5f && hand[i].since > .3f) hand[i].on = false; else transform.position -= Vector3.ProjectOnPlane(d.normalized * (m - Reach), Up); }
        }
        /// <summary>From standing: let the feet go and hang.</summary>
        void Hang() { Grounded = false; air = 0; for (int i = 0; i < 2; i++) hand[i].rope = Mathf.Clamp((Heart - hand[i].P).magnitude, 2.5f, Reach); vel = Vel; }
        protected override void Leap(Vector2 mv)
        {
            if (Holding) { Hang(); vel += Fwd * (9 * mv.y) + Vector3.up * 3; return; }
            if (CanStep) { var c = spotT.GetComponentInChildren<CapsuleCollider>(); GoTo(c ? c.transform : spotT, Spot + Vector3.up * (c ? c.radius : .3f), Vector3.up); across = true; Grounded = false; seat = null; Under = null; return; } if (CanCross) { GoTo(spotT, Spot, SpotN); across = true; Grounded = false; seat = null; Under = null; return; } if (!Before && kT && Grounded && !Holding && Time.time - kTime < .45f && (kT.TransformPoint(kP) - transform.position).magnitude < 20) { GoTo(kT, kT.TransformPoint(kP), kN); kTime = -9; across = true; Grounded = false; seat = null; Under = null; return; } base.Leap(mv);
        }

        // ---------------------------------------------------------------- hanging and falling
        protected override void Fly(float dt)
        {
            if (mount > 0) { mount -= dt / (across ? .42f : .62f); float u = 1 - Mathf.Clamp01(mount), a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u * 1.7f)), b = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u * 1.7f - .7f)); Vector3 to = mOn ? mOn.TransformPoint(mTo) : mTo; transform.position = new Vector3(Mathf.Lerp(mFrom.x, to.x, b), Mathf.Lerp(mFrom.y, to.y + .8f, a) - .8f * b, Mathf.Lerp(mFrom.z, to.z, b)); if (across) { float s = Mathf.SmoothStep(0, 1, u); transform.position = Vector3.Lerp(mFrom, to, s) + bow * (Mathf.Sin(s * Mathf.PI) * 1.2f); } Turn(Quaternion.FromToRotation(Up, Vector3.Slerp(Up, mN, 1 - Mathf.Exp(-dt * (across ? 11 : 8))))); /* the way you face turns with you: into the trunk becomes up the trunk */ vel = Vector3.zero; Speed = 0; if (mount <= 0) { mount = 0; on = mOn; Catch(to, mN, "bark"); vel = Vector3.zero; } return; }
            if (!Holding) { base.Fly(dt); return; }
            air = 0; Vector2 mv = Locked ? Vector2.zero : Pad.Move; Up = Vector3.Slerp(Up, Vector3.up, 1 - Mathf.Exp(-dt * 5)); Vector3 up = Vector3.up * Chest, c = transform.position + up, f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, f); int n = (hand[0].on ? 1 : 0) + (hand[1].on ? 1 : 0); float look = cam.transform.forward.y;
            bool pull = mv.y > .4f && look > .12f, down = mv.y < -.4f && look > .12f; Stamina = Mathf.Clamp01(Stamina - dt * (n == 2 ? .022f : .050f) * breath / Strength - (pull ? dt * .05f : 0)); if (Stamina <= 0) { LoseGrip(); return; }
            vel += Vector3.down * (gravity * dt) + (f * (pull || down ? 0 : mv.y) + r * mv.x) * (30 * dt); vel *= 1 - (mv.sqrMagnitude > .1f ? .35f : 1.5f) * dt; Vector3 q = c + vel * dt;
            for (int i = 0; i < 2; i++) if (hand[i].on) { float want = pull ? 2.3f : down ? Arm + 1.5f : Mathf.Min(hand[i].rope, Arm); hand[i].rope = Mathf.MoveTowards(hand[i].rope, want, dt * (hand[i].rope > Reach ? 40 : pull ? 9 : 7)); }
            for (int k = 0; k < 4; k++) for (int i = 0; i < 2; i++) if (hand[i].on) { Vector3 d = q - hand[i].P; float m = d.magnitude; if (m > hand[i].rope) { q -= d * ((m - hand[i].rope) / m * (n == 2 ? .8f : 1)); } }
            { Vector3 nv = (q - c) / dt; vel = Vector3.ClampMagnitude(Vector3.Lerp(vel, nv, .92f), 60); }
            Vector3 go = q - c; float l = go.magnitude; if (l > 1e-4f && Physics.SphereCast(c, 1.5f, go / l, out var h, l + .1f, mask, QueryTriggerInteraction.Ignore)) { q = c + go / l * Mathf.Max(0, h.distance - .1f); vel = Vector3.ProjectOnPlane(vel, h.normal) * .8f; q += Vector3.ProjectOnPlane(go, h.normal) * .5f; }
            transform.position = q - up; Speed = vel.magnitude; if (Pad.Jump && !Locked) { Release(0); Release(1); tired = .25f; vel += f * 12 + Vector3.up * 9; grabWait = .15f; Jumped?.Invoke(); return; }
            // feet find something to stand on, or a pull brings you on top of what you hold
            if (!pull && vel.y < 2 && Speed < 16 && Physics.SphereCast(q, 1.1f, Vector3.down, out h, Chest + .5f, mask, QueryTriggerInteraction.Ignore) && h.normal.y > .5f && mv.sqrMagnitude > .1f) { on = h.collider.transform; Catch(h.point, h.normal, Name(h)); return; }
            if (pull) Mount(q, f);
        }
        void Mount(Vector3 c, Vector3 f)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!hand[i].on || hand[i].rope > 4.2f || (c - hand[i].P).magnitude > 5.2f) continue; Vector3 p = hand[i].P; for (int k = 0; k < 5; k++) { Vector3 o = p + f * (k * .9f - .9f) + Vector3.up * 6.5f; if (!Physics.SphereCast(o, .5f, Vector3.down, out var h, 9, mask, QueryTriggerInteraction.Ignore) || h.normal.y < .55f || h.point.y < p.y - 2.5f || h.point.y > p.y + 4.5f) continue; if (Physics.CheckSphere(h.point + Vector3.up * 3.4f, 1.6f, mask, QueryTriggerInteraction.Ignore)) continue; GoTo(h); Release(0); Release(1); return; }
            }
        }
    }
}
