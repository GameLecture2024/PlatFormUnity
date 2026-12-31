using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public class GooglePlayAssetExtractorWindow : EditorWindow
{
    private enum CapturePreset
    {
        AppIcon_512x512,
        FeatureGraphic_1024x500,
        Phone_Play_1080x1920,
        Phone_PlayCombo_1080x1920,
        Phone_Shop_1080x1920,
        Phone_Title_1080x1920,
        Tablet_Play_1440x2560,
        Tablet_PlayCombo_1440x2560,
        Tablet_Shop_1440x2560,
        Tablet_Title_1440x2560
    }

    private Camera targetCamera;
    private string outputFolder = "images/google-play";
    private CapturePreset selectedPreset = CapturePreset.Phone_Play_1080x1920;
    private bool captureUI = true;
    private bool useTransparentAlphaForIcon = true;
    private string lastSavedPath = "";

    [MenuItem("Tools/Google Play/스토어 제출 이미지 추출기")]
    public static void ShowWindow()
    {
        var window = GetWindow<GooglePlayAssetExtractorWindow>("Google Play 이미지 추출기");
        window.minSize = new Vector2(440, 480);
    }

    private void OnEnable()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        EditorGUILayout.LabelField("Google Play 스토어 제출 이미지 추출기", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "문서 4 규격(아이콘, 그래픽 이미지, 휴대전화/태블릿 스크린샷)에 맞춰 현재 씬 화면을 정확한 해상도와 비트 심도(32비트/24비트 PNG)로 저장합니다.",
            MessageType.Info
        );

        GUILayout.Space(8);
        targetCamera = (Camera)EditorGUILayout.ObjectField("대상 카메라 (Target Camera)", targetCamera, typeof(Camera), true);
        if (targetCamera == null)
        {
            EditorGUILayout.HelpBox("씬에 Main Camera가 없거나 지정되지 않았습니다. 카메라를 연결해 주세요.", MessageType.Warning);
        }

        GUILayout.Space(6);
        selectedPreset = (CapturePreset)EditorGUILayout.EnumPopup("추출 프리셋 선택", selectedPreset);

        GetPresetInfo(selectedPreset, out string fileName, out int width, out int height, out bool is32Bit);

        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("선택된 규격 정보", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"• 파일명: {fileName}");
        EditorGUILayout.LabelField($"• 해상도: {width} × {height} px");
        EditorGUILayout.LabelField($"• 포맷: {(is32Bit ? "32비트 PNG (RGBA32, 투명 지원)" : "24비트 PNG (RGB24, 투명 없음)")}");
        EditorGUILayout.EndVertical();

        GUILayout.Space(6);
        captureUI = EditorGUILayout.Toggle("UI(Canvas) 포함 캡처", captureUI);
        if (captureUI)
        {
            EditorGUILayout.HelpBox(
                "Screen Space - Overlay 방식의 Canvas를 함께 찍으려면 임시로 Screen Space - Camera 모드로 전환하여 렌더링 후 원상복구합니다.",
                MessageType.None
            );
        }

        if (selectedPreset == CapturePreset.AppIcon_512x512)
        {
            useTransparentAlphaForIcon = EditorGUILayout.Toggle("아이콘 투명 배경 유지 (Clear Flags)", useTransparentAlphaForIcon);
        }

        GUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        outputFolder = EditorGUILayout.TextField("저장 경로 (프로젝트 루트 기준)", outputFolder);
        if (GUILayout.Button("폴더 열기", GUILayout.Width(80)))
        {
            string fullDir = Path.GetFullPath(outputFolder);
            if (!Directory.Exists(fullDir)) Directory.CreateDirectory(fullDir);
            EditorUtility.RevealInFinder(fullDir);
        }
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(12);
        GUI.enabled = targetCamera != null;
        if (GUILayout.Button($"선택 프리셋 캡처 저장 ({fileName})", GUILayout.Height(36)))
        {
            CaptureAndSave(selectedPreset);
        }

        GUILayout.Space(6);
        if (GUILayout.Button("현재 화면을 휴대전화(1080×1920) + 태블릿(1440×2560) 동시 저장", GUILayout.Height(30)))
        {
            CapturePairForCurrentScene();
        }
        GUI.enabled = true;

        if (!string.IsNullOrEmpty(lastSavedPath))
        {
            GUILayout.Space(10);
            EditorGUILayout.HelpBox("최근 저장 완료:\n" + lastSavedPath, MessageType.None);
        }

        GUILayout.Space(10);
        EditorGUILayout.LabelField("제출 전 체크리스트 안내", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("1. 앱 아이콘(512×512)은 1MB 이하인지 확인하세요.", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("2. 스크린샷(24비트 PNG)은 8MB 이하이며 9:16 비율입니다.", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("3. 실제 플레이 화면이 첫 장에 오도록 순서를 배치하세요.", EditorStyles.miniLabel);
    }

    private void GetPresetInfo(CapturePreset preset, out string fileName, out int width, out int height, out bool is32Bit)
    {
        switch (preset)
        {
            case CapturePreset.AppIcon_512x512:
                fileName = "icon.png"; width = 512; height = 512; is32Bit = true; break;
            case CapturePreset.FeatureGraphic_1024x500:
                fileName = "feature-graphic.png"; width = 1024; height = 500; is32Bit = false; break;
            case CapturePreset.Phone_Play_1080x1920:
                fileName = "phone-play.png"; width = 1080; height = 1920; is32Bit = false; break;
            case CapturePreset.Phone_PlayCombo_1080x1920:
                fileName = "phone-play-combo.png"; width = 1080; height = 1920; is32Bit = false; break;
            case CapturePreset.Phone_Shop_1080x1920:
                fileName = "phone-shop.png"; width = 1080; height = 1920; is32Bit = false; break;
            case CapturePreset.Phone_Title_1080x1920:
                fileName = "phone-title.png"; width = 1080; height = 1920; is32Bit = false; break;
            case CapturePreset.Tablet_Play_1440x2560:
                fileName = "tablet-play.png"; width = 1440; height = 2560; is32Bit = false; break;
            case CapturePreset.Tablet_PlayCombo_1440x2560:
                fileName = "tablet-play-combo.png"; width = 1440; height = 2560; is32Bit = false; break;
            case CapturePreset.Tablet_Shop_1440x2560:
                fileName = "tablet-shop.png"; width = 1440; height = 2560; is32Bit = false; break;
            case CapturePreset.Tablet_Title_1440x2560:
                fileName = "tablet-title.png"; width = 1440; height = 2560; is32Bit = false; break;
            default:
                fileName = "capture.png"; width = 1080; height = 1920; is32Bit = false; break;
        }
    }

    private void CapturePairForCurrentScene()
    {
        switch (selectedPreset)
        {
            case CapturePreset.Phone_Play_1080x1920:
            case CapturePreset.Tablet_Play_1440x2560:
                CaptureAndSave(CapturePreset.Phone_Play_1080x1920);
                CaptureAndSave(CapturePreset.Tablet_Play_1440x2560);
                break;
            case CapturePreset.Phone_PlayCombo_1080x1920:
            case CapturePreset.Tablet_PlayCombo_1440x2560:
                CaptureAndSave(CapturePreset.Phone_PlayCombo_1080x1920);
                CaptureAndSave(CapturePreset.Tablet_PlayCombo_1440x2560);
                break;
            case CapturePreset.Phone_Shop_1080x1920:
            case CapturePreset.Tablet_Shop_1440x2560:
                CaptureAndSave(CapturePreset.Phone_Shop_1080x1920);
                CaptureAndSave(CapturePreset.Tablet_Shop_1440x2560);
                break;
            case CapturePreset.Phone_Title_1080x1920:
            case CapturePreset.Tablet_Title_1440x2560:
                CaptureAndSave(CapturePreset.Phone_Title_1080x1920);
                CaptureAndSave(CapturePreset.Tablet_Title_1440x2560);
                break;
            default:
                EditorUtility.DisplayDialog("안내", "휴대전화 또는 태블릿 스크린샷 프리셋을 선택한 상태에서 동시 저장을 실행해 주세요.", "확인");
                break;
        }
    }

    private void CaptureAndSave(CapturePreset preset)
    {
        if (targetCamera == null) return;

        GetPresetInfo(preset, out string fileName, out int width, out int height, out bool is32Bit);

        string fullDir = Path.GetFullPath(outputFolder);
        if (!Directory.Exists(fullDir))
        {
            Directory.CreateDirectory(fullDir);
        }
        string fullPath = Path.Combine(fullDir, fileName);

        RenderTexture prevTargetTexture = targetCamera.targetTexture;
        CameraClearFlags prevClearFlags = targetCamera.clearFlags;
        Color prevBgColor = targetCamera.backgroundColor;

        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        RenderMode[] prevRenderModes = new RenderMode[allCanvases.Length];
        Camera[] prevWorldCameras = new Camera[allCanvases.Length];
        float[] prevPlaneDistances = new float[allCanvases.Length];

        if (captureUI)
        {
            for (int i = 0; i < allCanvases.Length; i++)
            {
                prevRenderModes[i] = allCanvases[i].renderMode;
                prevWorldCameras[i] = allCanvases[i].worldCamera;
                prevPlaneDistances[i] = allCanvases[i].planeDistance;

                if (allCanvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    allCanvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    allCanvases[i].worldCamera = targetCamera;
                    allCanvases[i].planeDistance = targetCamera.nearClipPlane + 0.5f;
                }
            }
        }

        if (is32Bit && useTransparentAlphaForIcon)
        {
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = new Color(0, 0, 0, 0);
        }

        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        targetCamera.targetTexture = rt;

        TextureFormat texFormat = is32Bit ? TextureFormat.RGBA32 : TextureFormat.RGB24;
        Texture2D screenShot = new Texture2D(width, height, texFormat, false);

        targetCamera.Render();
        RenderTexture.active = rt;
        screenShot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        screenShot.Apply();

        targetCamera.targetTexture = prevTargetTexture;
        targetCamera.clearFlags = prevClearFlags;
        targetCamera.backgroundColor = prevBgColor;
        RenderTexture.active = null;

        if (captureUI)
        {
            for (int i = 0; i < allCanvases.Length; i++)
            {
                allCanvases[i].renderMode = prevRenderModes[i];
                allCanvases[i].worldCamera = prevWorldCameras[i];
                allCanvases[i].planeDistance = prevPlaneDistances[i];
            }
        }

        DestroyImmediate(rt);

        byte[] bytes = screenShot.EncodeToPNG();
        DestroyImmediate(screenShot);

        File.WriteAllBytes(fullPath, bytes);
        long fileSizeKB = bytes.Length / 1024;
        long maxLimitKB = is32Bit ? 1024 : 8192;

        lastSavedPath = $"{fullPath} ({fileSizeKB} KB)";
        Debug.Log($"[GooglePlayAssetExtractor] 저장 완료: {fullPath} | 크기: {fileSizeKB} KB");

        if (fileSizeKB > maxLimitKB)
        {
            EditorUtility.DisplayDialog(
                "용량 초과 경고",
                $"저장된 파일({fileSizeKB} KB)이 Google Play 권장 용량 제한({maxLimitKB} KB)을 초과했습니다.",
                "확인"
            );
        }

        AssetDatabase.Refresh();
    }
}
