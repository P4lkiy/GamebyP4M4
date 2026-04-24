using UnityEngine;

public class WeaponHighlightController : MonoBehaviour
{
    [SerializeField] private WeaponHighlightProfile profile;
    [SerializeField] private Renderer[] targetRenderers;
    [SerializeField] private bool highlightOnStart;
    [SerializeField] private string outlineShaderName = "Game/Weapons/Outline";

    private OutlineRendererBinding[] outlineBindings = System.Array.Empty<OutlineRendererBinding>();
    private Material runtimeOutlineMaterial;
    private Shader outlineShader;

    private bool isHighlighted;

    public bool IsHighlighted => isHighlighted;
    public WeaponHighlightProfile Profile => profile;

    private void Awake()
    {
        CacheRenderers();
        CreateOutlineBindings();
        ApplyHighlightState(highlightOnStart, true);
    }

    private void OnEnable()
    {
        if (highlightOnStart)
        {
            SetHighlighted(true);
        }
    }

    private void Update()
    {
        if (!isHighlighted || profile == null)
        {
            return;
        }

        ApplyOutlineProperties(profile.EvaluatePulseMultiplier(Time.time));
    }

    public void SetProfile(WeaponHighlightProfile newProfile, bool refreshImmediately = true)
    {
        profile = newProfile;

        if (refreshImmediately)
        {
            RefreshHighlight();
        }
    }

    public void SetHighlighted(bool highlighted)
    {
        if (isHighlighted == highlighted)
        {
            return;
        }

        ApplyHighlightState(highlighted, false);
    }

    public void RefreshHighlight()
    {
        ApplyHighlightState(isHighlighted, true);
    }

    private void ApplyHighlightState(bool highlighted, bool force)
    {
        isHighlighted = highlighted;

        if (!isHighlighted || profile == null)
        {
            SetOutlineVisible(false);
            return;
        }

        ApplyOutlineProperties(profile.EvaluatePulseMultiplier(Time.time));
        SetOutlineVisible(true);
    }

    private void CacheRenderers()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            targetRenderers = GetComponentsInChildren<Renderer>(true);
        }
    }

    private void CreateOutlineBindings()
    {
        outlineShader = Shader.Find(outlineShaderName);

        if (outlineShader == null)
        {
            Debug.LogWarning($"Outline shader '{outlineShaderName}' was not found.", this);
            outlineBindings = System.Array.Empty<OutlineRendererBinding>();
            return;
        }

        runtimeOutlineMaterial = new Material(outlineShader)
        {
            name = $"{name}_WeaponOutlineRuntime"
        };

        outlineBindings = new OutlineRendererBinding[targetRenderers.Length];

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            outlineBindings[i] = OutlineRendererBinding.Create(targetRenderers[i], runtimeOutlineMaterial);
        }
    }

    private void ApplyOutlineProperties(float pulseMultiplier)
    {
        if (runtimeOutlineMaterial == null || profile == null)
        {
            return;
        }

        Color outlineColor = profile.highlightColor;
        outlineColor.a = Mathf.Clamp01(profile.opacity);

        runtimeOutlineMaterial.SetColor("_OutlineColor", outlineColor);
        runtimeOutlineMaterial.SetFloat("_OutlineWidth", profile.outlineWidth * pulseMultiplier);
    }

    private void SetOutlineVisible(bool visible)
    {
        for (int i = 0; i < outlineBindings.Length; i++)
        {
            outlineBindings[i].SetVisible(visible);
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < outlineBindings.Length; i++)
        {
            outlineBindings[i].Dispose();
        }

        if (runtimeOutlineMaterial != null)
        {
            Destroy(runtimeOutlineMaterial);
        }
    }

    private sealed class OutlineRendererBinding
    {
        private readonly Renderer outlineRenderer;
        private readonly GameObject outlineObject;

        private OutlineRendererBinding(GameObject createdObject, Renderer createdRenderer)
        {
            outlineObject = createdObject;
            outlineRenderer = createdRenderer;
        }

        public static OutlineRendererBinding Create(Renderer sourceRenderer, Material outlineMaterial)
        {
            if (sourceRenderer == null || outlineMaterial == null)
            {
                return new OutlineRendererBinding(null, null);
            }

            if (sourceRenderer is MeshRenderer meshRenderer)
            {
                MeshFilter sourceMeshFilter = meshRenderer.GetComponent<MeshFilter>();
                if (sourceMeshFilter == null || sourceMeshFilter.sharedMesh == null)
                {
                    return new OutlineRendererBinding(null, null);
                }

                GameObject outlineObject = new GameObject($"{meshRenderer.gameObject.name}_Outline");
                outlineObject.transform.SetParent(meshRenderer.transform, false);
                outlineObject.layer = meshRenderer.gameObject.layer;

                MeshFilter outlineMeshFilter = outlineObject.AddComponent<MeshFilter>();
                outlineMeshFilter.sharedMesh = sourceMeshFilter.sharedMesh;

                MeshRenderer outlineMeshRenderer = outlineObject.AddComponent<MeshRenderer>();
                outlineMeshRenderer.sharedMaterial = outlineMaterial;
                outlineMeshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                outlineMeshRenderer.receiveShadows = false;
                outlineMeshRenderer.motionVectorGenerationMode = UnityEngine.MotionVectorGenerationMode.ForceNoMotion;
                outlineMeshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                outlineMeshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                outlineMeshRenderer.enabled = false;

                return new OutlineRendererBinding(outlineObject, outlineMeshRenderer);
            }

            if (sourceRenderer is SkinnedMeshRenderer skinnedRenderer && skinnedRenderer.sharedMesh != null)
            {
                GameObject outlineObject = new GameObject($"{skinnedRenderer.gameObject.name}_Outline");
                outlineObject.transform.SetParent(skinnedRenderer.transform, false);
                outlineObject.layer = skinnedRenderer.gameObject.layer;

                SkinnedMeshRenderer outlineSkinnedRenderer = outlineObject.AddComponent<SkinnedMeshRenderer>();
                outlineSkinnedRenderer.sharedMesh = skinnedRenderer.sharedMesh;
                outlineSkinnedRenderer.rootBone = skinnedRenderer.rootBone;
                outlineSkinnedRenderer.bones = skinnedRenderer.bones;
                outlineSkinnedRenderer.sharedMaterial = outlineMaterial;
                outlineSkinnedRenderer.updateWhenOffscreen = true;
                outlineSkinnedRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                outlineSkinnedRenderer.receiveShadows = false;
                outlineSkinnedRenderer.motionVectorGenerationMode = UnityEngine.MotionVectorGenerationMode.ForceNoMotion;
                outlineSkinnedRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                outlineSkinnedRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                outlineSkinnedRenderer.enabled = false;

                return new OutlineRendererBinding(outlineObject, outlineSkinnedRenderer);
            }

            return new OutlineRendererBinding(null, null);
        }

        public void SetVisible(bool visible)
        {
            if (outlineRenderer != null)
            {
                outlineRenderer.enabled = visible;
            }
        }

        public void Dispose()
        {
            if (outlineObject != null)
            {
                UnityEngine.Object.Destroy(outlineObject);
            }
        }
    }
}
