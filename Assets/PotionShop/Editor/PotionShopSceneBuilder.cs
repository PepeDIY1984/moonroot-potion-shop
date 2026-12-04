#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class PotionShopSceneBuilder
{
    private const string ModelPath = "Assets/PotionShop/Models/PotionShop_Reference_Clean.fbx";
    private const string ForestPath = "Assets/PotionShop/Models/PotionShop_ForestBackdrop.fbx";
    private const string ScenePath = "Assets/Scenes/MoonrootPotionShop.unity";
    private const float ShopScale = .3f;
    private const float ShopBaseY = -.5f;

    [MenuItem("Tools/Moonroot Potion Shop/Build First-Person Scene")]
    public static void Build()
    {
        AssetDatabase.Refresh();
        ConfigureSprite("Assets/PotionShop/Art/Mira_FullBody.png", 512);
        ConfigureSprite("Assets/PotionShop/Art/Forest_Customer.png", 256);
        ConfigureSprite("Assets/Resources/PotionShop/Art/Mira_FullBody.png", 512);
        ConfigureSprite("Assets/Resources/PotionShop/Art/Forest_Customer.png", 256);
        ConfigureTreeTextures();
        ConfigureGroundTexture();
        foreach (var tree in new[] { "ForestTree_Oak", "ForestTree_Birch", "ForestTree_Ancient", "ForestShrub_Tile", "ForestMountains_Tile" })
            ConfigureSprite("Assets/Resources/PotionShop/Art/Trees/" + tree + ".png", 128);
        foreach (var character in new[] { "Customer_Fairy", "Customer_MushroomWitch", "Customer_ForestRanger", "Customer_Grandmother" })
            ConfigureSprite("Assets/Resources/PotionShop/Art/Characters/" + character + ".png", 256);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) throw new System.Exception("Blender FBX not imported: " + ModelPath);
        var environment = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
        environment.name = "Moonroot Tree Shop | Blender model";
        environment.transform.position = new Vector3(0f, ShopBaseY, 0f);
        environment.transform.rotation = model.transform.rotation;
        environment.transform.localScale = model.transform.localScale * ShopScale;
        MarkEnvironmentAndAddColliders(environment);
        CreateShopCollisionProxies();
        ApplyTreeMaterial(environment);
        CreateForestAndIvy(environment.transform.position.y);

        ConfigureWorldLighting();
        CreatePostProcessing();
        CreateEntrancePad();
        CreatePlayer();
        CreateDialogueUI();
        CreateCustomerSprite();
        CreateInteractionZones();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Moonroot Potion Shop scene built at " + ScenePath);
    }

    private static void ConfigureSprite(string path, float ppu)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.spritePixelsPerUnit = ppu;
        if (path.Contains("/Characters/") || path.Contains("Mira_FullBody")) importer.isReadable = true;
        importer.SaveAndReimport();
    }

    private static void ConfigureTreeTextures()
    {
        ConfigureTexture("Assets/PotionShop/Art/Textures/TreeBark_Albedo.png", TextureImporterType.Default, true);
        ConfigureTexture("Assets/PotionShop/Art/Textures/TreeBark_Normal.png", TextureImporterType.NormalMap, false);
        ConfigureTexture("Assets/PotionShop/Art/Textures/TreeBark_PackedMask.png", TextureImporterType.Default, false);

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PotionShop/Art/Textures/TreeBark_Albedo.png");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PotionShop/Art/Textures/TreeBark_Normal.png");
        if (!AssetDatabase.IsValidFolder("Assets/PotionShop/Materials"))
            AssetDatabase.CreateFolder("Assets/PotionShop", "Materials");
        const string materialPath = "Assets/PotionShop/Materials/TreeBark_URP.mat";
        var bark = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (bark == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            bark = new Material(shader);
            AssetDatabase.CreateAsset(bark, materialPath);
        }
        if (albedo != null)
        {
            if (bark.HasProperty("_BaseMap")) bark.SetTexture("_BaseMap", albedo);
            if (bark.HasProperty("_MainTex")) bark.SetTexture("_MainTex", albedo);
            if (bark.HasProperty("_BaseColor")) bark.SetColor("_BaseColor", Color.white);
        }
        if (normal != null && bark.HasProperty("_BumpMap"))
        {
            bark.SetTexture("_BumpMap", normal);
            bark.SetFloat("_BumpScale", .65f);
        }
        if (bark.HasProperty("_Metallic")) bark.SetFloat("_Metallic", .05f);
        if (bark.HasProperty("_Smoothness")) bark.SetFloat("_Smoothness", .22f);
        EditorUtility.SetDirty(bark);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureGroundTexture()
    {
        const string texturePath = "Assets/PotionShop/Art/Textures/ForestGround_Tile.png";
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        const string materialPath = "Assets/PotionShop/Materials/ForestGround_URP.mat";
        var ground = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (ground == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            ground = new Material(shader);
            AssetDatabase.CreateAsset(ground, materialPath);
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture != null)
        {
            if (ground.HasProperty("_BaseMap")) ground.SetTexture("_BaseMap", texture);
            if (ground.HasProperty("_MainTex")) ground.SetTexture("_MainTex", texture);
            if (ground.HasProperty("_BaseColor")) ground.SetColor("_BaseColor", Color.white);
            ground.SetTextureScale(ground.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex", new Vector2(18f, 18f));
        }
        if (ground.HasProperty("_Metallic")) ground.SetFloat("_Metallic", 0f);
        if (ground.HasProperty("_Smoothness")) ground.SetFloat("_Smoothness", .12f);
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureTexture(string path, TextureImporterType type, bool srgb)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = type;
        importer.sRGBTexture = srgb;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
    }

    private static void ApplyTreeMaterial(GameObject environment)
    {
        var bark = AssetDatabase.LoadAssetAtPath<Material>("Assets/PotionShop/Materials/TreeBark_URP.mat");
        if (bark == null) return;
        foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
        {
            var materials = renderer.sharedMaterials;
            var changed = false;
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || materials[i].name == "Material_0" || materials[i].name == "Material")
                {
                    materials[i] = bark;
                    changed = true;
                }
            }
            if (changed) renderer.sharedMaterials = materials;
        }
    }

    private static void MarkEnvironmentAndAddColliders(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.isStatic = true;
    }

    private static void CreateShopCollisionProxies()
    {
        AddCollisionBox("Collision | rear wall", new Vector3(0f, 2.06f, -2.35f), new Vector3(5.5f, 5.1f, .2f));
        AddCollisionBox("Collision | left wall", new Vector3(-2.9f, 2.06f, .34f), new Vector3(.2f, 5.1f, 4.8f));
        AddCollisionBox("Collision | right wall", new Vector3(2.9f, 2.06f, .34f), new Vector3(.2f, 5.1f, 4.8f));
    }

    private static void AddCollisionBox(string name, Vector3 position, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.AddComponent<BoxCollider>().size = size;
    }

    private static void ConfigureWorldLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("#9BC0C0");
        RenderSettings.ambientEquatorColor = Hex("#7E8065");
        RenderSettings.ambientGroundColor = Hex("#25352D");
        RenderSettings.ambientIntensity = .42f;
        RenderSettings.fog = true;
        RenderSettings.fogColor = Hex("#323E35");
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .006f;

        var fill = new GameObject("Moonlight bounce | realtime");
        var dir = fill.AddComponent<Light>(); dir.type = LightType.Directional; dir.color = Hex("#D0D9C2"); dir.intensity = .14f; dir.shadows = LightShadows.Soft; dir.lightmapBakeType = LightmapBakeType.Realtime; dir.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
        AddPoint("Lantern | lower shop", new Vector3(0f, 4.3f, .2f), "#E6A95D", 12, 3.3f);
        AddPoint("Lantern | cauldron station", new Vector3(2.1f, 2.5f, -.4f), "#D9954F", 16, 2.75f);
        AddPoint("Lantern | ingredient shelves", new Vector3(-2.7f, 3.6f, -.8f), "#E6B873", 12, 3.3f);
        AddPoint("Lantern | upper counter", new Vector3(0f, 5.6f, -2.0f), "#E6A95D", 16, 3.3f);
        AddPoint("Wisp | brew glow", new Vector3(2.05f, 1.1f, -.35f), "#72C69B", 3, 1.65f);
        AddPoint("Wisp | recipe table", new Vector3(-1.9f, 3.8f, -1.1f), "#92C99A", 2, 1.32f);
    }

    private static void CreatePostProcessing()
    {
        const string profilePath = "Assets/PotionShop/Lighting/MoonrootRealtimeGrade.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
        }

        if (!profile.TryGet(out Tonemapping tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.Neutral);
        if (!profile.TryGet(out ColorAdjustments color)) color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(-.2f);
        color.contrast.Override(-6f);
        color.saturation.Override(-8f);
        EditorUtility.SetDirty(profile);

        var go = new GameObject("URP color grade | forest shop");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
    }

    private static void AddPoint(string name, Vector3 pos, string color, float intensity, float range)
    {
        var go = new GameObject(name); go.transform.position = ShopPoint(pos); range *= ShopScale; intensity *= ShopScale * ShopScale;
        var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Hex(color); l.intensity = intensity; l.range = range;
        l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
    }

    private static void CreatePlayer()
    {
        var player = new GameObject("Player | first person"); player.transform.position = ShopPoint(new Vector3(0f, .7f, 41.5f)); player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var cc = player.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .29f; cc.center = new Vector3(0, .9f, 0); cc.stepOffset = .28f; cc.slopeLimit = 45f;
        var controller = player.AddComponent<PotionShopFirstPersonController>();
        var cameraRoot = new GameObject("Camera pivot"); cameraRoot.transform.SetParent(player.transform, false); cameraRoot.transform.localPosition = new Vector3(0, 1.58f, 0); controller.cameraPivot = cameraRoot.transform;
        var camGo = new GameObject("Player Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(cameraRoot.transform, false);
        var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 72f; cam.nearClipPlane = .06f; cam.farClipPlane = 120f; cam.allowHDR = true;
        var cameraData = camGo.AddComponent<UniversalAdditionalCameraData>(); cameraData.renderPostProcessing = true; cameraData.volumeLayerMask = 1 << 0;
        camGo.AddComponent<AudioListener>(); camGo.AddComponent<PotionShopLookInteractor>();
    }

    private static void CreateForestAndIvy(float baseY)
    {
        var forestAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPath);
        if (forestAsset != null)
        {
            var forest = (GameObject)PrefabUtility.InstantiatePrefab(forestAsset);
            forest.name = "Forest clearing | Blender backdrop";
            forest.transform.position = new Vector3(0f, baseY, 0f);
            forest.transform.rotation = forestAsset.transform.rotation;
            forest.transform.localScale = forestAsset.transform.localScale * ShopScale;
            foreach (var t in forest.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var ground = forest.transform.Find("Forest ground | moss clearing");
            foreach (var renderer in forest.GetComponentsInChildren<MeshRenderer>(true))
                if (ground == null || (renderer.transform != ground && !renderer.transform.IsChildOf(ground))) renderer.enabled = false;
            if (ground != null)
            {
                var groundMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/PotionShop/Materials/ForestGround_URP.mat");
                var groundRenderer = ground.GetComponent<MeshRenderer>();
                if (groundRenderer != null && groundMaterial != null) groundRenderer.sharedMaterial = groundMaterial;
                var mf = ground.GetComponent<MeshFilter>();
                    var meshCollider = ground.gameObject.GetComponent<MeshCollider>();
                    if (meshCollider != null) UnityEngine.Object.DestroyImmediate(meshCollider);
                if (mf != null && mf.sharedMesh != null)
                {
                    var collider = ground.gameObject.GetComponent<BoxCollider>();
                    if (collider == null) collider = ground.gameObject.AddComponent<BoxCollider>();
                    collider.center = mf.sharedMesh.bounds.center;
                    collider.size = new Vector3(mf.sharedMesh.bounds.size.x, mf.sharedMesh.bounds.size.y, .08f);
                }
            }
        }

        CreateForestBillboards(baseY);

        CreateIvyBillboards(baseY);
    }

    private static void CreateIvyBillboards(float baseY)
    {
        var sprite = Resources.Load<Sprite>("PotionShop/Art/Trees/ForestIvy_Vine");
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/PotionShop/Materials/ForestBillboard.mat");
        if (sprite == null) return;
        var scale = 3.6f / sprite.bounds.size.y;
        for (var i = 0; i < 2; i++)
        {
            var x = i == 0 ? -2.82f : 2.82f;
            var go = new GameObject("Ivy | attached trunk vine " + (i + 1));
            go.transform.position = new Vector3(x, baseY + 1.8f, 2.91f);
            go.transform.localScale = Vector3.one * scale;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sharedMaterial = material; renderer.sortingOrder = 1;
            go.AddComponent<PotionShopBillboard>();
        }
    }

    private static void CreateForestBillboards(float baseY)
    {
        const string materialPath = "Assets/PotionShop/Materials/ForestBillboard.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }

        var root = new GameObject("Forest | painted 2D layers");
        var mountainSprite = Resources.Load<Sprite>("PotionShop/Art/Trees/ForestMountains_Tile");
        var shrubSprite = Resources.Load<Sprite>("PotionShop/Art/Trees/ForestShrub_Tile");
        AddBillboardRing(root.transform, mountainSprite, material, "Distant mountain panorama", 18, 78f * ShopScale, baseY, 22f * ShopScale, -30);
        AddBillboardRing(root.transform, shrubSprite, material, "Tileable fern and shrub layer", 22, 19f * ShopScale, baseY, 5f * ShopScale, -15);
        AddBillboardRing(root.transform, shrubSprite, material, "Outer repeating vegetation", 32, 31f * ShopScale, baseY, 5.6f * ShopScale, -14);

        var variants = new[] { "ForestTree_Oak", "ForestTree_Birch", "ForestTree_Ancient" };
        for (var ring = 0; ring < 2; ring++)
        {
            var count = ring == 0 ? 30 : 38;
            var sourceRadius = ring == 0 ? 21f : 36f;
            var radius = sourceRadius * ShopScale;
            for (var i = 0; i < count; i++)
            {
                var angle = i * Mathf.PI * 2f / count;
                var x = Mathf.Sin(angle) * radius;
                var z = (-2f + Mathf.Cos(angle) * sourceRadius) * ShopScale;
                if (Mathf.Abs(x) < radius * .3f) continue;
                var name = variants[(i + ring) % variants.Length];
                var sprite = Resources.Load<Sprite>("PotionShop/Art/Trees/" + name);
                if (sprite == null) continue;
                var sourceHeight = ring == 0 ? 13f : 15f;
                var height = sourceHeight * ShopScale * (0.88f + (i % 4) * .04f);
                var scale = height / sprite.bounds.size.y;
                var go = new GameObject("Tree billboard | " + ring + " | " + i);
                go.transform.position = new Vector3(x, baseY + sprite.bounds.size.y * scale * .5f, z);
                go.transform.localScale = Vector3.one * scale;
                go.transform.SetParent(root.transform, true);
                var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sharedMaterial = material; renderer.sortingOrder = -10;
                go.AddComponent<PotionShopBillboard>();
            }
        }
    }

    private static void AddBillboardRing(Transform parent, Sprite sprite, Material material, string label, int count, float radius, float baseY, float targetHeight, int sortingOrder)
    {
        if (sprite == null) return;
        var scale = targetHeight / sprite.bounds.size.y;
        for (var i = 0; i < count; i++)
        {
            var angle = i * Mathf.PI * 2f / count;
            var x = Mathf.Sin(angle) * radius;
            var z = Mathf.Cos(angle) * radius;
            if (Mathf.Abs(x) < radius * .28f) continue;
            if ((label.StartsWith("Tileable fern") || label.StartsWith("Outer repeating vegetation")) && z > 0f && Mathf.Abs(x) < 4.2f) continue;
            var go = new GameObject(label + " | tile " + i);
            go.transform.position = new Vector3(x, baseY + targetHeight * .5f, z);
            go.transform.localScale = Vector3.one * scale;
            go.transform.SetParent(parent, true);
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sharedMaterial = material; renderer.sortingOrder = sortingOrder;
            go.AddComponent<PotionShopBillboard>();
        }
    }

    private static Vector3 ShopPoint(Vector3 point)
    {
        return new Vector3(point.x * ShopScale, ShopBaseY + (point.y + 1.65f) * ShopScale, point.z * ShopScale);
    }

    private static void CreateEntrancePad()
    {
        var pad = new GameObject("Walkable entrance | hidden collider");
        pad.transform.position = ShopPoint(new Vector3(0f, .32f, 12.5f));
        var collider = pad.AddComponent<BoxCollider>();
        collider.size = new Vector3(14f, .64f, 8f) * ShopScale;
        pad.isStatic = true;
    }

    private static void CreateDialogueUI()
    {
        var ui = new GameObject("Potion Shop Dialogue System"); ui.AddComponent<PotionShopUI>();
    }

    private static void CreateCustomerSprite()
    {
        var visitors = new[]
        {
            ("NPC | Auri the fairy botanist", "Customer_Fairy", "Auri · botánica del claro", "La humedad de la arboleda está apagando mis flores luminosas. ¿Tienes una esencia que las despierte?"),
            ("NPC | Bruma the mushroom gatherer", "Customer_MushroomWitch", "Bruma · recolectora de setas", "Encontré una seta luna bajo el roble viejo. Solo crece cuando alguien mezcla paciencia con una pizca de magia."),
            ("NPC | Rowan the forest ranger", "Customer_ForestRanger", "Rowan · guardabosques", "El sendero del norte se llenó de zarzas. Busco una poción suave para abrir paso sin dañar los brotes nuevos."),
            ("NPC | Maela the elder herbalist", "Customer_Grandmother", "Maela · herbolaria anciana", "Llevo años guardando recetas, pero todavía me sorprenden las plantas de este bosque. ¿Qué estás preparando hoy?")
        };
        foreach (var visitor in visitors)
        {
            var sprite = Resources.Load<Sprite>("PotionShop/Art/Characters/" + visitor.Item2);
            if (sprite == null) continue;
            var go = new GameObject(visitor.Item1);
            var index = Array.IndexOf(visitors, visitor);
            var xPositions = new[] { -2.3f, -.75f, .75f, 2.3f };
            go.transform.position = new Vector3(xPositions[index], .84f, .7f + (index % 2) * 1.0f);
            go.transform.localScale = Vector3.one * .22f;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = 2;
            var collider = go.AddComponent<BoxCollider>(); collider.size = new Vector3(4f, 5.8f, .3f); collider.isTrigger = true;
            var interactable = go.AddComponent<PotionShopInteractable>();
            interactable.prompt = "Hablar con"; interactable.speaker = visitor.Item3; interactable.dialogue = visitor.Item4; interactable.portraitResource = visitor.Item2;
            go.AddComponent<PotionShopBillboard>();
        }
    }

    private static void CreateInteractionZones()
    {
        AddZone("Cauldron", new Vector3(2.05f, 1.4f, -.4f), .95f, "Examinar el caldero", "Mira · aprendiz del bosque", "La mezcla responde al calor y a la intención. Esta noche preparo una poción de luciérnaga con rocío de campanillas.");
        AddZone("Ingredient cupboard", new Vector3(-2.8f, 2.4f, -.9f), 1.0f, "Buscar un ingrediente", "Mira · aprendiz del bosque", "Raíz de luna para calmar sueños, polvo de seta para recordar caminos y tres hojas de hiedra para unir la mezcla.");
        AddZone("Chopping board", new Vector3(1.55f, 2.05f, -.65f), .78f, "Preparar la raíz", "Mira · aprendiz del bosque", "Corto la raíz en rodajas finas siguiendo las vetas. Si la tabla se mancha de verde, la savia aún está viva.");
        AddZone("Mortar", new Vector3(2.55f, 2.0f, -.7f), .70f, "Usar el mortero", "Mira · aprendiz del bosque", "Unas vueltas suaves liberan el aroma. La piedra del mortero guarda el calor de cada receta que he aprendido.");
        AddZone("Potion shelves", new Vector3(-2.75f, 1.1f, .95f), .9f, "Leer las etiquetas", "Mira · aprendiz del bosque", "Cada frasco tiene una etiqueta pintada a mano. Los morados guardan sueños; los verdes conservan la memoria de una semilla.");
        AddZone("Customer counter", new Vector3(0f, 2.8f, 4.5f), 1.0f, "Atender a la visitante", "Auri · botánica del claro", "La humedad de la arboleda está apagando mis flores luminosas. ¿Tienes una esencia que las despierte?", "Customer_Fairy");
        AddZone("Upper recipe nook", new Vector3(0f, 4.1f, -1.6f), .8f, "Consultar el recetario", "Mira · aprendiz del bosque", "Arriba guardo las recetas antiguas y los pedidos que aún no he resuelto. Este libro huele a musgo y a tinta de mora.");
        AddZone("Oak door", new Vector3(0f, 1.15f, 9.5f), .9f, "Mirar la puerta", "Mira · aprendiz del bosque", "La puerta se abre hacia el sendero del musgo azul. Dejo una campanilla en el marco por si alguien necesita encontrar la tienda.");
    }

    private static void AddZone(string name, Vector3 pos, float radius, string prompt, string speaker, string dialogue, string portraitResource = null)
    {
        var go = new GameObject("Interact | " + name); go.transform.position = ShopPoint(pos);
        var trigger = go.AddComponent<SphereCollider>(); trigger.radius = radius * ShopScale; trigger.isTrigger = true;
        var item = go.AddComponent<PotionShopInteractable>(); item.prompt = prompt; item.speaker = speaker; item.dialogue = dialogue; item.portraitResource = portraitResource;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c); return c;
    }
}
#endif






