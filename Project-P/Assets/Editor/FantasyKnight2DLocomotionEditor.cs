using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.IO;

public class FantasyKnight2DLocomotionEditor : EditorWindow
{
    private static Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private static int partCount = 0;

    private const string OutputFolder = "Assets/GeneratedFantasyKnight2D";

    [MenuItem("Tools/Build 2D Fantasy Knight (BlendTree + AvatarMask)")]
    public static void BuildAllAssetsAndCharacter()
    {
        spriteCache.Clear();
        partCount = 0;

        EnsureFolder(OutputFolder);

        GameObject existing = GameObject.Find("FantasyKnight2D_Root");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        GameObject root = new GameObject("FantasyKnight2D_Root");
        Undo.RegisterCreatedObjectUndo(root, "Build 2D Fantasy Knight");

        // 관절 피벗 계층 구조 (AvatarMask 분리를 위해 상체와 하체 경로 분리)
        GameObject hipsPivot       = CreatePivot(root, "Hips_Pivot", Vector2.zero);
        GameObject legBackPivot    = CreatePivot(hipsPivot, "LegBack_Pivot", new Vector2(0.32f, -0.55f));
        GameObject legFrontPivot   = CreatePivot(hipsPivot, "LegFront_Pivot", new Vector2(-0.18f, -0.55f));

        GameObject upperBodyPivot  = CreatePivot(hipsPivot, "UpperBody_Pivot", new Vector2(0.05f, -0.25f));
        GameObject capePivot       = CreatePivot(upperBodyPivot, "Cape_Pivot", new Vector2(-0.25f, 0.55f));
        GameObject headPivot       = CreatePivot(upperBodyPivot, "Head_Pivot", new Vector2(0.05f, 0.95f));
        GameObject swordArmPivot   = CreatePivot(upperBodyPivot, "SwordArm_Pivot", new Vector2(-0.48f, 0.65f));
        GameObject shieldArmPivot  = CreatePivot(upperBodyPivot, "ShieldArm_Pivot", new Vector2(0.48f, 0.60f));

        // 색상 팔레트
        Color armorSilver = new Color(0.75f, 0.78f, 0.83f);
        Color armorDark   = new Color(0.32f, 0.36f, 0.42f);
        Color goldTrim    = new Color(0.86f, 0.70f, 0.35f);
        Color royalBlue   = new Color(0.18f, 0.42f, 0.72f);
        Color darkBlue    = new Color(0.12f, 0.25f, 0.45f);
        Color skinTone    = new Color(0.95f, 0.77f, 0.63f);
        Color hairBrown   = new Color(0.35f, 0.22f, 0.14f);
        Color crystalCyan = new Color(0.42f, 0.88f, 1.00f);
        Color crystalCore = new Color(0.82f, 0.97f, 1.00f);
        Color woodBrown   = new Color(0.48f, 0.32f, 0.20f);
        Color leather     = new Color(0.28f, 0.18f, 0.12f);

        // 1. 망토 (Cape_Pivot 하위) - 4개
        CreatePart(capePivot, "01_Cape_Main",      "Triangle", new Vector2(-0.35f, -0.35f), 22f,  new Vector2(1.40f, 1.80f), royalBlue, 0);
        CreatePart(capePivot, "02_Cape_Shadow",    "Triangle", new Vector2(-0.22f, -0.40f), 15f,  new Vector2(1.10f, 1.60f), darkBlue,  1);
        CreatePart(capePivot, "03_Cape_Tatter1",   "Triangle", new Vector2(-0.85f, -1.08f), 35f,  new Vector2(0.45f, 0.55f), royalBlue, 0);
        CreatePart(capePivot, "04_Cape_Tatter2",   "Triangle", new Vector2(-0.55f, -1.18f), 18f,  new Vector2(0.40f, 0.50f), darkBlue,  1);

        // 2. 뒷다리 (LegBack_Pivot 하위) - 5개
        CreatePart(legBackPivot, "05_LegR_Thigh",     "Capsule",  new Vector2(0.13f, -0.30f),  24f,  new Vector2(0.36f, 0.75f), armorDark,   4);
        CreatePart(legBackPivot, "06_LegR_KneeGuard", "Diamond",  new Vector2(0.26f, -0.57f),  15f,  new Vector2(0.38f, 0.42f), armorSilver, 6);
        CreatePart(legBackPivot, "07_LegR_KneeGold",  "Diamond",  new Vector2(0.26f, -0.57f),  15f,  new Vector2(0.20f, 0.24f), goldTrim,    7);
        CreatePart(legBackPivot, "08_LegR_Greave",    "Capsule",  new Vector2(0.36f, -1.00f),  12f,  new Vector2(0.32f, 0.78f), armorSilver, 5);
        CreatePart(legBackPivot, "09_LegR_Boot",      "Triangle", new Vector2(0.50f, -1.37f), -75f,  new Vector2(0.32f, 0.55f), armorDark,   6);

        // 3. 앞다리 (LegFront_Pivot 하위) - 5개
        CreatePart(legFrontPivot, "10_LegL_Thigh",     "Capsule",  new Vector2(-0.10f, -0.30f), -18f, new Vector2(0.38f, 0.78f), armorDark,   6);
        CreatePart(legFrontPivot, "11_LegL_KneeGuard", "Diamond",  new Vector2(-0.20f, -0.60f), -10f, new Vector2(0.40f, 0.44f), armorSilver, 8);
        CreatePart(legFrontPivot, "12_LegL_KneeGold",  "Diamond",  new Vector2(-0.20f, -0.60f), -10f, new Vector2(0.22f, 0.25f), goldTrim,    9);
        CreatePart(legFrontPivot, "13_LegL_Greave",    "Capsule",  new Vector2(-0.27f, -1.05f), -6f,  new Vector2(0.34f, 0.80f), armorSilver, 7);
        CreatePart(legFrontPivot, "14_LegL_Boot",      "Triangle", new Vector2(-0.24f, -1.43f), -82f, new Vector2(0.34f, 0.58f), armorDark,   8);

        // 4. 허리 및 요대 스커트 (Hips_Pivot 하위) - 7개
        CreatePart(hipsPivot, "15_Waist_Belt",     "Square",   new Vector2(0.05f, -0.35f),  -4f,  new Vector2(0.86f, 0.16f), leather,     12);
        CreatePart(hipsPivot, "16_Waist_Buckle",   "Square",   new Vector2(0.12f, -0.36f),  -4f,  new Vector2(0.20f, 0.20f), goldTrim,    13);
        CreatePart(hipsPivot, "17_Tabard_Center",  "Triangle", new Vector2(0.12f, -0.78f), 176f,  new Vector2(0.46f, 0.78f), royalBlue,   11);
        CreatePart(hipsPivot, "18_Tabard_Trim",    "Triangle", new Vector2(0.12f, -0.82f), 176f,  new Vector2(0.30f, 0.65f), goldTrim,    12);
        CreatePart(hipsPivot, "19_Tasset_Left",    "Square",   new Vector2(-0.32f, -0.66f), -16f, new Vector2(0.42f, 0.52f), armorSilver, 13);
        CreatePart(hipsPivot, "20_Tasset_Right",   "Square",   new Vector2(0.46f, -0.62f),  18f,  new Vector2(0.38f, 0.48f), armorSilver, 13);
        CreatePart(hipsPivot, "21_Tasset_TrimL",   "Square",   new Vector2(-0.34f, -0.88f), -16f, new Vector2(0.44f, 0.08f), goldTrim,    14);

        // 5. 상체 흉갑 및 스카프 (UpperBody_Pivot 하위) - 5개
        CreatePart(upperBodyPivot, "22_Torso_Base",     "Hexagon",  new Vector2(0.00f, 0.40f),   -4f,  new Vector2(0.95f, 0.95f), armorSilver, 15);
        CreatePart(upperBodyPivot, "23_Torso_ChestGold","Diamond",  new Vector2(0.09f, 0.45f),   -4f,  new Vector2(0.68f, 0.48f), goldTrim,    16);
        CreatePart(upperBodyPivot, "24_Torso_Core",     "Diamond",  new Vector2(0.10f, 0.45f),   -4f,  new Vector2(0.54f, 0.36f), armorSilver, 17);
        CreatePart(upperBodyPivot, "25_Scarf_Wrap",     "Capsule",  new Vector2(0.01f, 0.81f),   86f,  new Vector2(0.28f, 0.76f), royalBlue,   18);
        CreatePart(upperBodyPivot, "26_Scarf_Fold",     "Triangle", new Vector2(0.13f, 0.71f),  165f,  new Vector2(0.36f, 0.32f), darkBlue,    19);

        // 6. 머리 및 날개 투구 (Head_Pivot 하위) - 9개
        CreatePart(headPivot, "27_Head_Face",      "Circle",   new Vector2(0.02f, 0.22f),   0f,   new Vector2(0.56f, 0.60f), skinTone,    20);
        CreatePart(headPivot, "28_Head_Hair",      "Circle",   new Vector2(-0.14f, 0.28f),  15f,  new Vector2(0.52f, 0.56f), hairBrown,   21);
        CreatePart(headPivot, "29_Head_Eye",       "Square",   new Vector2(0.16f, 0.23f),   -5f,  new Vector2(0.10f, 0.05f), leather,     22);
        CreatePart(headPivot, "30_Helmet_Dome",    "Circle",   new Vector2(-0.04f, 0.44f),  8f,   new Vector2(0.72f, 0.62f), armorSilver, 23);
        CreatePart(headPivot, "31_Helmet_Crest",   "Capsule",  new Vector2(-0.02f, 0.68f),  -8f,  new Vector2(0.16f, 0.55f), goldTrim,    24);
        CreatePart(headPivot, "32_Helmet_Visor",   "Square",   new Vector2(0.14f, 0.40f),  -12f,  new Vector2(0.42f, 0.22f), armorDark,   25);
        CreatePart(headPivot, "33_Helmet_Cheek",   "Triangle", new Vector2(-0.08f, 0.16f), 175f,  new Vector2(0.28f, 0.36f), armorSilver, 24);
        CreatePart(headPivot, "34_Helmet_WingTop", "Triangle", new Vector2(-0.36f, 0.64f),  38f,  new Vector2(0.28f, 0.68f), armorSilver, 26);
        CreatePart(headPivot, "35_Helmet_WingLow", "Triangle", new Vector2(-0.40f, 0.48f),  55f,  new Vector2(0.22f, 0.52f), goldTrim,    25);

        // 7. 검 잡는 팔 및 크리스탈 검 (SwordArm_Pivot 하위) - 10개
        CreatePart(swordArmPivot, "36_PauldronL_Base", "Circle",   new Vector2(-0.03f, 0.06f),  15f,  new Vector2(0.58f, 0.52f), armorSilver, 30);
        CreatePart(swordArmPivot, "37_PauldronL_Rim",  "Square",   new Vector2(-0.05f, -0.10f), 15f,  new Vector2(0.56f, 0.10f), goldTrim,    31);
        CreatePart(swordArmPivot, "38_ArmL_Upper",     "Capsule",  new Vector2(-0.05f, -0.28f), 12f,  new Vector2(0.28f, 0.52f), armorDark,   28);
        CreatePart(swordArmPivot, "39_ArmL_Gauntlet",  "Capsule",  new Vector2(0.09f, -0.58f), -58f,  new Vector2(0.26f, 0.54f), armorSilver, 29);
        CreatePart(swordArmPivot, "40_ArmL_Hand",      "Circle",   new Vector2(0.33f, -0.66f),   0f,  new Vector2(0.22f, 0.22f), armorSilver, 32);

        CreatePart(swordArmPivot, "41_Sword_Pommel",   "Diamond",  new Vector2(0.15f, -0.80f), -42f,  new Vector2(0.18f, 0.18f), goldTrim,    34);
        CreatePart(swordArmPivot, "42_Sword_Grip",     "Square",   new Vector2(0.29f, -0.68f), -42f,  new Vector2(0.10f, 0.36f), leather,     33);
        CreatePart(swordArmPivot, "43_Sword_Guard",    "Diamond",  new Vector2(0.45f, -0.54f), -42f,  new Vector2(0.54f, 0.22f), goldTrim,    35);
        CreatePart(swordArmPivot, "44_Sword_Blade",    "Diamond",  new Vector2(1.11f,  0.04f), -42f,  new Vector2(0.32f, 1.85f), crystalCyan, 34);
        CreatePart(swordArmPivot, "45_Sword_Core",     "Diamond",  new Vector2(1.11f,  0.04f), -42f,  new Vector2(0.12f, 1.65f), crystalCore, 36);

        // 8. 방패 팔 및 원형 방패 (ShieldArm_Pivot 하위) - 5개
        CreatePart(shieldArmPivot, "46_PauldronR_Base", "Circle",   new Vector2(-0.01f, 0.09f), -15f,  new Vector2(0.48f, 0.46f), armorSilver, 37);
        CreatePart(shieldArmPivot, "47_Shield_Rim",     "Circle",   new Vector2(0.35f, -0.50f), -12f,  new Vector2(1.05f, 1.38f), armorSilver, 38);
        CreatePart(shieldArmPivot, "48_Shield_Wood",    "Circle",   new Vector2(0.35f, -0.50f), -12f,  new Vector2(0.88f, 1.18f), woodBrown,   39);
        CreatePart(shieldArmPivot, "49_Shield_Cross",   "Square",   new Vector2(0.35f, -0.50f), -12f,  new Vector2(0.92f, 0.14f), armorDark,   40);
        CreatePart(shieldArmPivot, "50_Shield_Boss",    "Hexagon",  new Vector2(0.35f, -0.50f), -12f,  new Vector2(0.34f, 0.42f), armorSilver, 41);

        // 애니메이션 클립 생성 (Idle, Walk, Run, UpperBody Attack)
        AnimationClip idleClip   = CreateIdleClip();
        AnimationClip walkClip   = CreateLocomotionClip("Knight_Walk", 0.55f, 26f, 0.06f);
        AnimationClip runClip    = CreateLocomotionClip("Knight_Run", 0.36f, 48f, 0.11f);
        AnimationClip attackClip = CreateUpperBodyAttackClip();

        // 아바타 마스크 생성 (팔과 다리 분리: 다리는 비활성화, 상체/양팔만 활성화)
        AvatarMask upperBodyMask = CreateUpperBodyAvatarMask(root);

        // 애니메이터 컨트롤러 생성 (Base Layer: BlendTree Locomotion / UpperBody Layer: AvatarMask Attack)
        AnimatorController controller = CreateAnimatorController(idleClip, walkClip, runClip, attackClip, upperBodyMask);

        Animator animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        // New Input System 기반 컨트롤러 부착
        root.AddComponent<FantasyKnight2DController>();

        // 프리팹 에셋으로도 저장
        string prefabPath = $"{OutputFolder}/FantasyKnight2D.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefabPath, InteractionMode.AutomatedAction);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeGameObject = root;
        Debug.Log($"[FantasyKnight2D] 총 {partCount}개의 2D 스프라이트, BlendTree Locomotion, AvatarMask 분리 공격, 프리팹이 '{OutputFolder}'에 생성되었습니다.");
    }

