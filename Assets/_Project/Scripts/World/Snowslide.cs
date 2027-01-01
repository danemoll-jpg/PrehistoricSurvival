using UnityEngine;

namespace Prehistoric
{
    /// <summary>A heap of snow that has come down on a den. Somebody may be under it.</summary>
    public sealed class Snowslide : MonoBehaviour
    {
        public const int Deep = 4; public int Dug { get; private set; } public Cub under; Vector3 size; float now = 1; bool set; public bool Open => Dug >= Deep; public Vector3 At => transform.position; void Keep() { if (!set) { set = true; size = transform.localScale; } }
        public void Put(bool there) { Keep(); Dug = 0; now = 1; under = null; transform.localScale = size; gameObject.SetActive(there); }
        public void Dig(Vector3 from) { if (Open) return; Dug++; IceAir.I.Snow(Vector3.Lerp(At, from, .35f) + Vector3.up * 2, 22); Sfx.Play("dig", .9f, .12f); Sfx.Play("snow_step", .8f, .12f); }
        void Update() { float to = 1 - .93f * Dug / Deep; if (Mathf.Abs(now - to) < 1e-3f) return; now = Mathf.MoveTowards(now, to, Time.deltaTime * 2.2f); transform.localScale = new Vector3(size.x * (.6f + .4f * now), size.y * now, size.z * (.6f + .4f * now)); }
    }
}
