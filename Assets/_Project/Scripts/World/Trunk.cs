using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>The trunk of a mammoth, moved after the body: it hangs and sways, lifts for a call, and reaches for things.</summary>
    public sealed class Trunk
    {
        readonly Transform[] b; readonly Vector3 tip; float lift, hold, swing; Vector3 goal; readonly Transform root; public Vector3 Tip => b[2].TransformPoint(tip); public bool Ok => b.Length == 3;
        public Trunk(Animal a) { root = a.transform; b = new[] { "trunk1", "trunk2", "trunk3" }.Select(a.Bone).Where(x => x).ToArray(); if (Ok) tip = b[2].InverseTransformPoint(b[2].position + (b[2].position - b[1].position).normalized * (6.4f * root.lossyScale.y)); }
        /// <summary>up: -1 tucked in .. 1 lifted for a call; to: where the tip should go.</summary>
        public void Pose(float dt, float up, Vector3? to, float speed, float sway = 1)
        {
            if (!Ok) return; swing += dt * (1 + speed * .05f); lift = Mathf.MoveTowards(lift, up, dt * 2.6f); hold = Mathf.MoveTowards(hold, to.HasValue ? 1 : 0, dt * 2.8f); if (to.HasValue) goal = hold < .1f ? to.Value : Vector3.Lerp(goal, to.Value, 1 - Mathf.Exp(-dt * 9)); float q = sway * (1 - hold);
            for (int i = 0; i < 3; i++) { b[i].Rotate(root.right, -lift * (i == 0 ? 42 : 36) + Mathf.Sin(swing * 1.3f - i * .8f) * 4 * q, Space.World); b[i].Rotate(root.forward, Mathf.Sin(swing * .8f - i * .9f) * (4 + 2 * i) * q, Space.World); }
            if (hold > 0) { float k = Mathf.SmoothStep(0, 1, hold); for (int n = 0; n < 5; n++) for (int i = 2; i >= 0; i--) b[i].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Tip - b[i].position, goal - b[i].position), k * .6f) * b[i].rotation; }
        }
    }
}