    private static GameObject CreatePivot(GameObject parent, string name, Vector2 localPos)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent.transform);
        pivot.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        pivot.transform.localRotation = Quaternion.identity;
        pivot.transform.localScale = Vector3.one;
        return pivot;
    }

    private static void CreatePart(GameObject parent, string name, string shapeName, Vector2 localPos, float zRot, Vector2 scale, Color color, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform);
        obj.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        obj.transform.localRotation = Quaternion.Euler(0f, 0f, zRot);
        obj.transform.localScale = new Vector3(scale.x, scale.y, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = GetBuiltIn2DSprite(shapeName);
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        partCount++;
    }

    private static AnimationClip CreateIdleClip()
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        float duration = 1.6f;
        SetLocalYCurve(clip, "Hips_Pivot/UpperBody_Pivot", duration, -0.25f, -0.21f);
        SetZRotationCurve(clip, "Hips_Pivot/UpperBody_Pivot/SwordArm_Pivot", duration, 0f, 4f, 0f);
        SetZRotationCurve(clip, "Hips_Pivot/UpperBody_Pivot/ShieldArm_Pivot", duration, 0f, -3f, 0f);
        SetZRotationCurve(clip, "Hips_Pivot/UpperBody_Pivot/Cape_Pivot", duration, 0f, 5f, 0f);

        AssetDatabase.CreateAsset(clip, $"{OutputFolder}/Knight_Idle.anim");
        return clip;
    }

    private static AnimationClip CreateLocomotionClip(string clipName, float duration, float legSwingAngle, float bobAmount)
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        float half = duration * 0.5f;

        // 다리 교차 스윙 (LegFront vs LegBack)
        AnimationCurve frontLegCurve = new AnimationCurve(
            new Keyframe(0f, legSwingAngle),
            new Keyframe(half, -legSwingAngle),
            new Keyframe(duration, legSwingAngle)
        );
        clip.SetCurve("Hips_Pivot/LegFront_Pivot", typeof(Transform), "localEulerAnglesRaw.z", frontLegCurve);

        AnimationCurve backLegCurve = new AnimationCurve(
            new Keyframe(0f, -legSwingAngle),
            new Keyframe(half, legSwingAngle),
            new Keyframe(duration, -legSwingAngle)
        );
        clip.SetCurve("Hips_Pivot/LegBack_Pivot", typeof(Transform), "localEulerAnglesRaw.z", backLegCurve);

        // 골반 상하 바운스
        AnimationCurve hipsYCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(duration * 0.25f, bobAmount),
            new Keyframe(half, 0f),
            new Keyframe(duration * 0.75f, bobAmount),
            new Keyframe(duration, 0f)
        );
        clip.SetCurve("Hips_Pivot", typeof(Transform), "localPosition.y", hipsYCurve);

        // 달리기/걷기 시 기본 팔 흔들림 (상체 공격 레이어가 재생될 때는 AvatarMask로 덮어씌워짐)
        AnimationCurve swordArmSwing = new AnimationCurve(
            new Keyframe(0f, -legSwingAngle * 0.35f),
            new Keyframe(half, legSwingAngle * 0.35f),
            new Keyframe(duration, -legSwingAngle * 0.35f)
        );
        clip.SetCurve("Hips_Pivot/UpperBody_Pivot/SwordArm_Pivot", typeof(Transform), "localEulerAnglesRaw.z", swordArmSwing);

        AnimationCurve shieldArmSwing = new AnimationCurve(
            new Keyframe(0f, legSwingAngle * 0.25f),
            new Keyframe(half, -legSwingAngle * 0.25f),
            new Keyframe(duration, legSwingAngle * 0.25f)
        );
        clip.SetCurve("Hips_Pivot/UpperBody_Pivot/ShieldArm_Pivot", typeof(Transform), "localEulerAnglesRaw.z", shieldArmSwing);

        // 망토 펄럭임
        SetZRotationCurve(clip, "Hips_Pivot/UpperBody_Pivot/Cape_Pivot", duration, 8f, 16f, 8f);

        AssetDatabase.CreateAsset(clip, $"{OutputFolder}/{clipName}.anim");
        return clip;
    }

    private static AnimationClip CreateUpperBodyAttackClip()
    {
        AnimationClip clip = new AnimationClip { frameRate = 60f };
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        // 검 팔 베기 모션 (준비 -> 강타 -> 복귀)
        AnimationCurve slashCurve = new AnimationCurve(
            new Keyframe(0.00f, 0f),
            new Keyframe(0.10f, 52f),
            new Keyframe(0.22f, -78f),
            new Keyframe(0.38f, 0f)
        );
        clip.SetCurve("Hips_Pivot/UpperBody_Pivot/SwordArm_Pivot", typeof(Transform), "localEulerAnglesRaw.z", slashCurve);

        // 방패 팔 균형 반동
        AnimationCurve shieldGuardCurve = new AnimationCurve(
            new Keyframe(0.00f, 0f),
            new Keyframe(0.10f, -18f),
            new Keyframe(0.22f, 24f),
            new Keyframe(0.38f, 0f)
        );
        clip.SetCurve("Hips_Pivot/UpperBody_Pivot/ShieldArm_Pivot", typeof(Transform), "localEulerAnglesRaw.z", shieldGuardCurve);

        // 상체 허리 비틀림 반동
        AnimationCurve torsoTwistCurve = new AnimationCurve(
            new Keyframe(0.00f, 0f),
            new Keyframe(0.10f, 10f),
            new Keyframe(0.22f, -14f),
            new Keyframe(0.38f, 0f)
        );
        clip.SetCurve("Hips_Pivot/UpperBody_Pivot", typeof(Transform), "localEulerAnglesRaw.z", torsoTwistCurve);

        AssetDatabase.CreateAsset(clip, $"{OutputFolder}/Knight_UpperBody_Attack.anim");
        return clip;
    }

    private static AvatarMask CreateUpperBodyAvatarMask(GameObject root)
    {
        AvatarMask mask = new AvatarMask();
        mask.AddTransformPath(root.transform, true);

        for (int i = 0; i < mask.transformCount; i++)
        {
            string path = mask.GetTransformPath(i);
            bool isUpperBody = path.Contains("UpperBody_Pivot");
            mask.SetTransformActive(i, isUpperBody);
        }

        AssetDatabase.CreateAsset(mask, $"{OutputFolder}/Knight_UpperBodyMask.mask");
        return mask;
    }

    private static AnimatorController CreateAnimatorController(
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip runClip,
        AnimationClip attackClip,
        AvatarMask upperBodyMask)
    {
        string controllerPath = $"{OutputFolder}/FantasyKnight2D_Animator.controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        // Layer 0: Base Layer (1D BlendTree Locomotion: Idle -> Walk -> Run)
        AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
        BlendTree locomotionTree;
        AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion_BlendTree", out locomotionTree, 0);
        locomotionTree.blendType = BlendTreeType.Simple1D;
        locomotionTree.blendParameter = "Speed";
        locomotionTree.useAutomaticThresholds = false;

        locomotionTree.AddChild(idleClip, 0.0f);
        locomotionTree.AddChild(walkClip, 0.4f);
        locomotionTree.AddChild(runClip, 1.0f);

        baseSm.defaultState = locomotionState;

        // Layer 1: UpperBody Attack Layer (AvatarMask 적용으로 이동 중에도 상체만 독립 공격)
        controller.AddLayer("UpperBody_AttackLayer");
        AnimatorControllerLayer[] layers = controller.layers;
        layers[1].defaultWeight = 1.0f;
        layers[1].avatarMask = upperBodyMask;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine upperSm = controller.layers[1].stateMachine;
        AnimatorState emptyState = upperSm.AddState("UpperBody_Empty");
        AnimatorState attackState = upperSm.AddState("UpperBody_Attack");
        attackState.motion = attackClip;
        upperSm.defaultState = emptyState;

        AnimatorStateTransition toAttack = upperSm.AddAnyStateTransition(attackState);
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        toAttack.hasExitTime = false;
        toAttack.duration = 0.04f;
        toAttack.canTransitionToSelf = true;

        AnimatorStateTransition toEmpty = attackState.AddTransition(emptyState);
        toEmpty.hasExitTime = true;
        toEmpty.exitTime = 0.92f;
        toEmpty.duration = 0.08f;

        return controller;
    }

    private static void SetLocalYCurve(AnimationClip clip, string path, float duration, float startY, float peakY)
    {
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, startY),
            new Keyframe(duration * 0.5f, peakY),
            new Keyframe(duration, startY)
        );
        clip.SetCurve(path, typeof(Transform), "localPosition.y", curve);
    }

    private static void SetZRotationCurve(AnimationClip clip, string path, float duration, float startZ, float midZ, float endZ)
    {
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, startZ),
            new Keyframe(duration * 0.5f, midZ),
            new Keyframe(duration, endZ)
        );
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", curve);
    }

    private static void EnsureFolder(string folderPath)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            string parent = Path.GetDirectoryName(folderPath).Replace("\\", "/");
            string folderName = Path.GetFileName(folderPath);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static Sprite GetBuiltIn2DSprite(string shapeName)
    {
        if (spriteCache.TryGetValue(shapeName, out Sprite cached) && cached != null)
            return cached;

        string[] searchPaths = new string[]
        {
            $"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/{shapeName}.png",
            $"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/{shapeName}.png"
        };

        foreach (string path in searchPaths)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null)
            {
                spriteCache[shapeName] = s;
                return s;
            }
        }

        string[] guids = AssetDatabase.FindAssets($"{shapeName} t:Sprite");
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (assetPath.Contains("2d.sprite") && assetPath.EndsWith($"/{shapeName}.png"))
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (s != null)
                {
                    spriteCache[shapeName] = s;
                    return s;
                }
            }
        }

        Debug.LogWarning($"'{shapeName}' 기본 2D 스프라이트를 찾지 못했습니다.");
        return null;
    }
}
