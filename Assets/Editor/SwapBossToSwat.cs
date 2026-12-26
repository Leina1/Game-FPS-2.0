using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SwapBossToSwat
{
    private const string FbxPath = "Assets/Models/SwatGuy/Ch15_nonPBR.fbx";
    private const string Folder = "Assets/Models/SwatGuy";
    private const string TexFolder = "Assets/Models/SwatGuy/Textures";
    private const string ControllerPath = "Assets/Animator/GIGN_Animator.controller";
    private const string IdleClipPath = "Assets/Animations/GIGN/Rifle Idle.fbx";
    private const string BossPath = "Assets/Prefabs/Boss_GIGN.prefab";

    [MenuItem("Tools/GIGN/Swap Boss To SWAT")]
    public static void Run()
    {
        ModelImporter mi = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (mi == null) { Debug.LogError("[SwapBoss] FBX not found"); return; }

        // 1. Extract embedded textures
        if (!AssetDatabase.IsValidFolder(TexFolder)) AssetDatabase.CreateFolder(Folder, "Textures");
        mi.ExtractTextures(TexFolder);
        AssetDatabase.Refresh();
        mi.SaveAndReimport();

        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexFolder });
        Texture2D[] texs = texGuids.Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

        // 2. Create URP Lit materials and remap
        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        Material[] embedded = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Material>().ToArray();
        foreach (Material src in embedded)
        {
            string matPath = $"{Folder}/{src.name.Replace(":", "_")}_URP.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                m = new Material(urp);
                AssetDatabase.CreateAsset(m, matPath);
            }
            m.shader = urp;

            Texture baseTex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            if (baseTex == null)
                baseTex = texs.FirstOrDefault(t => t.name.ToLower().Contains("diffuse") || t.name.ToLower().Contains("basecolor") || t.name.ToLower().Contains("albedo"));
            if (baseTex == null && texs.Length > 0)
                baseTex = texs.FirstOrDefault(t => !t.name.ToLower().Contains("normal") && !t.name.ToLower().Contains("spec") && !t.name.ToLower().Contains("gloss"));

            if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
            m.SetColor("_BaseColor", Color.white);

            Texture nrm = src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null;
            if (nrm == null) nrm = texs.FirstOrDefault(t => t.name.ToLower().Contains("normal"));
            if (nrm != null)
            {
                string np = AssetDatabase.GetAssetPath(nrm);
                TextureImporter ti = AssetImporter.GetAtPath(np) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
                m.SetTexture("_BumpMap", nrm);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(m);

            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), m);
        }
        mi.SaveAndReimport();
        AssetDatabase.SaveAssets();

        // 3. Remove stray scene object
        GameObject stray = GameObject.Find("Ch15_nonPBR");
        while (stray != null && stray.transform.parent == null)
        {
            Object.DestroyImmediate(stray);
            stray = GameObject.Find("Ch15_nonPBR");
        }

        // 4. Rebuild Boss prefab
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(IdleClipPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        int enemyLayer = LayerMask.NameToLayer("Enemy");

        GameObject root = PrefabUtility.LoadPrefabContents(BossPath);
        try
        {
            Vector3 savedScale = root.transform.localScale;
            root.transform.localScale = Vector3.one;
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            Transform socket = all.FirstOrDefault(t => t.name == "WeaponSocket");
            if (socket != null) socket.SetParent(root.transform, true);
            foreach (Hitbox hb in root.GetComponentsInChildren<Hitbox>(true))
                Object.DestroyImmediate(hb.gameObject);

            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform c = root.transform.GetChild(i);
                if (c == socket) continue;
                Object.DestroyImmediate(c.gameObject);
            }
            Animator rootAnim = root.GetComponent<Animator>();
            if (rootAnim != null) Object.DestroyImmediate(rootAnim);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            model.name = "Ch15_nonPBR";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            if (avatar != null) anim.avatar = avatar;
            anim.applyRootMotion = false;

            // Sample rifle idle pose so the socket is aligned to the real holding pose
            if (idle != null) idle.SampleAnimation(model, 0f);

            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            Transform hand = bones.FirstOrDefault(t => t.name == "mixamorig:RightHand");
            Transform head = bones.FirstOrDefault(t => t.name == "mixamorig:Head");
            Transform spine = bones.FirstOrDefault(t => t.name == "mixamorig:Spine1");
            EnemyHealth health = root.GetComponent<EnemyHealth>();

            if (socket == null)
            {
                socket = new GameObject("WeaponSocket").transform;
                socket.SetParent(root.transform, false);
            }

            if (hand != null)
            {
                socket.SetParent(hand, false);
                socket.localPosition = Vector3.zero;
                socket.rotation = root.transform.rotation; // barrel points forward
                Vector3 p = hand.lossyScale;
                socket.localScale = new Vector3(1f / p.x, 1f / p.y, 1f / p.z);

                EnemyWeapon ew = root.GetComponent<EnemyWeapon>();
                Transform fp = socket.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "FirePoint");
                if (ew != null && fp != null) ew.firePoint = fp;
            }

            if (head != null)
            {
                GameObject h = new GameObject("HeadHitbox");
                h.transform.SetParent(head, false);
                Vector3 p = head.lossyScale;
                h.transform.localScale = new Vector3(1f / p.x, 1f / p.y, 1f / p.z);
                h.transform.position = head.position + Vector3.up * 0.08f;
                SphereCollider sc = h.AddComponent<SphereCollider>();
                sc.radius = 0.22f;
                Hitbox hb = h.AddComponent<Hitbox>();
                hb.enemyHealth = health;
                hb.damageMultiplier = 2.5f;
            }

            if (spine != null)
            {
                GameObject b = new GameObject("BodyHitbox");
                b.transform.SetParent(spine, false);
                Vector3 p = spine.lossyScale;
                b.transform.localScale = new Vector3(1f / p.x, 1f / p.y, 1f / p.z);
                b.transform.rotation = Quaternion.identity;
                CapsuleCollider cc = b.AddComponent<CapsuleCollider>();
                cc.radius = 0.32f;
                cc.height = 1.15f;
                cc.direction = 1;
                Hitbox hb = b.AddComponent<Hitbox>();
                hb.enemyHealth = health;
                hb.damageMultiplier = 1.0f;
            }

            // Gun now aligned to body forward -> no extra yaw needed
            BossController boss = root.GetComponent<BossController>();
            if (boss != null)
            {
                SerializedObject so = new SerializedObject(boss);
                SerializedProperty yaw = so.FindProperty("aimYawOffset");
                if (yaw != null) { yaw.floatValue = 0f; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            if (enemyLayer >= 0) SetLayer(root, enemyLayer);

            root.transform.localScale = savedScale;
            PrefabUtility.SaveAsPrefabAsset(root, BossPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 5. Ensure Boss_GIGN in scene
        GameObject bossScene = GameObject.Find("Boss_GIGN");
        if (bossScene == null)
        {
            GameObject bp = AssetDatabase.LoadAssetAtPath<GameObject>(BossPath);
            bossScene = (GameObject)PrefabUtility.InstantiatePrefab(bp);
            bossScene.transform.position = new Vector3(28f, 0f, 8f);
        }
        bossScene.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
        if (enemyLayer >= 0) SetLayer(bossScene, enemyLayer);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        SkinnedMeshRenderer smr = fbx.GetComponentInChildren<SkinnedMeshRenderer>(true);
        float h2 = smr != null ? smr.bounds.size.y : -1f;
        Debug.Log($"[SwapBoss] Done. Textures={texs.Length}, Materials={embedded.Length}, AvatarValid={(avatar != null && avatar.isHuman)}, ModelHeight={h2:F2}");
    }

    private static void SetLayer(GameObject o, int layer)
    {
        o.layer = layer;
        foreach (Transform c in o.transform) SetLayer(c.gameObject, layer);
    }
}
