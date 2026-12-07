using UnityEngine;

namespace TwoTails.Prototype
{
    [RequireComponent(typeof(Light))]
    public sealed class PrototypeGuideLight : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional project material retained by the player build for the guide light bulb.")]
        private Material bulbMaterial;
        private Light source;
        private GameObject bulb;
        private Material material;
        internal void Configure(Material template) => bulbMaterial = template;
        private void Start()
        {
            source=GetComponent<Light>();
            var shader = bulbMaterial != null ? bulbMaterial.shader : Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("Guide light bulb material is missing from this build.", this);
                return;
            }
            bulb=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name="Guide Light Bulb";
            bulb.transform.SetParent(transform,false);
            bulb.transform.localScale=Vector3.one*.18f;
            Destroy(bulb.GetComponent<Collider>());
            material=bulbMaterial != null ? new Material(bulbMaterial) : new Material(shader);
            bulb.GetComponent<Renderer>().sharedMaterial=material;
        }
        private void LateUpdate()
        {
            if(bulb==null)return;
            bulb.SetActive(source!=null&&source.isActiveAndEnabled&&source.intensity>0);
            if(source!=null)material.SetColor("_BaseColor",source.color*2f);
        }
        private void OnDestroy(){if(material!=null)Destroy(material);if(bulb!=null)Destroy(bulb);}
    }
}
