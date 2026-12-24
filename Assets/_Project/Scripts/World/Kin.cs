using UnityEngine;

namespace Prehistoric
{
    // The rest of the family, at home in the hollow: dozing in the nest, looking up when you come in.
    public sealed class Kin : MonoBehaviour
    {
        public Animal body; public SkinnedMeshRenderer skin; public Shader fur; public float doze = .8f; float t, look; Vector3 full; public void Size(float k) { if (full == Vector3.zero) full = transform.localScale; transform.localScale = Vector3.one * k; }
        void Start() { Fur.Dress(skin, fur, 14, .055f, 300); body.crouch = doze; gameObject.AddComponent<SkyProbe>().up = .8f; t = Random.Range(3f, 8f); }
        void Update()
        {
            if (!Climber.I) return; t -= Time.deltaTime; if (t < 0) { look = look > 0 ? 0 : 1; t = Random.Range(3f, 9f); }
            float d = Vector3.Distance(Climber.I.Eye, transform.position); body.lookAt = d < 9 && (look > 0 || d < 3) ? Climber.I.Eye : (Vector3?)null; body.crouch = Mathf.MoveTowards(body.crouch, d < 4 ? doze * .5f : doze, Time.deltaTime * .5f);
        }
    }
}
