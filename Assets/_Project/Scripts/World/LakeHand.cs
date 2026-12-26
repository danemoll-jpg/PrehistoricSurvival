using UnityEngine;

namespace Prehistoric
{
    /// <summary>What you hold as Homo erectus: the stone you strike, the hand axe, a stone to throw, the burning branch, wood under your arm, meat.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class LakeHand : MonoBehaviour
    {
        public static LakeHand I { get; private set; } public Upright who; public GameObject stone, torch, wood, meat, hammer; public MeshFilter axe; public Vector3[] raw, sharp; /* the same points as a cobble and as a hand axe */ Mesh m; float shown = -1; public Vector3 Stone { get; private set; } public Vector3 Rim(int k) { float a = k * Mathf.PI / 4 + .3f; return axe.transform.TransformPoint(new Vector3(Mathf.Cos(a) * .52f, Mathf.Sin(a) * .74f, 0)); }
        void Awake() { I = this; m = Instantiate(axe.sharedMesh); axe.sharedMesh = m; }
        void Shape(float k) { if (Mathf.Abs(k - shown) < .004f) return; shown = k; var v = new Vector3[raw.Length]; for (int i = 0; i < v.Length; i++) { float a = Mathf.Repeat(Mathf.Atan2(raw[i].y, raw[i].x) / 6.2832f + 1, 1), l = Mathf.Clamp01(k * 1.6f - .6f * Mathf.Repeat(a * 3 + .2f, 1)); v[i] = Vector3.Lerp(raw[i], sharp[i], l); } m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds(); }
        void LateUpdate()
        {
            var S = LakeRules.I; var P = Strider.I; if (!S || !P) return; bool k = S.knap, th = who.act == Upright.Act.Throw && who.actT < .62f && S.D.stones > 0, cut = who.act == Upright.Act.Dig && S.D.hasAxe, idle = who.act is Upright.Act.None or Upright.Act.Swing or Upright.Act.Raise; var h = who.held; Transform lh = who.Bone("hand.L"), c = P.cam.transform;
            torch.SetActive(S.D.torch > 0 && who.act is not Upright.Act.Drink && !k); who.stick = torch.activeSelf; stone.SetActive(th); hammer.SetActive(k); wood.SetActive(S.D.arms > 0); meat.SetActive(S.D.meat || S.Roasting); meat.transform.localScale = Vector3.one * (S.Roasting ? .5f : 1); axe.gameObject.SetActive(k || cut || idle && S.D.hasAxe && S.D.torch <= 0 && !S.D.meat); Shape(k ? S.Shown : 1);
            if (k) { Vector3 at = lh.position + (P.Eye - lh.position).normalized * 1.0f + P.Fwd * .25f; Stone = at; axe.transform.SetPositionAndRotation(at, Quaternion.LookRotation(P.Eye - at, Vector3.up) * Quaternion.Euler(0, 180, 12)); axe.transform.localScale = Vector3.one * 1.45f; hammer.transform.position = h.position; }
            else if (axe.gameObject.activeSelf) { axe.transform.SetPositionAndRotation(h.position + c.up * .15f, Quaternion.LookRotation(who.transform.right, who.transform.forward * .8f + (cut ? -1.2f : .5f) * Vector3.up)); axe.transform.localScale = Vector3.one; }
            if (torch.activeSelf) torch.transform.SetPositionAndRotation(h.position, h.rotation); if (S.D.arms > 0) { for (int i = 0; i < wood.transform.childCount; i++) wood.transform.GetChild(i).gameObject.SetActive(i < S.D.arms); }
        }
    }
}
