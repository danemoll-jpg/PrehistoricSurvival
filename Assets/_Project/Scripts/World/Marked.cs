using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>Something a spear can hit: a rounded box round an animal, or a heap of snow to practise on.</summary>
    public sealed class Marked : MonoBehaviour
    {
        public static readonly List<Marked> All = new List<Marked>(); public float half = 6, r = 3.5f, up = 9, ahead; public Transform bone; public bool soft; /* it stays in it */ public System.Func<bool> Can; public System.Action<Vector3, Vector3, bool> Hit; public System.Func<Vector3> Vel;
        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this); public bool Open => Can == null || Can(); public Vector3 Middle => transform.position + transform.up * up + transform.forward * ahead; public Vector3 Moving => Vel != null ? Vel() : Vector3.zero;
        /// <summary>Does something that flies from a to b pass through it, and where?</summary>
        public bool On(Vector3 a, Vector3 b, float wide, out Vector3 at) { Vector3 m = Middle, f = transform.forward * half; for (int i = 0; i <= 6; i++) { Vector3 p = Vector3.Lerp(a, b, i / 6f); float k = Mathf.Clamp(Vector3.Dot(p - m, transform.forward) / half, -1, 1); if ((p - m - f * k).magnitude < r + wide) { at = p; return true; } } at = b; return false; }
    }
}
