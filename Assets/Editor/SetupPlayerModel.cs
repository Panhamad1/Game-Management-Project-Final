using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupPlayerModel
{
    private const string Folder = "Assets/Models/Player";
    private const string ProFolder = Folder + "/ProPack";
    private const string TexturesFolder = Folder + "/Textures";
    private const string MaterialsFolder = Folder + "/Materials";
    private const string GrassTexPath = Folder + "/GrassTestTexture.png";
    private const string GrassMatPath = Folder + "/GrassTest.mat";
    private const string MaskPath = Folder + "/UpperBodyMask.mask";
    private const string ModelPath = Folder + "/Knight D Pelegrini.fbx";
    private const string ControllerPath = Folder + "/PlayerAnimator.controller";
    private const string ScenePath = "Assets/Scenes/PlayerTest.unity";

    private const string IdlePath = ProFolder + "/sword and shield idle.fbx";
    private const string Walk1Path = ProFolder + "/sword and shield walk.fbx";
    private const string Walk2Path = ProFolder + "/sword and shield walk (2).fbx";
    private const string Run1Path = ProFolder + "/sword and shield run.fbx";
    private const string Run2Path = ProFolder + "/sword and shield run (2).fbx";
    private const string Strafe1Path = ProFolder + "/sword and shield strafe.fbx";
    private const string Strafe2Path = ProFolder + "/sword and shield strafe (2).fbx";
    private const string Strafe3Path = ProFolder + "/sword and shield strafe (3).fbx";
    private const string Strafe4Path = ProFolder + "/sword and shield strafe (4).fbx";
    private const string BlockIdlePath = ProFolder + "/sword and shield block idle.fbx";
    private const string BlockImpactPath = ProFolder + "/sword and shield block (2).fbx";
    private const string Slash1Path = ProFolder + "/sword and shield slash (2).fbx";
    private const string Slash2Path = ProFolder + "/sword and shield attack (2).fbx";
    private const string Slash3Path = ProFolder + "/sword and shield attack (3).fbx";
    private const string ImpactPath = ProFolder + "/sword and shield impact.fbx";
    private const string DeathPath = ProFolder + "/sword and shield death.fbx";

    [MenuItem("Tools/Arena of Iron/Setup Player Model & Animator")]
    public static void Setup()
    {
        AssetDatabase.Refresh();
        EnsureFolder(TexturesFolder);
        EnsureFolder(MaterialsFolder);

        ConfigureHumanoid(ModelPath, loop: false, isCharacter: true);
        FixModelMaterials();

        ConfigureHumanoid(IdlePath, loop: true, isCharacter: false);
        ConfigureHumanoid(Walk1Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Walk2Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Run1Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Run2Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Strafe1Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Strafe2Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Strafe3Path, loop: true, isCharacter: false);
        ConfigureHumanoid(Strafe4Path, loop: true, isCharacter: false);
        ConfigureHumanoid(BlockIdlePath, loop: true, isCharacter: false);
        ConfigureHumanoid(BlockImpactPath, loop: false, isCharacter: false);
        ConfigureHumanoid(Slash1Path, loop: false, isCharacter: false);
        ConfigureHumanoid(Slash2Path, loop: false, isCharacter: false);
        ConfigureHumanoid(Slash3Path, loop: false, isCharacter: false);
        ConfigureHumanoid(ImpactPath, loop: false, isCharacter: false);
        ConfigureHumanoid(DeathPath, loop: false, isCharacter: false);

        // Upright normal swings (Hits 1 & 2) + random finisher (Hit 3: jump attack OR spin slash).
        string slash1 = ProFolder + "/sword and shield slash (3).fbx";
        string slash2 = ProFolder + "/sword and shield slash (4).fbx";
        string finisherJump = ProFolder + "/sword and shield attack.fbx";
        string finisherSpin = ProFolder + "/sword and shield slash (2).fbx";
        ConfigureHumanoid(slash1, loop: false, isCharacter: false);
        ConfigureHumanoid(slash2, loop: false, isCharacter: false);
        ConfigureHumanoid(finisherJump, loop: false, isCharacter: false);
        ConfigureHumanoid(finisherSpin, loop: false, isCharacter: false);

        var upperMask = CreateUpperBodyMask();
        var controller = BuildAnimatorController(upperMask, slash1, slash2, finisherJump, finisherSpin);
        AttachModelToPlayer(controller);
        ApplyGrassToFloor();
        SetupTrainingDummy();
        SetupCinemachineCamera.Setup();

        AssetDatabase.SaveAssets();
        Debug.Log("PRO SWORD & SHIELD SETUP COMPLETE");
    }

    private static void ConfigureHumanoid(string path, bool loop, bool isCharacter)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("ModelImporter not found for: " + path);
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = isCharacter
            ? ModelImporterAvatarSetup.CreateFromThisModel
            : ModelImporterAvatarSetup.CopyFromOther;

        if (isCharacter)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.ExtractTextures(TexturesFolder);
        }
        else
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar != null)
                importer.sourceAvatar = avatar;

            var clips = importer.defaultClipAnimations;
            if (clips.Length > 0)
            {
                clips[0].loopTime = loop;
                clips[0].lockRootRotation = true;
                clips[0].keepOriginalOrientation = false;
                clips[0].lockRootHeightY = true;
                // Keep false so Unity strips forward travel into root motion,
                // which applyRootMotion = false cleanly discards (no teleport snap-back).
                clips[0].lockRootPositionXZ = false;
                importer.clipAnimations = clips;
            }
        }

        importer.SaveAndReimport();
    }

    private static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    private static AvatarMask CreateUpperBodyMask()
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, MaskPath);
        }

        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);

        // Keep legs and root on Base Layer so walking/strafing plays smoothly while blocking.
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);
        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static AnimatorController BuildAnimatorController(AvatarMask upperMask, string slash1Path, string slash2Path, string finisherJumpPath, string finisherSpinPath)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsBlocking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("ComboStep", AnimatorControllerParameterType.Int);
        controller.AddParameter("FinisherVariant", AnimatorControllerParameterType.Int);
        controller.AddParameter("BlockImpact", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

        // Base Layer: 2D Freeform Directional Blend Tree (walk/back/strafe default, Shift to run).
        var sm = controller.layers[0].stateMachine;
        var locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.FreeformDirectional2D;
        tree.blendParameter = "MoveX";
        tree.blendParameterY = "MoveY";
        sm.defaultState = locomotionState;

        var idleClip = LoadClip(IdlePath);
        if (idleClip != null)
            tree.AddChild(idleClip, Vector2.zero);

        AddDirectionalPair(tree, Walk1Path, Walk2Path, isHorizontal: false, magnitude: 0.5f);
        AddDirectionalPair(tree, Run1Path, Run2Path, isHorizontal: false, magnitude: 1.0f);

        var strafeClips = new[] { Strafe1Path, Strafe2Path, Strafe3Path, Strafe4Path }
            .Select(LoadClip)
            .Where(c => c != null)
            .ToList();

        foreach (var c in strafeClips)
        {
            Vector2 dir = new Vector2(c.averageSpeed.x, c.averageSpeed.z);
            float speed = dir.magnitude;
            if (speed < 0.05f)
                continue;

            float tier = speed < 2.0f ? 0.5f : 1.0f;
            tree.AddChild(c, dir.normalized * tier);
        }

        // Upright swings for Hits 1 & 2; Hit 3 randomly picks Jump (0) or Spin (1) finisher.
        AddComboSlash(sm, "Slash1", slash1Path, comboStep: 1, locomotionState, speed: 1.35f);
        AddComboSlash(sm, "Slash2", slash2Path, comboStep: 2, locomotionState, speed: 1.35f);
        AddComboFinisher(sm, "FinisherJump", finisherJumpPath, variant: 0, locomotionState, speed: 1.35f);
        AddComboFinisher(sm, "FinisherSpin", finisherSpinPath, variant: 1, locomotionState, speed: 1.4f);

        var impact = AddState(sm, "Impact", ImpactPath);
        var toImpact = sm.AddAnyStateTransition(impact);
        toImpact.hasExitTime = false;
        toImpact.duration = 0.08f;
        toImpact.canTransitionToSelf = false;
        toImpact.AddCondition(AnimatorConditionMode.If, 0, "Hit");
        toImpact.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        AddExitTransition(impact, locomotionState, exitTime: 0.85f);

        var death = AddState(sm, "Death", DeathPath);
        var toDeath = sm.AddAnyStateTransition(death);
        toDeath.hasExitTime = false;
        toDeath.duration = 0.1f;
        toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "Die");

        // Upper Body Layer: holds looping Block Idle while moving slowly, plus Block Impact on hit/parry.
        var layers = controller.layers;
        var blockLayer = new AnimatorControllerLayer
        {
            name = "UpperBodyBlock",
            defaultWeight = 1f,
            avatarMask = upperMask,
            blendingMode = AnimatorLayerBlendingMode.Override,
            stateMachine = new AnimatorStateMachine { name = "UpperBodyBlock" }
        };
        AssetDatabase.AddObjectToAsset(blockLayer.stateMachine, controller);
        var bsm = blockLayer.stateMachine;

        var emptyState = bsm.AddState("Empty");
        var blockIdle = AddState(bsm, "BlockIdle", BlockIdlePath);
        var blockImpact = AddState(bsm, "BlockImpact", BlockImpactPath);
        bsm.defaultState = emptyState;

        var enterBlock = emptyState.AddTransition(blockIdle);
        enterBlock.hasExitTime = false;
        enterBlock.duration = 0.12f;
        enterBlock.AddCondition(AnimatorConditionMode.If, 0, "IsBlocking");

        var exitBlock = blockIdle.AddTransition(emptyState);
        exitBlock.hasExitTime = false;
        exitBlock.duration = 0.12f;
        exitBlock.AddCondition(AnimatorConditionMode.IfNot, 0, "IsBlocking");

        var toBlockImpact = bsm.AddAnyStateTransition(blockImpact);
        toBlockImpact.hasExitTime = false;
        toBlockImpact.duration = 0.05f;
        toBlockImpact.canTransitionToSelf = false;
        toBlockImpact.AddCondition(AnimatorConditionMode.If, 0, "BlockImpact");
        toBlockImpact.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");

        var backToBlock = blockImpact.AddTransition(blockIdle);
        backToBlock.hasExitTime = true;
        backToBlock.exitTime = 0.85f;
        backToBlock.duration = 0.1f;
        backToBlock.AddCondition(AnimatorConditionMode.If, 0, "IsBlocking");

        var backToEmpty = blockImpact.AddTransition(emptyState);
        backToEmpty.hasExitTime = true;
        backToEmpty.exitTime = 0.85f;
        backToEmpty.duration = 0.12f;
        backToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsBlocking");

        controller.layers = layers.Append(blockLayer).ToArray();
        return controller;
    }

    private static AnimationClip PickForwardClip(string pathA, string pathB)
    {
        var clipA = LoadClip(pathA);
        var clipB = LoadClip(pathB);
        if (clipA == null) return clipB;
        if (clipB == null) return clipA;
        return clipA.averageSpeed.z >= clipB.averageSpeed.z ? clipA : clipB;
    }

    private static void AddDirectionalPair(BlendTree tree, string pathA, string pathB, bool isHorizontal, float magnitude)
    {
        var clipA = LoadClip(pathA);
        var clipB = LoadClip(pathB);
        if (clipA == null || clipB == null)
            return;

        float valA = isHorizontal ? clipA.averageSpeed.x : clipA.averageSpeed.z;
        float valB = isHorizontal ? clipB.averageSpeed.x : clipB.averageSpeed.z;
        var positive = valA >= valB ? clipA : clipB;
        var negative = valA >= valB ? clipB : clipA;

        Vector2 posVec = isHorizontal ? new Vector2(magnitude, 0f) : new Vector2(0f, magnitude);
        tree.AddChild(positive, posVec);
        tree.AddChild(negative, -posVec);

        Debug.Log($"Assigned {(isHorizontal ? "strafe" : "move")} ({magnitude}): += {positive.name} ({valA:F2}), -= {negative.name} ({valB:F2})");
    }

    private static void AddComboSlash(AnimatorStateMachine sm, string name, string path, int comboStep, AnimatorState returnState, float speed)
    {
        var state = AddState(sm, name, path);
        state.speed = speed;
        var enter = sm.AddAnyStateTransition(state);
        enter.hasExitTime = false;
        enter.duration = 0.08f;
        enter.canTransitionToSelf = false;
        enter.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        enter.AddCondition(AnimatorConditionMode.Equals, comboStep, "ComboStep");
        enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        AddExitTransition(state, returnState, exitTime: 0.88f);
    }

    private static void AddComboFinisher(AnimatorStateMachine sm, string name, string path, int variant, AnimatorState returnState, float speed)
    {
        var state = AddState(sm, name, path);
        state.speed = speed;
        var enter = sm.AddAnyStateTransition(state);
        enter.hasExitTime = false;
        enter.duration = 0.08f;
        enter.canTransitionToSelf = false;
        enter.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        enter.AddCondition(AnimatorConditionMode.Equals, 3, "ComboStep");
        enter.AddCondition(AnimatorConditionMode.Equals, variant, "FinisherVariant");
        enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        AddExitTransition(state, returnState, exitTime: 0.88f);
    }

    private static AnimatorState AddState(AnimatorStateMachine sm, string name, string clipPath)
    {
        var state = sm.AddState(name);
        state.motion = LoadClip(clipPath);
        return state;
    }

    private static void AddExitTransition(AnimatorState from, AnimatorState to, float exitTime)
    {
        var exit = from.AddTransition(to);
        exit.hasExitTime = true;
        exit.exitTime = exitTime;
        exit.duration = 0.12f;
    }

    private static void FixModelMaterials()
    {
        EnsureFolder(TexturesFolder);
        EnsureFolder(MaterialsFolder);

        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
            return;

        importer.ExtractTextures(TexturesFolder);
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            Debug.LogError("URP Lit shader not found.");
            return;
        }

        var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(t => t != null)
            .ToList();

        var modelAssets = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Material>().ToList();
        foreach (var mat in modelAssets)
        {
            string matPath = $"{MaterialsFolder}/{mat.name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing == null)
            {
                existing = new Material(urpLit);
                AssetDatabase.CreateAsset(existing, matPath);
            }
            else
            {
                existing.shader = urpLit;
            }

            Texture mainTex = mat.mainTexture;
            if (mainTex == null)
            {
                mainTex = textures.FirstOrDefault(t =>
                    t.name.ToLowerInvariant().Contains("diffuse") ||
                    t.name.ToLowerInvariant().Contains("albedo") ||
                    t.name.ToLowerInvariant().Contains("color") ||
                    t.name.ToLowerInvariant().Contains("d_"));
            }
            if (mainTex == null && textures.Count > 0)
                mainTex = textures[0];

            var normalTex = textures.FirstOrDefault(t =>
                t.name.ToLowerInvariant().Contains("normal") ||
                t.name.ToLowerInvariant().Contains("bump"));

            if (mainTex != null)
            {
                existing.SetTexture("_BaseMap", mainTex);
                existing.SetColor("_BaseColor", Color.white);
            }
            if (normalTex != null)
            {
                string normalPath = AssetDatabase.GetAssetPath(normalTex);
                var texImp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (texImp != null && texImp.textureType != TextureImporterType.NormalMap)
                {
                    texImp.textureType = TextureImporterType.NormalMap;
                    texImp.SaveAndReimport();
                    normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                }
                existing.SetTexture("_BumpMap", normalTex);
                existing.EnableKeyword("_NORMALMAP");
            }

            existing.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(existing);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(mat), existing);
        }

        importer.SaveAndReimport();
    }

    private static void ApplyGrassToFloor()
    {
        const int size = 512;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
        var rng = new System.Random(42);
        var pixels = new Color[size * size];

        Color deepGrass = new Color(0.14f, 0.28f, 0.09f);
        Color midGrass = new Color(0.22f, 0.42f, 0.13f);
        Color lightGrass = new Color(0.36f, 0.54f, 0.18f);
        Color soilTint = new Color(0.24f, 0.22f, 0.11f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                float n2 = Mathf.PerlinNoise(x * 0.12f + 17f, y * 0.12f + 29f);
                float patch = Mathf.Clamp01(n1 * 0.65f + n2 * 0.35f);

                Color c = Color.Lerp(deepGrass, midGrass, patch);
                if (patch > 0.68f)
                    c = Color.Lerp(c, lightGrass, (patch - 0.68f) * 2.2f);
                else if (patch < 0.22f)
                    c = Color.Lerp(c, soilTint, (0.22f - patch) * 1.4f);

                pixels[y * size + x] = c;
            }
        }

        for (int i = 0; i < 6500; i++)
        {
            int bx = rng.Next(size);
            int by = rng.Next(size);
            int height = rng.Next(4, 12);
            int lean = rng.Next(-1, 2);
            Color blade = Color.Lerp(deepGrass, lightGrass, (float)rng.NextDouble());

            for (int s = 0; s < height; s++)
            {
                int px = (bx + lean * s / 3 + size) % size;
                int py = (by + s) % size;
                pixels[py * size + px] = Color.Lerp(pixels[py * size + px], blade, 0.7f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(GrassTexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(GrassTexPath, ImportAssetOptions.ForceUpdate);
        var grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(GrassTexPath);
        if (grassTex != null)
        {
            var texImp = AssetImporter.GetAtPath(GrassTexPath) as TextureImporter;
            if (texImp != null)
            {
                texImp.wrapMode = TextureWrapMode.Repeat;
                texImp.anisoLevel = 4;
                texImp.SaveAndReimport();
                grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(GrassTexPath);
            }
        }

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GrassMatPath);
        if (mat == null)
        {
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, GrassMatPath);
        }
        else
        {
            mat.shader = urpLit;
        }

        mat.SetTexture("_BaseMap", grassTex);
        mat.SetTextureScale("_BaseMap", new Vector2(12f, 12f));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(mat);

        var scene = EditorSceneManager.OpenScene(ScenePath);
        var floorObj = GameObject.Find("Floor Mesh") ?? GameObject.Find("Test Floor");
        if (floorObj != null)
        {
            var mr = floorObj.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static void AttachModelToPlayer(AnimatorController controller)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("Player not found in " + ScenePath);
            return;
        }

        foreach (var renderer in player.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.gameObject.name == "Placeholder" ||
                renderer.gameObject.name == "Visual" ||
                renderer.GetComponent<MeshFilter>()?.sharedMesh?.name == "Capsule")
                renderer.enabled = false;
        }

        var oldVisual = player.transform.Find("KnightModel");
        if (oldVisual != null)
            Object.DestroyImmediate(oldVisual.gameObject);

        var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelPrefab == null)
        {
            Debug.LogError("Failed to load model prefab at: " + ModelPath);
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, player.transform);
        instance.name = "KnightModel";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        var animator = instance.GetComponent<Animator>();
        if (animator == null)
            animator = instance.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        AttachPlaceholderGear(animator);

        var pm = player.GetComponent<PlayerMovement>();
        if (pm != null)
        {
            var so = new SerializedObject(pm);
            so.FindProperty("moveSpeed").floatValue = 3.8f;
            so.FindProperty("walkSpeed").floatValue = 2.8f;
            so.FindProperty("blockSpeedMultiplier").floatValue = 0.65f;
            so.FindProperty("rotationSpeed").floatValue = 14f;
            so.FindProperty("acceleration").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Update serialized PlayerCombat values in PlayerTest so old values never linger.
        var pc = player.GetComponent<PlayerCombat>();
        if (pc != null)
        {
            var so = new SerializedObject(pc);
            so.FindProperty("enemyLayer").intValue = LayerMask.GetMask("Default");
            so.FindProperty("attackCooldown").floatValue = 0.85f;
            so.FindProperty("attackMoveLockTime").floatValue = 0.85f;
            so.FindProperty("comboResetTime").floatValue = 1.6f;
            so.FindProperty("swingActiveStartNormalized").floatValue = 0.18f;
            so.FindProperty("swingActiveEndNormalized").floatValue = 0.78f;
            so.FindProperty("hitstopDuration").floatValue = 0.045f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupTrainingDummy()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var existing = GameObject.Find("TrainingDummy");
        if (existing != null)
            Object.DestroyImmediate(existing);

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var bodyMat = new Material(urpLit);
        bodyMat.SetColor("_BaseColor", new Color(0.68f, 0.45f, 0.25f));
        bodyMat.SetFloat("_Smoothness", 0.2f);

        var barBgMat = new Material(urpLit);
        barBgMat.SetColor("_BaseColor", new Color(0.15f, 0.15f, 0.15f));

        var barFillMat = new Material(urpLit);
        barFillMat.SetColor("_BaseColor", new Color(0.85f, 0.18f, 0.18f));

        var dummy = new GameObject("TrainingDummy");
        dummy.transform.position = new Vector3(0f, 0f, 3.5f);
        var col = dummy.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1f, 0f);
        col.height = 2f;
        col.radius = 0.45f;

        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(post.GetComponent<Collider>());
        post.name = "Post";
        post.transform.SetParent(dummy.transform, false);
        post.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        post.transform.localScale = new Vector3(0.32f, 0.9f, 0.32f);
        post.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(head.GetComponent<Collider>());
        head.name = "Head";
        head.transform.SetParent(dummy.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        head.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
        head.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

        var arms = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(arms.GetComponent<Collider>());
        arms.name = "Arms";
        arms.transform.SetParent(dummy.transform, false);
        arms.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        arms.transform.localScale = new Vector3(1.25f, 0.18f, 0.18f);
        arms.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

        var barRoot = new GameObject("HealthBar");
        barRoot.transform.SetParent(dummy.transform, false);
        barRoot.transform.localPosition = new Vector3(0f, 2.55f, 0f);

        var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(bg.GetComponent<Collider>());
        bg.name = "Bg";
        bg.transform.SetParent(barRoot.transform, false);
        bg.transform.localScale = new Vector3(1.05f, 0.14f, 0.04f);
        bg.GetComponent<MeshRenderer>().sharedMaterial = barBgMat;

        var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(fill.GetComponent<Collider>());
        fill.name = "Fill";
        fill.transform.SetParent(barRoot.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        fill.transform.localScale = new Vector3(1.0f, 0.10f, 0.04f);
        fill.GetComponent<MeshRenderer>().sharedMaterial = barFillMat;

        dummy.AddComponent<TrainingDummy>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AttachPlaceholderGear(Animator animator)
    {
        if (animator == null || !animator.isHuman)
            return;

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var steelMat = new Material(urpLit);
        steelMat.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.82f));
        steelMat.SetFloat("_Metallic", 0.85f);
        steelMat.SetFloat("_Smoothness", 0.65f);

        var woodMat = new Material(urpLit);
        woodMat.SetColor("_BaseColor", new Color(0.38f, 0.22f, 0.1f));
        woodMat.SetFloat("_Smoothness", 0.2f);

        var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (rightHand != null && rightHand.Find("TempSword") == null)
        {
            var sword = new GameObject("TempSword");
            sword.transform.SetParent(rightHand, false);
            sword.transform.localPosition = new Vector3(0.02f, 0.08f, 0.03f);
            sword.transform.localRotation = Quaternion.Euler(0f, 0f, -15f);

            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            blade.transform.SetParent(sword.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            blade.transform.localScale = new Vector3(0.06f, 0.82f, 0.018f);
            blade.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
            var bladeCol = blade.GetComponent<BoxCollider>();
            bladeCol.isTrigger = true;
            bladeCol.size = new Vector3(7f, 1.45f, 14f);
            bladeCol.enabled = false;
            var rb = blade.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            blade.AddComponent<SwordHitbox>();

            var guard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(guard.GetComponent<Collider>());
            guard.name = "Guard";
            guard.transform.SetParent(sword.transform, false);
            guard.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            guard.transform.localScale = new Vector3(0.22f, 0.035f, 0.045f);
            guard.GetComponent<MeshRenderer>().sharedMaterial = steelMat;

            var hilt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(hilt.GetComponent<Collider>());
            hilt.name = "Hilt";
            hilt.transform.SetParent(sword.transform, false);
            hilt.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            hilt.transform.localScale = new Vector3(0.032f, 0.1f, 0.032f);
            hilt.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        }

        var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (leftHand != null && leftHand.Find("TempShield") == null)
        {
            var shield = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(shield.GetComponent<Collider>());
            shield.name = "TempShield";
            shield.transform.SetParent(leftHand, false);
            shield.transform.localPosition = new Vector3(-0.04f, 0.08f, 0.12f);
            shield.transform.localRotation = Quaternion.Euler(90f, 0f, -20f);
            shield.transform.localScale = new Vector3(0.58f, 0.035f, 0.68f);
            shield.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            var boss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(boss.GetComponent<Collider>());
            boss.name = "Boss";
            boss.transform.SetParent(shield.transform, false);
            boss.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            boss.transform.localScale = new Vector3(0.22f, 2.2f, 0.22f);
            boss.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
        }
    }
}
