using System;
using UnityEngine;

internal enum LinkPrintQuality { Full = 0, Safe = 1, Off = 2 }

[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
internal sealed class LinkPrintPass : MonoBehaviour
{
    private const string QualityKey = "Link.PrintQuality";
    private static LinkPrintQuality? quality;
    private static event Action QualityChanged;

    internal static LinkPrintQuality Quality
    {
        get => quality ??= (LinkPrintQuality)Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, 0), 0, 2);
        set
        {
            if (Quality == value) return;
            quality = value;
            ClearImpact();
            ClearTear();
            PlayerPrefs.SetInt(QualityKey, (int)value);
            PlayerPrefs.Save();
            QualityChanged?.Invoke();
        }
    }

    internal static void CycleQuality() => Quality = (LinkPrintQuality)(((int)Quality + 1) % 3);

    internal static string QualityLabel => Quality switch
    {
        LinkPrintQuality.Safe => "印刷特效：安全",
        LinkPrintQuality.Off => "印刷特效：关闭",
        _ => "印刷特效：完整"
    };

    private const float ImpactDuration = 0.036f;
    private const float ImpactCooldown = 0.35f;
    private const float TearFrameDuration = 0.065f;
    private const int TearFrameCount = 4;
    private const float TearTotalDuration = TearFrameDuration * TearFrameCount;

    private static float impactEndTime = -1f;
    private static float lastImpactTime = -10f;
    private static int impactStartFrame = -10;
    private static Vector2 impactCenterUV = new Vector2(0.5f, 0.5f);
    private static float currentTension;
    private static float tearStartTime = -10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        // Play Mode can restart without a domain reload.
        lastImpactTime = -10f;
        currentTension = 0f;
        ClearImpact();
        ClearTear();
    }

    internal static void SetTension(float tension) => currentTension = Mathf.Clamp01(tension);

    internal static void TriggerTear()
    {
        if (Quality == LinkPrintQuality.Off) return;
        tearStartTime = Time.unscaledTime;
    }

    internal static void ClearTear() => tearStartTime = -10f;

    internal static void SampleTear(out float weight, out float frameIndex)
    {
        weight = 0f;
        frameIndex = 0f;
        if (Time.timeScale <= 0f || tearStartTime < 0f || Quality == LinkPrintQuality.Off) return;
        float age = Time.unscaledTime - tearStartTime;
        if (age < 0f || age >= TearTotalDuration)
        {
            tearStartTime = -10f;
            return;
        }
        if (Quality == LinkPrintQuality.Safe)
        {
            weight = Mathf.Sin((age / TearTotalDuration) * Mathf.PI);
            return;
        }
        int frame = Mathf.Clamp(Mathf.FloorToInt(age / TearFrameDuration), 0, TearFrameCount - 1);
        frameIndex = frame;
        weight = frame == 1 ? 1.0f : frame == 0 ? 0.78f : frame == 2 ? 0.65f : 0.28f;
    }

    internal static void TriggerImpact(Camera refCamera, Vector2 worldPos)
    {
        if (!refCamera || Quality == LinkPrintQuality.Off || Time.time - lastImpactTime < ImpactCooldown)
            return;
        Vector3 local = refCamera.WorldToViewportPoint(worldPos);
        Rect rect = refCamera.rect;
        impactCenterUV = new Vector2(rect.x + local.x * rect.width, rect.y + local.y * rect.height);
        lastImpactTime = Time.time;
        impactEndTime = lastImpactTime + ImpactDuration;
        impactStartFrame = Time.frameCount;
    }

    // Preserve the cooldown across resets and menu changes.
    internal static void ClearImpact() => impactEndTime = -1f;

    internal static float CurrentImpactWeight()
    {
        if (Time.timeScale <= 0f) return 0f;
        if (impactEndTime <= 0f || Quality == LinkPrintQuality.Off) return 0f;
        if (Time.frameCount - impactStartFrame < 2) return 1f;
        float remaining = impactEndTime - Time.time;
        return remaining <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, remaining / (ImpactDuration * 0.25f));
    }

    private static readonly int Ink = Shader.PropertyToID("_Ink");
    private static readonly int Paper = Shader.PropertyToID("_Paper");
    private static readonly int Accent = Shader.PropertyToID("_Accent");
    private static readonly int Style = Shader.PropertyToID("_Style");
    private static readonly int ViewportRect = Shader.PropertyToID("_ViewportRect");
    private static readonly int ScreenSize = Shader.PropertyToID("_ScreenSize");
    private static readonly int Parameters = Shader.PropertyToID("_Params");
    private static readonly int SafeMode = Shader.PropertyToID("_SafeMode");
    private static readonly int PrintTime = Shader.PropertyToID("_PrintTime");
    private static readonly int Impact = Shader.PropertyToID("_Impact");
    private static readonly int ImpactCenter = Shader.PropertyToID("_ImpactCenter");
    private static readonly int Tension = Shader.PropertyToID("_Tension");
    private static readonly int Tear = Shader.PropertyToID("_Tear");
    private static readonly int TearFrame = Shader.PropertyToID("_TearFrame");
    private Camera cam;
    private Material material;
    private LinkStylePlate lastPlate;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        Shader shader = Resources.Load<Shader>("PrintPass");
        if (shader && shader.isSupported)
        {
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetVector(Ink, LinkPalette.ShaderGamma(LinkPalette.Ink));
            material.SetVector(Paper, LinkPalette.ShaderGamma(LinkPalette.Paper));
            material.SetVector(Accent, LinkPalette.ShaderGamma(LinkPalette.Scarlet));
        }
        QualityChanged += SyncQuality;
        SyncQuality();
    }

    private void SyncQuality() => enabled = Quality != LinkPrintQuality.Off && material != null;

    private void OnDestroy()
    {
        QualityChanged -= SyncQuality;
        if (material) Destroy(material);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!material || !cam || Quality == LinkPrintQuality.Off)
        {
            Graphics.Blit(source, destination);
            return;
        }

        LinkStylePlate plate = LinkStylePlate.Current;
        if (plate != null && lastPlate != plate)
        {
            lastPlate = plate;
            material.SetVector(Ink, LinkPalette.ShaderGamma(plate.Ink));
            material.SetVector(Paper, LinkPalette.ShaderGamma(plate.Paper));
            material.SetVector(Accent, LinkPalette.ShaderGamma(plate.Accent));
            material.SetFloat(Style, plate.ShaderStyleId);
        }

        Rect rect = cam.rect;
        int w = Screen.width, h = Screen.height;
        bool safe = Quality == LinkPrintQuality.Safe;
        SampleTear(out float tearWeight, out float tearFrame);
        material.SetVector(ViewportRect, new Vector4(rect.x, rect.y, rect.width, rect.height));
        material.SetVector(ScreenSize, new Vector4(w, h, 1f / Mathf.Max(1, w), 1f / Mathf.Max(1, h)));
        material.SetVector(Parameters, safe ? new Vector4(0.035f, 0f, 0f, 0.06f) : new Vector4(0.042f, 1f, 1.15f, 0.10f));
        material.SetFloat(SafeMode, safe ? 1f : 0f);
        material.SetFloat(PrintTime, Time.time);
        material.SetFloat(Impact, CurrentImpactWeight());
        material.SetVector(ImpactCenter, new Vector4(impactCenterUV.x, impactCenterUV.y, 0f, 0f));
        material.SetFloat(Tension, Time.timeScale <= 0f ? 0f : currentTension);
        material.SetFloat(Tear, tearWeight);
        material.SetFloat(TearFrame, tearFrame);
        Graphics.Blit(source, destination, material);
    }
}
