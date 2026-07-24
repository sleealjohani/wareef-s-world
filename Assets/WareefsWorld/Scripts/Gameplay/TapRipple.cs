#nullable enable
using UnityEngine;
using WareefsWorld.Core;

namespace WareefsWorld.Gameplay
{
    /// <summary>
    /// The little expanding ring that confirms a walkable tap landed.
    /// </summary>
    /// <remarks>
    /// It only ever appears where movement was actually issued (the director guarantees that), so it
    /// reads as "yes, going there" rather than decoration. Under Reduced Motion it collapses to a brief
    /// static flash instead of an expanding animation — the confirmation still happens, just without
    /// the movement. Self-destroys, so nothing accumulates in the scene.
    /// </remarks>
    public sealed class TapRipple : MonoBehaviour
    {
        private float _life;
        private float _age;
        private Material _mat = null!;
        private float _maxScale;
        private bool _reduceMotion;

        public static void Spawn(Vector3 worldPos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "TapRipple";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lie flat on the floor
            go.transform.localScale = Vector3.one * 0.15f;

            var r = go.AddComponent<TapRipple>();
            r.Init(go.GetComponent<Renderer>());
        }

        private void Init(Renderer renderer)
        {
            _reduceMotion = AccessibilityState.ReduceMotion;
            _life = _reduceMotion ? 0.16f : 0.4f;
            _maxScale = _reduceMotion ? 0.35f : 0.7f;

            var shader = ShaderCatalog.Unlit();
            _mat = new Material(shader);
            var tint = new Color(1f, 1f, 1f, 0.6f);
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", tint);
            if (_mat.HasProperty("_Color")) _mat.SetColor("_Color", tint);
            SetTransparent(_mat);
            renderer.sharedMaterial = _mat;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _life);

            if (_reduceMotion)
            {
                // Hold a steady ring, just fade it out.
                transform.localScale = Vector3.one * _maxScale;
            }
            else
            {
                float scale = Mathf.Lerp(0.15f, _maxScale, Mathf.SmoothStep(0f, 1f, t));
                transform.localScale = Vector3.one * scale;
            }

            float alpha = Mathf.Lerp(0.6f, 0f, t);
            var c = new Color(1f, 1f, 1f, alpha);
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
            if (_mat.HasProperty("_Color")) _mat.SetColor("_Color", c);

            if (t >= 1f) Destroy(gameObject);
        }

        private static void SetTransparent(Material m)
        {
            // Guard each property so this works for both URP/Unlit and built-in Unlit/Color without
            // spamming "material doesn't have property" warnings.
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // URP: transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
    }
}
