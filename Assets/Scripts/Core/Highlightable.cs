using System.Collections.Generic;
using UnityEngine;

namespace VRTraining
{
    /// <summary>
    /// 物体高亮（当前步骤要操作的对象发光）。
    /// 用法：挂在带 Renderer 的物体上，在步骤开始时调用 SetHighlight(true)。
    ///
    /// ⚠️ URP 材质需要开启 Emission：选中材质 → 勾选 Emission，颜色设黑即可，
    /// 脚本会通过 MaterialPropertyBlock 覆盖 _EmissionColor，不产生材质实例。
    /// 如果用自定义 Shader Graph 材质，把属性名改成你自己的（见 emissionPropertyName）。
    /// </summary>
    public class Highlightable : MonoBehaviour
    {
        [Header("目标")]
        [SerializeField] private Renderer target;
        [SerializeField] private string emissionPropertyName = "_EmissionColor";

        [Header("参数")]
        [SerializeField] private Color highlightColor = new Color(0.15f, 0.55f, 1f);
        [SerializeField] private float highlightIntensity = 2.5f;
        [SerializeField] private Color normalColor = Color.black;

        private MaterialPropertyBlock block;
        private int propertyId;
        private bool isOn;
        private readonly List<Material> sharedMats = new List<Material>();

        private void Awake()
        {
            if (target == null) target = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            propertyId = Shader.PropertyToID(emissionPropertyName);
        }

        private void Start()
        {
            // 用 sharedMaterial 开 _EMISSION，不产生材质实例（否则每个高亮物都掉一次批次）
            if (target != null)
            {
                sharedMats.Clear();
                target.GetSharedMaterials(sharedMats);
                for (int i = 0; i < sharedMats.Count; i++)
                {
                    var m = sharedMats[i];
                    if (m != null && !m.IsKeywordEnabled("_EMISSION"))
                        m.EnableKeyword("_EMISSION");
                }
            }

            ApplyHighlight(false);
        }

        public void SetHighlight(bool on)
        {
            if (isOn == on) return;
            isOn = on;
            ApplyHighlight(on);
        }

        public void Toggle() => SetHighlight(!isOn);

        private void ApplyHighlight(bool on)
        {
            if (target == null) return;

            target.GetPropertyBlock(block);
            block.SetColor(propertyId, on ? highlightColor * highlightIntensity : normalColor);
            target.SetPropertyBlock(block);
        }

        /// <summary>给外部（如步骤监听器）直接调用的静态便捷方法</summary>
        public static void SetAll(IEnumerable<Highlightable> list, bool on)
        {
            if (list == null) return;
            foreach (var h in list)
                if (h != null) h.SetHighlight(on);
        }
    }
}
