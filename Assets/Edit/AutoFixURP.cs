using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class AutoFixURP
{
    [MenuItem("Tools/FIX PROJECT (URP + POST PROCESS)")]
    public static void FixEverything()
    {
        // 🔥 1. Створюємо URP Asset якщо нема
        UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/URP_Auto.asset");

        if (urpAsset == null)
        {
            urpAsset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            AssetDatabase.CreateAsset(urpAsset, "Assets/URP_Auto.asset");
            AssetDatabase.SaveAssets();
        }

        // 🔥 2. Призначаємо URP
        GraphicsSettings.defaultRenderPipeline = urpAsset;
        QualitySettings.renderPipeline = urpAsset;

        // 🔥 3. Створюємо Global Volume
        GameObject volumeObj = GameObject.Find("Global Volume");
        if (volumeObj == null)
        {
            volumeObj = new GameObject("Global Volume");
        }

        Volume volume = volumeObj.GetComponent<Volume>();
        if (volume == null)
            volume = volumeObj.AddComponent<Volume>();

        volume.isGlobal = true;
        volume.priority = 10;

        // 🔥 4. Створюємо Profile
        VolumeProfile profile = volume.profile;
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;
        }

        // 🔥 Tonemapping
        Tonemapping tone;
        if (!profile.TryGet(out tone))
            tone = profile.Add<Tonemapping>();
        tone.mode.value = TonemappingMode.ACES;
        tone.active = true;

        // 🔥 Color
        ColorAdjustments color;
        if (!profile.TryGet(out color))
            color = profile.Add<ColorAdjustments>();
        color.postExposure.value = 0.2f;
        color.contrast.value = 10f;
        color.saturation.value = 5f;
        color.active = true;

        // 🔥 Bloom
        Bloom bloom;
        if (!profile.TryGet(out bloom))
            bloom = profile.Add<Bloom>();
        bloom.intensity.value = 0.7f;
        bloom.threshold.value = 1f;
        bloom.active = true;

        // 🔥 White Balance
        WhiteBalance wb;
        if (!profile.TryGet(out wb))
            wb = profile.Add<WhiteBalance>();
        wb.temperature.value = 5f;
        wb.active = true;

        // 🔥 5. Вмикаємо Post Processing на камерах
        Camera[] cameras = Object.FindObjectsOfType<Camera>();
        foreach (var cam in cameras)
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null)
                data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            data.renderPostProcessing = true;
        }

        Debug.Log("🔥 ВСЕ ПОЛАГОДЖЕНО!");
    }
}