using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // One living cell you can look into. What floats inside is kept here and handed to the shader every frame.
    public sealed class Cell : MonoBehaviour
    {
        public sealed class Bit { public Vector3 at, to; public float r, want; public Color c; public float life = 1e9f; public Vector3 drift; }
        public MeshRenderer body; public Renderer whip, collar; public float radius = 1, wobble = .05f, waves = 2.2f, pace = 1; public Color tint = new Color(.55f, .78f, .62f, .16f), skin = new Color(.86f, 1, .88f, .75f); public float grain = 1; public bool inside; public float split, fade = 1; public Vector3 reach; public float narrow = .84f, seed;
        public readonly List<Bit> bits = new List<Bit>(); MaterialPropertyBlock mb, wb; static readonly Vector4[] P = new Vector4[12], C = new Vector4[12]; public float beat = 9; float ph;
        void Awake() { mb = new MaterialPropertyBlock(); wb = new MaterialPropertyBlock(); if (seed == 0) seed = Random.value * 60; }
        public Bit Add(Vector3 at, float r, Color c, float life = 1e9f) { if (bits.Count > 11) { int k = bits.FindIndex(b => b.life < 1e8f); if (k < 0) return null; bits.RemoveAt(k); } var q = new Bit { at = at, to = at, r = 0, want = r, c = c, life = life, drift = Random.insideUnitSphere * 9 }; bits.Add(q); return q; }
        /// <summary>The usual insides: the kernel, and round it the ones that give strength.</summary>
        public void Fill(System.Random r, int guests, bool big = false) { bits.Clear(); float A() => (float)r.NextDouble() * 2 - 1; Add(new Vector3(A() * .15f, A() * .12f, A() * .15f - .1f), big ? .30f : .34f, new Color(.50f, .36f, .62f, .85f)); for (int i = 0; i < guests; i++) Add(new Vector3(A(), A(), A()).normalized * .62f, .12f + .03f * A(), new Color(1, .42f, .16f, .95f)); for (int i = 0; i < (big ? 5 : 2); i++) Add(new Vector3(A(), A(), A()).normalized * (big ? .58f : .5f), big ? .15f + .05f * A() : .13f, new Color(.55f, .72f, .30f, .7f)); foreach (var b in bits) b.r = b.want; }
        public void LateUpdate()
        {
            float dt = Time.deltaTime, t = Time.time; transform.localScale = Vector3.one * radius; for (int i = bits.Count - 1; i >= 0; i--) { var b = bits[i]; b.life -= dt; if (b.life <= 0) { b.want = 0; if (b.r < .01f) { bits.RemoveAt(i); continue; } } b.r = Mathf.MoveTowards(b.r, b.want, dt * (b.life <= 0 ? .05f : .25f)); b.at = Vector3.Lerp(b.at, b.to + new Vector3(Mathf.Sin(t * .31f + b.drift.x), Mathf.Sin(t * .27f + b.drift.y), Mathf.Sin(t * .23f + b.drift.z)) * .05f, 1 - Mathf.Exp(-dt * 1.6f)); }
            for (int i = 0; i < 12; i++) { if (i < bits.Count) { var b = bits[i]; P[i] = new Vector4(b.at.x, b.at.y, b.at.z, b.r); C[i] = b.c; } else P[i] = C[i] = Vector4.zero; }
            mb.SetVectorArray("_In", P); mb.SetVectorArray("_InC", C); mb.SetFloat("_InN", bits.Count); mb.SetColor("_Body", tint); mb.SetColor("_Rim", skin); mb.SetVector("_Wob", new Vector4(wobble, waves, pace, seed)); Vector3 q = transform.InverseTransformDirection(reach) / radius; mb.SetVector("_Reach", new Vector4(q.x, q.y, q.z, narrow)); mb.SetFloat("_Split", split); mb.SetFloat("_Fade", fade); mb.SetFloat("_Grain", grain); mb.SetFloat("_Inside", inside ? 1 : 0); body.SetPropertyBlock(mb);
            foreach (var w in new[] { whip, collar }) if (w) { wb.Clear(); wb.SetVector("_Wave", w == whip ? new Vector4(.34f, 9, beat, seed) : new Vector4(.03f, 3, 1.5f, seed)); wb.SetFloat("_Fade", fade); w.SetPropertyBlock(wb); }
        }
    }
}
