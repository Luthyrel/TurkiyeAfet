using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class PrototypeMapAuthoringWindow : EditorWindow
{
    private const string PrototypeScenePath = "Assets/Scenes/DepremPrototip.unity";
    private const string PreviewRootName = "Oyun Haritası - Düzenleme Önizlemesi";
    private const string PlacementRootName = "Sahneye Yerleştirilen Harita Varlıkları";
    private const string SavedPreviewFolder = "Assets/Resources/MapAuthoring/GeneratedPreviews";
    private const string LegacySavedPreviewFolder = "Assets/MapAuthoring/GeneratedPreviews";
    private const string LandslideDustMaterialPath = SavedPreviewFolder + "/LandslideDust.mat";
    private const string LandslideDustShaderPath = "Assets/Shaders/LandslideDust.shader";
    private const string EarthquakeTerrainRootName = "Deprem Haritası";
    private const string SelectedDisasterKey = "TurkiyeAfet.MapAuthoring.SelectedDisaster";
    private const string PreviewDisasterKey = "TurkiyeAfet.MapAuthoring.PreviewDisaster";
    private static readonly string[] DisasterLabels = { "Deprem", "Sel", "Heyelan", "Orman yangını", "Fırtına", "Hortum", "Çığ" };
    private static bool isGeneratingPreview;
    private Vector2 scrollPosition;

    [MenuItem("Türkiye Afet/Harita Düzenleme Penceresi")]
    private static void OpenWindow()
    {
        PrototypeMapAuthoringWindow window = GetWindow<PrototypeMapAuthoringWindow>();
        window.titleContent = new GUIContent("Harita Düzenleme");
        window.minSize = new Vector2(330f, 360f);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        EditorGUILayout.LabelField("Haritayı Scene Üzerinden Düzenle", EditorStyles.boldLabel);

        if (SceneManager.GetActiveScene().path != PrototypeScenePath)
        {
            EditorGUILayout.HelpBox("Önce Assets/Scenes/DepremPrototip sahnesini aç.", MessageType.Warning);
            if (GUILayout.Button("Deprem prototip sahnesini aç"))
                EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
        }
        else
        {
            GameObject preview = GameObject.Find(PreviewRootName);
            int selectedDisaster = Mathf.Clamp(EditorPrefs.GetInt(SelectedDisasterKey, 0), 0, DisasterLabels.Length - 1);
            int previewDisaster = preview != null ? EditorPrefs.GetInt(PreviewDisasterKey, -1) : -1;
            if (preview != null)
            {
                PrototypeMapPreviewInfo previewInfo = preview.GetComponent<PrototypeMapPreviewInfo>();
                if (previewInfo != null)
                    previewDisaster = (int)previewInfo.DisasterType;
            }
            selectedDisaster = EditorGUILayout.Popup("Önizlenecek afet", selectedDisaster, DisasterLabels);
            EditorPrefs.SetInt(SelectedDisasterKey, selectedDisaster);
            bool needsLandslideRefresh = preview != null
                && (GameManager.DisasterType)previewDisaster == GameManager.DisasterType.Landslide
                && (HasLegacyLandslideRefugeProps(preview) || !HasLandslideDustMaterial(preview));
            bool needsTornadoPhoneRefresh = preview != null
                && (GameManager.DisasterType)selectedDisaster == GameManager.DisasterType.Tornado
                && (GameManager.DisasterType)previewDisaster == GameManager.DisasterType.Tornado
                && !HasTornadoPhoneVisuals(preview);
            bool samePreviewIsReady = preview != null && previewDisaster == selectedDisaster
                && !needsLandslideRefresh && !needsTornadoPhoneRefresh;

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                using (new EditorGUI.DisabledScope(isGeneratingPreview || samePreviewIsReady))
                {
                    string buttonLabel = needsLandslideRefresh
                        ? "Heyelan önizlemesini düzelt ve yenile"
                        : needsTornadoPhoneRefresh
                            ? "Hortum 112 telefonunun ön yüzünü düzelt ve önizlemeyi yenile"
                            : preview == null
                                ? "Harita önizlemesini oluştur"
                                : "Önizlemeyi seçilen afetle değiştir";
                    if (GUILayout.Button(buttonLabel, GUILayout.Height(32f)))
                        GeneratePreview(selectedDisaster);
                }

                using (new EditorGUI.DisabledScope(isGeneratingPreview || preview == null))
                {
                    if (GUILayout.Button("Değişiklikleri Play Mode ve Build için kaydet", GUILayout.Height(32f)))
                    {
                        int disasterToSave = previewDisaster >= 0 ? previewDisaster : selectedDisaster;
                        SavePreviewForPlayModeAndBuild(preview, (GameManager.DisasterType)disasterToSave);
                    }
                }

                if (preview != null && GUILayout.Button("Önizlemeyi kaldır"))
                    RemovePreview();

                EditorGUILayout.Space(6f);
                if (GUILayout.Button("Asset yerleşim alanını seç / oluştur"))
                    SelectOrCreatePlacementRoot();

                using (new EditorGUI.DisabledScope(FindPlacementRoot() == null || Selection.gameObjects.Length == 0))
                {
                    if (GUILayout.Button("Seçili asseti yerleşim alanına al"))
                        ParentSelectionToPlacementRoot();
                }

                if (GUILayout.Button("Scene görünümünü haritaya odakla"))
                    FocusMapInSceneView();
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "1. Afeti seçip önizlemeyi oluştur.\n" +
                "2. Asseti Project'ten Scene'e sürükle, konumlandır ve yerleşim alanına al.\n" +
                "3. Önizlemeyi düzenle, ardından Play Mode ve Build için kaydet düğmesine bas.\n\n" +
                "Kaydedilen önizleme afet türüne göre saklanır. Önizlemeyi kaldırıp yeniden oluşturduğunda düzenlenmiş kayıt geri açılır; kayıt yoksa varsayılan harita üretilir.\n" +
                "Aynı kayıt Play Mode ve build sırasında da kullanılır.",
                MessageType.Info);

            GameObject placementRoot = FindPlacementRoot();
            EditorGUILayout.LabelField("Önizleme", preview == null
                ? "Yok"
                : (samePreviewIsReady ? DisasterLabels[selectedDisaster] + " hazır" : "Başka afetin haritası açık"));
            EditorGUILayout.LabelField("Asset yerleşim alanı", placementRoot != null ? "Hazır" : "Henüz oluşturulmadı");
        }

        EditorGUILayout.EndScrollView();
    }

    private static void RemoveLegacyWildfireGroundShrubs(GameObject preview)
    {
        if (preview == null)
            return;

        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = descendants.Length - 1; i >= 0; i--)
        {
            Transform item = descendants[i];
            if (item != null && item.name.StartsWith("Yangın Öncesi Kuru Çalı ", System.StringComparison.Ordinal))
                Undo.DestroyObjectImmediate(item.gameObject);
        }
    }

    private static bool HasLegacyLandslideRefugeProps(GameObject preview)
    {
        if (preview == null)
            return false;

        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            string itemName = descendants[i] != null ? descendants[i].name : string.Empty;
            if (itemName == "Güvenli Alan Yeşil Feneri"
                || itemName == "Acil Çağrı Cihazı Ahizesi")
                return true;
        }

        return false;
    }

    private static bool HasTornadoPhoneVisuals(GameObject preview)
    {
        if (preview == null)
            return false;

        bool hasGreenScreenOnFront = false;
        bool hasCallButtonOnFront = false;
        bool hasOldOverDetailedParts = false;
        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            Transform item = descendants[i];
            if (item == null)
                continue;

            if (item.name == "Telefon Yeşil Ekranı")
                hasGreenScreenOnFront = item.localPosition.z > 0f;
            else if (item.name == "Telefon Kırmızı Acil Çağrı Tuşu")
                hasCallButtonOnFront = item.localPosition.z > 0f;

            if (item.name == "Telefon Hoparlör Izgarası Tabanı"
                || item.name == "Telefon Tuşu 12"
                || item.name.StartsWith("Ekran 112 - "))
                hasOldOverDetailedParts = true;
        }

        return hasGreenScreenOnFront && hasCallButtonOnFront && !hasOldOverDetailedParts;
    }

    private static ParticleSystem FindLandslideDustSystem(GameObject preview)
    {
        if (preview == null)
            return null;

        ParticleSystem[] systems = preview.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
            if (systems[i] != null && systems[i].gameObject.name == "Heyelan Toz ve Toprak Bulutu")
                return systems[i];

        return null;
    }

    private static bool HasLandslideDustMaterial(GameObject preview)
    {
        ParticleSystem dust = FindLandslideDustSystem(preview);
        ParticleSystemRenderer renderer = dust != null ? dust.GetComponent<ParticleSystemRenderer>() : null;
        Material material = renderer != null ? renderer.sharedMaterial : null;
        return renderer != null
            && renderer.renderMode == ParticleSystemRenderMode.Billboard
            && !renderer.enableGPUInstancing
            && material != null
            && material.shader != null
            && material.shader.name == "TurkiyeAfet/LandslideDust"
            && AssetDatabase.GetAssetPath(material) == LandslideDustMaterialPath;
    }

    private static bool ApplyLandslideDustPreviewMaterial(GameObject preview)
    {
        ParticleSystem dust = FindLandslideDustSystem(preview);
        ParticleSystemRenderer renderer = dust != null ? dust.GetComponent<ParticleSystemRenderer>() : null;
        if (renderer == null)
            return false;

        Shader dustShader = AssetDatabase.LoadAssetAtPath<Shader>(LandslideDustShaderPath);
        if (dustShader == null)
            dustShader = Shader.Find("TurkiyeAfet/LandslideDust");
        if (dustShader == null)
            return false;

        Material dustMaterial = AssetDatabase.LoadAssetAtPath<Material>(LandslideDustMaterialPath);
        if (dustMaterial == null)
        {
            dustMaterial = new Material(dustShader);
            dustMaterial.name = "LandslideDust";
            AssetDatabase.CreateAsset(dustMaterial, LandslideDustMaterialPath);
        }
        else if (dustMaterial.shader != dustShader)
        {
            dustMaterial.shader = dustShader;
        }

        dustMaterial.SetColor("_Tint", new Color32(156, 130, 104, 210));
        dustMaterial.SetFloat("_Softness", 0.30f);
        dustMaterial.SetFloat("_NoiseScale", 7f);
        dustMaterial.SetFloat("_Density", 1.0f);
        EditorUtility.SetDirty(dustMaterial);

        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.enableGPUInstancing = false;
        renderer.enabled = true;
        renderer.sharedMaterial = dustMaterial;
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(dust);
        AssetDatabase.SaveAssets();
        return true;
    }

    private static void SaveLandslideTreeGuidancePreviewMaterial(GameObject preview)
    {
        if (preview == null)
            return;

        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            Transform item = descendants[i];
            if (item == null || item.name != "Heyelan İnceleme Ağacı - Görsel İşaret")
                continue;

            LineRenderer ring = item.GetComponent<LineRenderer>();
            Material sourceInstance = ring != null ? ring.sharedMaterial : null;
            if (sourceInstance == null)
            {
                Debug.LogError("Heyelan çemberinin çalışma anında oluşturulan materyal örneği bulunamadı.");
                return;
            }

            const string materialPath = "Assets/Resources/Heyelan İnceleme İşareti Yeşil.mat";
            Material materialAsset = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (materialAsset == null)
            {
                materialAsset = new Material(sourceInstance);
                materialAsset.name = "Heyelan İnceleme İşareti Yeşil";
                AssetDatabase.CreateAsset(materialAsset, materialPath);
            }
            else if (sourceInstance != materialAsset)
            {
                // Copy every serialized shader property and keyword from the actual
                // runtime-created instance; do not recreate a visually similar material.
                EditorUtility.CopySerialized(sourceInstance, materialAsset);
                materialAsset.name = "Heyelan İnceleme İşareti Yeşil";
                EditorUtility.SetDirty(materialAsset);
            }

            ring.sharedMaterial = materialAsset;
            EditorUtility.SetDirty(ring);
            AssetDatabase.SaveAssets();
            return;
        }
    }

    private static bool HasLegacyLandslideGuidanceMaterial(GameObject preview)
    {
        if (preview == null)
            return true;

        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            Transform item = descendants[i];
            if (item == null || item.name != "Heyelan İnceleme Ağacı - Görsel İşaret")
                continue;

            LineRenderer ring = item.GetComponent<LineRenderer>();
            return ring == null
                || ring.sharedMaterial == null
                || AssetDatabase.GetAssetPath(ring.sharedMaterial)
                    != "Assets/Resources/Heyelan İnceleme İşareti Yeşil.mat";
        }

        return true;
    }

    private static void ApplyWildfireHandsetPreviewMaterial(GameObject preview)
    {
        if (preview == null)
            return;

        Transform handset = null;
        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (descendants[i].name == "Orman Acil Telefon Ahizesi")
            {
                handset = descendants[i];
                break;
            }
        }

        if (handset == null)
            return;

        // Keep the preview material as a real project asset. A transient Material
        // assigned to a saved prefab can lose its shader reference and appear pink.
        const string materialFolder = "Assets/Resources/MapAuthoring/GeneratedPreviews";
        const string materialPath = materialFolder + "/WildfireHandsetRed.mat";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/MapAuthoring"))
            AssetDatabase.CreateFolder("Assets/Resources", "MapAuthoring");
        if (!AssetDatabase.IsValidFolder(materialFolder))
            AssetDatabase.CreateFolder("Assets/Resources/MapAuthoring", "GeneratedPreviews");

        Shader redShader = Shader.Find("Universal Render Pipeline/Lit");
        if (redShader == null)
            redShader = Shader.Find("Standard");
        if (redShader == null)
        {
            Debug.LogError("Ahize önizleme materyali için kullanılabilir shader bulunamadı.");
            return;
        }

        Material redMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (redMaterial == null)
        {
            redMaterial = new Material(redShader);
            redMaterial.name = "WildfireHandsetRed";
            AssetDatabase.CreateAsset(redMaterial, materialPath);
        }
        else if (redMaterial.shader != redShader)
        {
            redMaterial.shader = redShader;
        }

        Color red = new Color32(190, 35, 35, 255);
        if (redMaterial.HasProperty("_BaseColor"))
            redMaterial.SetColor("_BaseColor", red);
        if (redMaterial.HasProperty("_Color"))
            redMaterial.SetColor("_Color", red);
        if (redMaterial.HasProperty("_Smoothness"))
            redMaterial.SetFloat("_Smoothness", 0.28f);
        EditorUtility.SetDirty(redMaterial);

        Renderer[] handsetRenderers = handset.GetComponentsInChildren<Renderer>(true);
        for (int rendererIndex = 0; rendererIndex < handsetRenderers.Length; rendererIndex++)
        {
            Renderer handsetRenderer = handsetRenderers[rendererIndex];
            if (handsetRenderer == null)
                continue;

            Material[] materials = handsetRenderer.sharedMaterials;
            if (materials.Length == 0)
                materials = new Material[1];
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                materials[materialIndex] = redMaterial;
            handsetRenderer.sharedMaterials = materials;
            EditorUtility.SetDirty(handsetRenderer);
        }

        AssetDatabase.SaveAssets();
    }

    private static void ApplyStormHandsetPreviewMaterial(GameObject preview)
    {
        if (preview == null)
            return;

        Transform handset = null;
        Transform handsetPivot = null;
        Transform phone = null;
        Transform[] descendants = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            Transform item = descendants[i];
            if (item == null)
                continue;

            if (item.name == "Fırtına Telefonu Ahizesi")
                handset = item;
            else if (item.name == "Fırtına Telefonu Ahize Menteşesi")
                handsetPivot = item;
            else if (item.name == "Fırtına Sonrası 112 Acil Telefonu")
                phone = item;
        }

        if (handset == null)
            return;

        // Use a real project material asset so the red handset survives preview
        // prefab saves/reloads and does not depend on a transient runtime material.
        const string materialFolder = "Assets/Resources/MapAuthoring/GeneratedPreviews";
        const string materialPath = materialFolder + "/StormHandsetRed.mat";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/MapAuthoring"))
            AssetDatabase.CreateFolder("Assets/Resources", "MapAuthoring");
        if (!AssetDatabase.IsValidFolder(materialFolder))
            AssetDatabase.CreateFolder("Assets/Resources/MapAuthoring", "GeneratedPreviews");

        Shader redShader = Shader.Find("Universal Render Pipeline/Lit");
        if (redShader == null)
            redShader = Shader.Find("Standard");
        if (redShader == null)
        {
            Debug.LogError("Fırtına ahizesi önizleme materyali için kullanılabilir shader bulunamadı.");
            return;
        }

        Material redMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (redMaterial == null)
        {
            redMaterial = new Material(redShader);
            redMaterial.name = "StormHandsetRed";
            AssetDatabase.CreateAsset(redMaterial, materialPath);
        }
        else if (redMaterial.shader != redShader)
        {
            redMaterial.shader = redShader;
        }

        Color red = new Color32(190, 30, 32, 255);
        if (redMaterial.HasProperty("_BaseColor"))
            redMaterial.SetColor("_BaseColor", red);
        if (redMaterial.HasProperty("_Color"))
            redMaterial.SetColor("_Color", red);
        if (redMaterial.HasProperty("_Metallic"))
            redMaterial.SetFloat("_Metallic", 0f);
        if (redMaterial.HasProperty("_Smoothness"))
            redMaterial.SetFloat("_Smoothness", 0.18f);
        EditorUtility.SetDirty(redMaterial);

        Renderer[] handsetRenderers = handset.GetComponentsInChildren<Renderer>(true);
        for (int rendererIndex = 0; rendererIndex < handsetRenderers.Length; rendererIndex++)
        {
            Renderer handsetRenderer = handsetRenderers[rendererIndex];
            if (handsetRenderer == null)
                continue;

            Material[] materials = handsetRenderer.sharedMaterials;
            if (materials.Length == 0)
                materials = new Material[1];
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                materials[materialIndex] = redMaterial;
            handsetRenderer.sharedMaterials = materials;
            EditorUtility.SetDirty(handsetRenderer);
        }

        PrototypeInteractable call = phone != null ? phone.GetComponent<PrototypeInteractable>() : null;
        if (call != null && handsetPivot != null)
        {
            call.ConfigureStormPhoneVisual(handsetPivot);
            EditorUtility.SetDirty(call);
        }

        AssetDatabase.SaveAssets();
    }

    private static void GeneratePreview(int disasterIndex)
    {
        if (EditorApplication.isPlaying || isGeneratingPreview)
        {
            return;
        }

        PrototypeBootstrap bootstrap = Object.FindAnyObjectByType<PrototypeBootstrap>();
        if (bootstrap == null)
        {
            EditorUtility.DisplayDialog("Harita düzenleme", "Açık sahnede PrototypeBootstrap bulunamadı.", "Tamam");
            return;
        }

        GameObject oldPreview = GameObject.Find(PreviewRootName);
        if (oldPreview != null && !EditorUtility.DisplayDialog(
                "Önizlemeyi değiştir",
                "Mevcut düzenlenmiş önizleme kaydedilip seçilen afetin kayıtlı önizlemesi açılacak. Kayıt yoksa varsayılan önizleme oluşturulacak.",
                "Değiştir",
                "İptal"))
            return;

        if (oldPreview != null)
        {
            PrototypeMapPreviewInfo oldInfo = oldPreview.GetComponent<PrototypeMapPreviewInfo>();
            GameManager.DisasterType oldDisaster = oldInfo != null
                ? oldInfo.DisasterType : GameManager.DisasterType.Earthquake;
            if (!SavePreviewSnapshot(oldPreview, oldDisaster))
                return;
        }

        SetEarthquakeTerrainActive(disasterIndex == (int)GameManager.DisasterType.Earthquake, true);
        if (TryRestoreSavedPreview((GameManager.DisasterType)disasterIndex, oldPreview, bootstrap))
        {
            GameObject restoredPreview = GameObject.Find(PreviewRootName);
            if (restoredPreview != null
                && (GameManager.DisasterType)disasterIndex == GameManager.DisasterType.Landslide)
            {
                SaveLandslideTreeGuidancePreviewMaterial(restoredPreview);
                if (!SavePreviewSnapshot(restoredPreview, GameManager.DisasterType.Landslide))
                    return;
            }

            if (restoredPreview != null
                && (GameManager.DisasterType)disasterIndex == GameManager.DisasterType.Wildfire)
            {
                RemoveLegacyWildfireGroundShrubs(restoredPreview);
                ApplyWildfireHandsetPreviewMaterial(restoredPreview);
                if (!SavePreviewSnapshot(restoredPreview, GameManager.DisasterType.Wildfire))
                    return;
            }

            if (restoredPreview != null
                && (GameManager.DisasterType)disasterIndex == GameManager.DisasterType.Storm)
            {
                ApplyStormHandsetPreviewMaterial(restoredPreview);
                if (!SavePreviewSnapshot(restoredPreview, GameManager.DisasterType.Storm))
                    return;
            }

            EditorPrefs.SetInt(PreviewDisasterKey, disasterIndex);
            GameObject restoredPlacementRoot = FindPlacementRoot();
            if (restoredPlacementRoot != null)
                Selection.activeGameObject = restoredPlacementRoot;
            SceneView.lastActiveSceneView?.Repaint();
            return;
        }

        isGeneratingPreview = true;
        bool generated;
        try
        {
            SetEarthquakeTerrainActive(disasterIndex == (int)GameManager.DisasterType.Earthquake, true);
            generated = bootstrap.GenerateMapEditingPreviewForEditor((GameManager.DisasterType)disasterIndex);
        }
        finally
        {
            isGeneratingPreview = false;
        }

        if (!generated)
            return;

        if ((GameManager.DisasterType)disasterIndex == GameManager.DisasterType.Landslide)
        {
            GameObject generatedPreview = GameObject.Find(PreviewRootName);
            if (generatedPreview != null)
            {
                SaveLandslideTreeGuidancePreviewMaterial(generatedPreview);
                if (!SavePreviewSnapshot(generatedPreview, GameManager.DisasterType.Landslide))
                    return;
            }
        }

        if ((GameManager.DisasterType)disasterIndex == GameManager.DisasterType.Wildfire)
        {
            GameObject generatedPreview = GameObject.Find(PreviewRootName);
            if (generatedPreview != null)
            {
                ApplyWildfireHandsetPreviewMaterial(generatedPreview);
                if (!SavePreviewSnapshot(generatedPreview, GameManager.DisasterType.Wildfire))
                    return;
            }
        }

        if ((GameManager.DisasterType)disasterIndex == GameManager.DisasterType.Storm)
        {
            GameObject generatedPreview = GameObject.Find(PreviewRootName);
            if (generatedPreview != null)
            {
                ApplyStormHandsetPreviewMaterial(generatedPreview);
                if (!SavePreviewSnapshot(generatedPreview, GameManager.DisasterType.Storm))
                    return;
            }
        }

        EditorPrefs.SetInt(PreviewDisasterKey, disasterIndex);
        GameObject placementRoot = FindPlacementRoot();
        if (placementRoot != null)
            Selection.activeGameObject = placementRoot;
        SceneView.lastActiveSceneView?.Repaint();
    }

    private static void SavePreviewForPlayModeAndBuild(GameObject preview, GameManager.DisasterType disasterType)
    {
        if (preview == null)
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("Harita düzenleme", "Önce sahneyi kaydet, ardından tekrar dene.", "Tamam");
            return;
        }

        preview.tag = "Untagged";
        PrototypeMapPreviewInfo previewInfo = preview.GetComponent<PrototypeMapPreviewInfo>();
        if (previewInfo == null)
            previewInfo = Undo.AddComponent<PrototypeMapPreviewInfo>(preview);
        previewInfo.DisasterType = disasterType;
        if (!SavePreviewSnapshot(preview, disasterType))
            return;
        EditorUtility.SetDirty(previewInfo);
        EditorUtility.SetDirty(preview);

        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool sceneFound = false;
        for (int i = 0; i < buildScenes.Count; i++)
        {
            if (buildScenes[i].path != scene.path)
                continue;

            if (!buildScenes[i].enabled)
                buildScenes[i] = new EditorBuildSettingsScene(scene.path, true);
            sceneFound = true;
            break;
        }

        if (!sceneFound)
            buildScenes.Add(new EditorBuildSettingsScene(scene.path, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        if (!saved)
        {
            EditorUtility.DisplayDialog("Harita kaydedilemedi", "Sahne diske kaydedilemedi. Console'u kontrol et.", "Tamam");
            return;
        }


        EditorUtility.DisplayDialog(
            "Harita kaydedildi",
            disasterType + " önizlemesi Play Mode ve build için kaydedildi. Yeni build alırken bu sahnenin build listesinde olduğundan emin ol.",
            "Tamam");
    }

    private static void RemovePreview()
    {
        GameObject preview = GameObject.Find(PreviewRootName);
        if (preview != null)
        {
            PrototypeMapPreviewInfo previewInfo = preview.GetComponent<PrototypeMapPreviewInfo>();
            GameManager.DisasterType disasterType = previewInfo != null
                ? previewInfo.DisasterType : GameManager.DisasterType.Earthquake;
            if (!SavePreviewSnapshot(preview, disasterType))
                return;

            Undo.DestroyObjectImmediate(preview);
            EditorPrefs.DeleteKey(PreviewDisasterKey);
            SetEarthquakeTerrainActive(false, true);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
    }

    private static string GetSavedPreviewPath(GameManager.DisasterType disasterType)
    {
        return SavedPreviewFolder + "/" + disasterType + "Preview.prefab";
    }

    private static void EnsureSavedPreviewFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/MapAuthoring"))
            AssetDatabase.CreateFolder("Assets/Resources", "MapAuthoring");
        if (!AssetDatabase.IsValidFolder(SavedPreviewFolder))
            AssetDatabase.CreateFolder("Assets/Resources/MapAuthoring", "GeneratedPreviews");
    }

    private static bool SavePreviewSnapshot(GameObject preview, GameManager.DisasterType disasterType)
    {
        if (preview == null)
            return false;

        EnsureSavedPreviewFolder();
        if (disasterType == GameManager.DisasterType.Landslide
            && !ApplyLandslideDustPreviewMaterial(preview))
        {
            EditorUtility.DisplayDialog(
                "Heyelan önizlemesi düzeltilemedi",
                "Heyelan toz parçacık sistemi veya LandslideDust shader materyali bulunamadı. Önizleme kaydı korunmuştur.",
                "Tamam");
            return false;
        }
        if (!SaveTransientPreviewMeshes(preview, disasterType))
            return false;

        preview.tag = "Untagged";
        PrototypeMapPreviewInfo previewInfo = preview.GetComponent<PrototypeMapPreviewInfo>();
        if (previewInfo == null)
            previewInfo = Undo.AddComponent<PrototypeMapPreviewInfo>(preview);
        previewInfo.DisasterType = disasterType;
        EditorUtility.SetDirty(previewInfo);
        EditorUtility.SetDirty(preview);

        string path = GetSavedPreviewPath(disasterType);
        GameObject snapshot = Instantiate(preview);
        snapshot.name = disasterType + "Preview";
        if (PrefabUtility.IsPartOfPrefabInstance(snapshot))
        {
            PrefabUtility.UnpackPrefabInstance(
                snapshot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        GameObject savedPrefab = null;
        bool success = false;
        try
        {
            savedPrefab = PrefabUtility.SaveAsPrefabAsset(snapshot, path, out success);
        }
        finally
        {
            DestroyImmediate(snapshot);
        }

        if (!success || savedPrefab == null)
        {
            Debug.LogError("Harita önizlemesi kalıcı kayda alınamadı: " + path);
            EditorUtility.DisplayDialog(
                "Harita kaydedilemedi",
                "Düzenlenmiş önizleme kalıcı kayda alınamadı. Güvenliğiniz için mevcut önizleme silinmedi.",
                "Tamam");
            return false;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        GameObject verifiedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        PrototypeMapPreviewInfo verifiedInfo = verifiedPrefab != null
            ? verifiedPrefab.GetComponent<PrototypeMapPreviewInfo>() : null;
        if (verifiedPrefab == null || verifiedInfo == null || verifiedInfo.DisasterType != disasterType
            || !AuthoredPreviewTreesMatch(preview.transform, verifiedPrefab.transform))
        {
            Debug.LogError("Harita önizlemesi kaydedildi ancak geri okunup doğrulanamadı: " + path);
            EditorUtility.DisplayDialog(
                "Harita kaydı doğrulanamadı",
                "Kaydedilen harita dosyası tekrar okunamadı veya afet türü/hiyerarşisi eşleşmedi. Mevcut önizleme sahnede korunmuştur.",
                "Tamam");
            return false;
        }

        return true;
    }

    private static bool AuthoredPreviewTreesMatch(Transform source, Transform saved)
    {
        if (source.childCount != saved.childCount
            || Vector3.Distance(source.localPosition, saved.localPosition) > 0.0001f
            || Quaternion.Angle(source.localRotation, saved.localRotation) > 0.01f
            || Vector3.Distance(source.localScale, saved.localScale) > 0.0001f
            || source.gameObject.activeSelf != saved.gameObject.activeSelf)
            return false;

        for (int i = 0; i < source.childCount; i++)
        {
            Transform sourceChild = source.GetChild(i);
            Transform savedChild = saved.GetChild(i);
            if (sourceChild.name != savedChild.name
                || !AuthoredPreviewTreesMatch(sourceChild, savedChild))
                return false;
        }

        return true;
    }

    private static bool SaveTransientPreviewMeshes(GameObject preview, GameManager.DisasterType disasterType)
    {
        Dictionary<Mesh, Mesh> savedMeshes = new Dictionary<Mesh, Mesh>();
        int meshAssetIndex = 0;

        MeshFilter[] meshFilters = preview.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < meshFilters.Length; i++)
        {
            MeshFilter meshFilter = meshFilters[i];
            Mesh sourceMesh = meshFilter.sharedMesh;
            if (sourceMesh == null)
                continue;

            Mesh savedMesh = SavePreviewMeshAsset(sourceMesh, disasterType, savedMeshes, ref meshAssetIndex);
            if (savedMesh == null)
                return false;

            meshFilter.sharedMesh = savedMesh;
            MeshCollider meshCollider = meshFilter.GetComponent<MeshCollider>();
            if (meshCollider != null && meshCollider.sharedMesh == sourceMesh)
                meshCollider.sharedMesh = savedMesh;
        }

        MeshCollider[] meshColliders = preview.GetComponentsInChildren<MeshCollider>(true);
        for (int i = 0; i < meshColliders.Length; i++)
        {
            MeshCollider meshCollider = meshColliders[i];
            Mesh sourceMesh = meshCollider.sharedMesh;
            if (sourceMesh == null)
                continue;

            Mesh savedMesh = SavePreviewMeshAsset(sourceMesh, disasterType, savedMeshes, ref meshAssetIndex);
            if (savedMesh == null)
                return false;
            meshCollider.sharedMesh = savedMesh;
        }

        AssetDatabase.SaveAssets();
        return true;
    }

    private static Mesh SavePreviewMeshAsset(
        Mesh sourceMesh,
        GameManager.DisasterType disasterType,
        Dictionary<Mesh, Mesh> savedMeshes,
        ref int meshAssetIndex)
    {
        if (AssetDatabase.Contains(sourceMesh))
        {
            // Older preview saves could leave a Mesh asset whose internal name did not
            // match its filename. Unity warns during SaveAssets and can fail to persist
            // the preview in that state. Repair only our generated preview mesh assets;
            // imported or project-owned meshes keep their original names.
            string existingPath = AssetDatabase.GetAssetPath(sourceMesh);
            string generatedFolderPrefix = SavedPreviewFolder + "/";
            if (!string.IsNullOrEmpty(existingPath)
                && existingPath.StartsWith(generatedFolderPrefix, System.StringComparison.OrdinalIgnoreCase))
            {
                string expectedName = Path.GetFileNameWithoutExtension(existingPath);
                if (sourceMesh.name != expectedName)
                {
                    sourceMesh.name = expectedName;
                    EditorUtility.SetDirty(sourceMesh);
                }
            }

            return sourceMesh;
        }
        if (savedMeshes.TryGetValue(sourceMesh, out Mesh existingSavedMesh))
            return existingSavedMesh;

        string meshName = MakePreviewAssetFileName(sourceMesh.name);
        string path = SavedPreviewFolder + "/" + disasterType + "_Mesh_"
            + meshAssetIndex.ToString("D4") + "_" + meshName + ".asset";
        string savedObjectName = Path.GetFileNameWithoutExtension(path);
        meshAssetIndex++;

        Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (savedMesh == null)
        {
            savedMesh = Instantiate(sourceMesh);
            savedMesh.name = savedObjectName;
            AssetDatabase.CreateAsset(savedMesh, path);
        }
        else
        {
            EditorUtility.CopySerialized(sourceMesh, savedMesh);
            // Unity expects a native asset's main object name to match its filename.
            // Keep the descriptive source name in the filename suffix, and use the full
            // asset basename as the Mesh.name to avoid repeated mismatch warnings.
            savedMesh.name = savedObjectName;
            EditorUtility.SetDirty(savedMesh);
        }

        savedMeshes.Add(sourceMesh, savedMesh);
        return savedMesh;
    }

    private static string MakePreviewAssetFileName(string name)
    {
        char[] invalidCharacters = Path.GetInvalidFileNameChars();
        for (int i = 0; i < invalidCharacters.Length; i++)
            name = name.Replace(invalidCharacters[i], '_');
        return string.IsNullOrWhiteSpace(name) ? "PreviewMesh" : name;
    }

    private static bool TryRestoreSavedPreview(
        GameManager.DisasterType disasterType, GameObject oldPreview, PrototypeBootstrap bootstrap)
    {
        string path = GetSavedPreviewPath(disasterType);
        GameObject savedPreview = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (savedPreview == null)
            savedPreview = AssetDatabase.LoadAssetAtPath<GameObject>(LegacySavedPreviewFolder + "/" + disasterType + "Preview.prefab");
        if (savedPreview == null)
            return false;

        // A saved snapshot already contains the edited hierarchy. Restore that exact
        // hierarchy so manually pasted, reparented, or moved children survive a
        // remove-and-reload cycle. Refresh snapshots that still contain replaced
        // procedural trees so the current shared tree model appears in the preview.
        bool rebuildFromCurrentCode = HasMissingRenderableMesh(savedPreview)
            || HasLegacyProceduralSharedTrees(savedPreview, disasterType)
            // Landslide's ring material is generated at runtime; rebuild on every preview
            // selection so the actual generated instance is copied into the persistent .mat.
            || disasterType == GameManager.DisasterType.Landslide
            // Refresh the old tornado phone once so the new screen and physical keypad
            // are merged into the saved preview without losing authored object placement.
            || disasterType == GameManager.DisasterType.Tornado
            // Avalanche's old saved phone hierarchy predates the wildfire-style
            // phone. Rebuild and merge saved map edits so the new phone is applied.
            || disasterType == GameManager.DisasterType.Avalanche;
        if (rebuildFromCurrentCode
            && bootstrap.RegenerateMapEditingPreviewFromSavedPrefabForEditor(disasterType, savedPreview))
        {
            GameObject refreshedPreview = GameObject.Find(PreviewRootName);
            if (refreshedPreview == null)
                return false;

            // Capture the generated Play Mode material instance before saving the prefab.
            if (disasterType == GameManager.DisasterType.Landslide)
                SaveLandslideTreeGuidancePreviewMaterial(refreshedPreview);

            // Rebuild from current scene-generation code, then merge the saved map edits.
            // This keeps prior placements while allowing corrections to reach the preview.
            if (!SavePreviewSnapshot(refreshedPreview, disasterType))
                return false;

            if (oldPreview != null)
                Undo.DestroyObjectImmediate(oldPreview);
            return true;
        }

        GameObject restoredPreview = PrefabUtility.InstantiatePrefab(
            savedPreview, SceneManager.GetActiveScene()) as GameObject;
        if (restoredPreview == null)
            return false;

        if (oldPreview != null)
            Undo.DestroyObjectImmediate(oldPreview);

        restoredPreview.name = PreviewRootName;
        restoredPreview.tag = "Untagged";
        PrototypeMapPreviewInfo previewInfo = restoredPreview.GetComponent<PrototypeMapPreviewInfo>();
        if (previewInfo == null)
            previewInfo = Undo.AddComponent<PrototypeMapPreviewInfo>(restoredPreview);
        previewInfo.DisasterType = disasterType;
        Undo.RegisterCreatedObjectUndo(restoredPreview, "Kaydedilmiş harita önizlemesini yükle");
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return true;
    }

    private static bool HasMissingRenderableMesh(GameObject preview)
    {
        MeshFilter[] meshFilters = preview.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < meshFilters.Length; i++)
        {
            MeshFilter meshFilter = meshFilters[i];
            Renderer renderer = meshFilter.GetComponent<Renderer>();
            if (meshFilter.sharedMesh == null && renderer != null && renderer.enabled)
                return true;
        }

        return false;
    }

    private static bool HasLegacyProceduralSharedTrees(GameObject preview, GameManager.DisasterType disasterType)
    {
        string rootPrefix = disasterType switch
        {
            GameManager.DisasterType.Landslide => "Dağ Çamı ve Yapraklı Ağaç ",
            GameManager.DisasterType.Wildfire => "Çam Ağacı - Orman Yangını Alanı ",
            GameManager.DisasterType.Storm => "Fırtınada Eğilen Kıyı Ağacı ",
            _ => null
        };
        if (string.IsNullOrEmpty(rootPrefix))
            return false;
        string expectedModelName = disasterType == GameManager.DisasterType.Wildfire
            ? "birch_big_002"
            : "birch_medium_001";

        Transform[] transforms = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform item = transforms[i];
            if (!item.name.StartsWith(rootPrefix))
                continue;

            bool hasSharedModel = false;
            bool hasLegacyTreeMarker = false;
            for (int childIndex = 0; childIndex < item.childCount; childIndex++)
            {
                if (item.GetChild(childIndex).name == expectedModelName)
                {
                    hasSharedModel = true;
                }
            }

            if (disasterType == GameManager.DisasterType.Landslide)
            {
                Transform[] treeParts = item.GetComponentsInChildren<Transform>(true);
                for (int partIndex = 0; partIndex < treeParts.Length; partIndex++)
                    if (treeParts[partIndex].name == "Ağaç Üstü İnceleme İşareti")
                    {
                        hasLegacyTreeMarker = true;
                        break;
                    }
            }

            if (!hasSharedModel || hasLegacyTreeMarker)
                return true;
        }

        return false;
    }

    private static bool HasLegacyProceduralAvalancheTrees(GameObject preview)
    {
        Transform[] transforms = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform item = transforms[i];
            if (!item.name.StartsWith("Karlı Dağ Çamı "))
                continue;

            for (int childIndex = 0; childIndex < item.childCount; childIndex++)
                if (item.GetChild(childIndex).name == "Çam Gövdesi")
                    return true;
        }

        return false;
    }

    private static bool HasUntexturedAvalancheTrees(GameObject preview)
    {
        Transform[] transforms = preview.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform item = transforms[i];
            if (!item.name.StartsWith("Karlı Dağ Çamı "))
                continue;

            Renderer[] renderers = item.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Material[] materials = renderers[rendererIndex].sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material == null)
                        continue;

                    string name = material.name.ToLowerInvariant();
                    if (!name.Contains("needles") && !name.Contains("snow")
                        && !name.Contains("branch") && !name.Contains("bark"))
                        continue;

                    Texture baseTexture = material.HasProperty("_BaseMap")
                        ? material.GetTexture("_BaseMap")
                        : material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                    if (baseTexture == null)
                        return true;

                    if (name.Contains("needles") && material.HasProperty("_AlphaClip")
                        && material.GetFloat("_AlphaClip") < 0.5f)
                        return true;
                }
            }
        }

        return false;
    }

    private static void SetEarthquakeTerrainActive(bool active, bool moveUnderEarthquakeRoot)
    {
        GameObject terrain = FindInActiveScene("Terrain");
        GameObject terrainRoot = FindInActiveScene(EarthquakeTerrainRootName);
        if (terrain == null && terrainRoot == null)
            return;

        if (terrainRoot == null && moveUnderEarthquakeRoot)
        {
            terrainRoot = new GameObject(EarthquakeTerrainRootName);
            Undo.RegisterCreatedObjectUndo(terrainRoot, "Deprem harita grubunu oluştur");
        }

        if (terrainRoot == null)
            return;

        if (terrain != null && terrain.transform.parent != terrainRoot.transform)
            Undo.SetTransformParent(terrain.transform, terrainRoot.transform, "Terrain'i deprem haritasına ekle");

        terrainRoot.SetActive(active);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static GameObject FindInActiveScene(string objectName)
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
                return roots[i];

            Transform[] children = roots[i].GetComponentsInChildren<Transform>(true);
            for (int childIndex = 0; childIndex < children.Length; childIndex++)
                if (children[childIndex].name == objectName)
                    return children[childIndex].gameObject;
        }

        return null;
    }

    private static GameObject FindPlacementRoot()
    {
        return GameObject.Find(PlacementRootName);
    }

    private static void SelectOrCreatePlacementRoot()
    {
        if (EditorApplication.isPlaying)
            return;

        GameObject root = FindPlacementRoot();
        if (root == null)
        {
            root = new GameObject(PlacementRootName);
            Undo.RegisterCreatedObjectUndo(root, "Harita yerleşim kökü oluştur");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
    }

    private static void ParentSelectionToPlacementRoot()
    {
        GameObject root = FindPlacementRoot();
        if (root == null)
            return;

        foreach (GameObject selected in Selection.gameObjects)
        {
            if (selected == null || selected == root || selected.transform.IsChildOf(root.transform))
                continue;

            Undo.SetTransformParent(selected.transform, root.transform, "Harita nesnesini kalıcı köke al");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static void FocusMapInSceneView()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null)
            view = GetWindow<SceneView>();

        view.pivot = new Vector3(-5.5f, 0f, 1f);
        view.size = 28f;
        view.orthographic = false;
        view.rotation = Quaternion.Euler(48f, 35f, 0f);
        view.Repaint();
    }
}
