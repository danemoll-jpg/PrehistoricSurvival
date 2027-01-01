using UnityEngine;

namespace Prehistoric
{
    // Keeps an animal that walks by itself out of trees and rocks. It feels the real bark in front of its nose, at its sides and behind it, so the wide foot of a big tree counts too.
    // Steering round a trunk early on is the business of Round() in the land of each chapter; this is what stops the body when that was not enough.
    public sealed class Bark
    {
        const int Mask = ~(1 << 2); static readonly bool Off = GameArgs.Has("-nobark"); /* for tests: the way it was */
        Vector3 n; float left, side = 1; /// <summary>It touches something, or did a moment ago.</summary>
        public bool Touches => left > 0;
        /// <summary>The place moved out of whatever the body would stand in. Turn it into a height above the ground afterwards.</summary>
        public Vector3 Keep(Animal a, Vector3 me, float yaw, float speed, float dt)
        {
            left -= dt; if (Off) return me; float s = a.transform.lossyScale.x, high = a.HipsRest.y * .7f * s, front = a.HeadRest.z * 1.35f * s, back = Mathf.Abs(a.HipsRest.z) * 1.3f * s, wide = a.HipsRest.y * .4f * s; Vector3 c = me + Vector3.up * high, f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, r = new Vector3(f.z, 0, -f.x), push = Vector3.zero;
            void Feel(Vector3 d, float l) { if (!Physics.Raycast(c, d, out var h, l, Mask, QueryTriggerInteraction.Ignore) || h.normal.y > .65f || h.collider.transform.IsChildOf(a.transform)) return; Vector3 q = new Vector3(h.normal.x, 0, h.normal.z); if (q.sqrMagnitude < .01f) return; q.Normalize(); float x = (l - h.distance) * Mathf.Max(.3f, -Vector3.Dot(d, q)) - Vector3.Dot(push, q); if (x > 0) push += q * x; }
            Feel(f, front); /* tall animals: branches at the height of the head */ if (a.HeadRest.y * s > 18) { Vector3 low = c; c = me + Vector3.up * (a.HeadRest.y * .9f * s); Feel(f, front * 1.1f); Feel((f + r * .4f).normalized, front); Feel((f - r * .4f).normalized, front); c = low; } Feel((f + r * .4f).normalized, front * .9f); Feel((f - r * .4f).normalized, front * .9f); Feel(r, wide); Feel(-r, wide); Feel(-f, back);
            if (push.sqrMagnitude < 1e-6f) return me; if (left <= 0) side = 0; n = push.normalized; left = .4f; return me + Vector3.ClampMagnitude(push, (Mathf.Abs(speed) + 7) * dt);
        }
        /// <summary>The direction to walk in: along the bark while it touches it, always the same way round.</summary>
        public Vector3 Turn(Vector3 d) { if (left <= 0 || Vector3.Dot(d, n) > .2f) return d; Vector3 s = Vector3.Cross(Vector3.up, n); if (side == 0) side = Vector3.Dot(s, d) < 0 ? -1 : 1; return (s * side + n * .35f).normalized; }
    }
}
