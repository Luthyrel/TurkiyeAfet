using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class PrototypeUI : MonoBehaviour
{
    private PrototypeBootstrap owner;
    private Font font;
    private Canvas canvas;
    private GameObject mainPage;
    private GameObject controlsPage;
    private GameObject keyBindingsPage;
    private Text moveForwardKeyLabel, moveBackwardKeyLabel, moveLeftKeyLabel, moveRightKeyLabel;
    private Text runKeyLabel, crouchKeyLabel, interactKeyLabel, rebindStatusText;
    private Text tableHoldKeyLabel, mainMenuControlSummaryText;
    private Text[] rebindValueLabels = new Text[7];
    private PrototypeKeyBindings.Action? waitingForKey;
    private GameObject provincePage;
    private GameObject introPage;
    private GameObject hudPage;
    private GameObject pausePage;
    private GameObject settingsPage;
    private GameObject resultPage;
    private Text phaseText;
    private Text taskText;
    private Text scoreText;
    private Text fpsCounterText;
    private float fpsUpdateTimer;
    private int fpsFrameCount;
    private RectTransform hudPanelRect;
    private Text promptText;
    private Text noticeText;
    private Text resultTitle;
    private Text resultScore;
    private Text resultReview;
    private Text provinceHoverText;
    private Text provinceSelectedText;
    private Text provinceScenarioText;
    private Text provinceMapSubtitle;
    private Text introProvinceLabel;
    private Text introScenarioTitle;
    private Text introScenarioInfo;
    private Text quakeStartHint;
    private RectTransform landslideDirectionArrowRect;
    private Transform landslideWorldArrow;
    private Renderer landslideWorldArrowRenderer;
    private RectTransform targetGuideRect;
    private Text targetGuideText;
    private GameObject trappedOverlay;
    private GameObject floodDialogueOverlay;
    private Image trappedOverlayImage;
    private Text trappedTitle;
    private Text trappedQuestion;
    private Text trappedFeedback;
    private Text floodDialogueTitle;
    private Text floodDialogueBody;
    private Text floodDialogueFeedback;
    private Text floodDialogueHint;
    private float floodDialogueAnswerReadyAt;
    private Button[] trappedChoiceButtons;
    private Button[] floodDialogueButtons;
    private Button provinceContinueButton;
    private Button resetProgressButton;
    private bool settingsReturnToMainMenu;
    private ProvinceMapView provinceMapView;

    public void Initialize(PrototypeBootstrap bootstrap)
    {
        owner = bootstrap;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObject = new GameObject("Türkçe Arayüz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (EventSystem.current == null)
        {
            GameObject eventObject = new GameObject("Arayüz Olay Sistemi", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(transform, false);
        }

        BuildMainPage();
        BuildControlsPage();
        BuildProvincePage();
        BuildIntroPage();
        BuildHud();
        BuildPausePage();
        BuildSettingsPage();
        BuildKeyBindingsPage();
        BuildResultPage();
        ShowMainPage();
    }

    private void Update()
    {
        if (fpsCounterText != null && hudPage != null && hudPage.activeSelf)
        {
            fpsFrameCount++;
            fpsUpdateTimer += Time.unscaledDeltaTime;
            if (fpsUpdateTimer >= 0.25f)
            {
                float fps = fpsFrameCount / fpsUpdateTimer;
                fpsCounterText.text = "FPS  " + Mathf.RoundToInt(fps);
                fpsFrameCount = 0;
                fpsUpdateTimer = 0f;
            }
        }

        if (floodDialogueOverlay != null && floodDialogueOverlay.activeSelf)
        {
            bool canAnswer = Time.unscaledTime >= floodDialogueAnswerReadyAt;
            foreach (Button button in floodDialogueButtons)
                if (button != null && button.gameObject.activeSelf)
                    button.interactable = canAnswer;
            if (floodDialogueHint != null)
                floodDialogueHint.text = canAnswer
                    ? "Yanıtı fareyle seç veya 1 / 2 / 3 tuşuna bas"
                    : "Operatörün sorusunu ve seçenekleri oku; yanıtlar birazdan açılacak";
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (waitingForKey.HasValue)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                waitingForKey = null;
                if (rebindStatusText != null) rebindStatusText.text = "Tuş ataması iptal edildi.";
                return;
            }
            foreach (var keyControl in keyboard.allKeys)
            {
                if (!keyControl.wasPressedThisFrame) continue;
                PrototypeKeyBindings.Action action = waitingForKey.Value;
                if (PrototypeKeyBindings.TrySetKey(action, keyControl.keyCode))
                {
                    waitingForKey = null;
                    RefreshKeyBindingLabels();
                    RefreshControlsPageLabels();
                    if (rebindStatusText != null) rebindStatusText.text = "Tuş ataması kaydedildi.";
                }
                else if (rebindStatusText != null)
                    rebindStatusText.text = "Bu tuş başka bir işlemde kullanılıyor veya seçilemiyor.";
                return;
            }
            return;
        }

        if (floodDialogueOverlay != null && floodDialogueOverlay.activeSelf)
        {
            if (Time.unscaledTime < floodDialogueAnswerReadyAt)
                return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                owner.Scenario?.SelectFloodDialogueChoice(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                owner.Scenario?.SelectFloodDialogueChoice(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                owner.Scenario?.SelectFloodDialogueChoice(2);
            return;
        }

        if (provincePage.activeSelf && keyboard.escapeKey.wasPressedThisFrame)
        {
            PrototypeAudio.PlayUiSelect();
            ShowMainPage();
        }
        else if (introPage.activeSelf)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                PrototypeAudio.PlayUiSelect();
                ShowProvincePage();
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                PrototypeAudio.PlayUiSelect();
                owner.StartPlayableScenario();
            }
        }
        else if (pausePage.activeSelf)
        {
            if (keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                PrototypeAudio.PlayUiSelect();
                owner.ResumeGame();
            }
        }
        else if (resultPage.activeSelf && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            PrototypeAudio.PlayUiSelect();
            ShowMainPage();
        }
        else if (mainPage.activeSelf && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            PrototypeAudio.PlayUiSelect();
            ShowProvincePage();
        }
    }

    private void BuildMainPage()
    {
        mainPage = MakePage("Ana Menü", new Color32(10, 20, 32, 255));
        AddText(mainPage.transform, "Eyebrow", "T Ü R K İ Y E   A F E T   /   E Ğ İ T İ M   T A T B İ K A T I",
            new Vector2(0.07f, 0.84f), new Vector2(0.90f, 0.94f), 22, new Color32(94, 215, 196, 255), TextAnchor.MiddleLeft);
        AddText(mainPage.transform, "Başlık", "Hazırlık hayat kurtarır.",
            new Vector2(0.07f, 0.56f), new Vector2(0.72f, 0.82f), 58, Color.white, TextAnchor.MiddleLeft);
        AddText(mainPage.transform, "Açıklama",
            "Türkiye'deki afetlere hazırlık için etkileşimli 3D eğitim.\nEvini güvenli hâle getir, sarsıntıda doğru davran, güvenli alana ulaş.",
            new Vector2(0.07f, 0.38f), new Vector2(0.72f, 0.55f), 25, new Color32(198, 211, 224, 255), TextAnchor.UpperLeft);

        RectTransform card = MakeRect(mainPage.transform, "Menü Kartı", new Vector2(0.70f, 0.13f), new Vector2(0.95f, 0.87f));
        AddImage(card.gameObject, new Color32(20, 37, 53, 245));
        AddText(card, "Kart Başlığı", "TATBİKATA HAZIR MISIN?", new Vector2(0.08f, 0.79f), new Vector2(0.92f, 0.94f),
            19, new Color32(123, 220, 204, 255), TextAnchor.MiddleLeft);
        AddText(card, "Kart Açıklaması", "İl seçerek afet farkındalık tatbikatına katıl.",
            new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.79f), 20, Color.white, TextAnchor.UpperLeft);

        AddButton(card, "Yeni Oyun", "YENİ TATBİKAT", new Vector2(0.08f, 0.59f), new Vector2(0.92f, 0.69f), true,
            ShowProvincePage);
        AddButton(card, "Ayarlar", "AYARLAR", new Vector2(0.08f, 0.46f), new Vector2(0.92f, 0.56f), false,
            ShowSettingsFromMainMenu);
        AddButton(card, "Tuşlar", "TUŞLAR", new Vector2(0.08f, 0.33f), new Vector2(0.92f, 0.43f), false,
            ShowControlsPage);
        resetProgressButton = AddButton(card, "İlerlemeyi Sıfırla", "İLERLEMEYİ SIFIRLA",
            new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.30f), false, ResetProgress);
        AddButton(card, "Ana Menüden Çıkış", "OYUNDAN ÇIK",
            new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.17f), false, owner.QuitGame);
        mainMenuControlSummaryText = AddText(card, "Kısa Kontrol Özeti", GetShortControlsSummary(),
            new Vector2(0.08f, 0.015f), new Vector2(0.92f, 0.06f), 11, new Color32(175, 193, 208, 255), TextAnchor.MiddleLeft);
        AddText(mainPage.transform, "Alt Bilgi", "3D OYNANABİLİR PROTOTİP     •     TÜRKÇE     •     WINDOWS",
            new Vector2(0.07f, 0.035f), new Vector2(0.93f, 0.085f), 15, new Color32(112, 137, 158, 255), TextAnchor.MiddleLeft);
    }

    private void BuildControlsPage()
    {
        controlsPage = MakePage("Tuşlar ve Kontroller", new Color32(3, 8, 15, 255));
        Color cyan = new Color32(112, 137, 158, 255);
        Color blue = new Color32(198, 211, 224, 255);
        Color muted = new Color32(177, 198, 213, 255);
        AddText(controlsPage.transform, "Başlık", "TUŞLAR VE KONTROLLER",
            new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.96f), 34, cyan, TextAnchor.MiddleLeft);
        AddText(controlsPage.transform, "Açıklama", "Hareket ve etkileşim tuşları",
            new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.87f), 18, muted, TextAnchor.MiddleLeft);

        moveForwardKeyLabel = AddControlCard(controlsPage.transform, "Hareket",
            GetMovementKeysLabel(), "Yürü ve yön değiştir", 0, 0, cyan, blue);
        interactKeyLabel = AddControlCard(controlsPage.transform, "Etkileşim",
            PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " / SOL TIK",
            "Nesnelerle etkileş; görev nesnesini kullan", 1, 0, cyan, blue);
        runKeyLabel = AddControlCard(controlsPage.transform, "Koş",
            PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Run), "Basılı tutarak koş", 2, 0, cyan, blue);
        crouchKeyLabel = AddControlCard(controlsPage.transform, "Çömel",
            PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Crouch), "Çömel veya ayağa kalk", 0, 1, cyan, blue);
        AddControlCard(controlsPage.transform, "Duraklat", "ESC",
            "Oyunu duraklat veya menüyü aç", 1, 1, cyan, blue);
        AddControlCard(controlsPage.transform, "İncele",
            PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " / SOL TIK",
            "Bazı bulguları yakından incelemek için basılı tut", 2, 1, cyan, blue);

        RectTransform tableCard = MakeRect(controlsPage.transform, "Deprem Masaya Tutunma Kartı",
            new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.29f));
        AddImage(tableCard.gameObject, new Color32(10, 23, 36, 255));
        DrawTableHoldIcon(tableCard, cyan, blue);
        tableHoldKeyLabel = AddText(tableCard, "Masa Tuşu",
            PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " / SOL TIK",
            new Vector2(0.20f, 0.53f), new Vector2(0.43f, 0.86f), 22, cyan, TextAnchor.MiddleLeft);
        AddText(tableCard, "Masa Açıklaması", "Depremde güvenli masanın yanına geç ve etkileşim tuşuna veya sol tıka basılı tutun. Sarsıntı sürerken masanın altında kal.",
            new Vector2(0.20f, 0.14f), new Vector2(0.93f, 0.55f), 18, Color.white, TextAnchor.MiddleLeft);
        AddButton(controlsPage.transform, "Tuşlar Geri", "ANA MENÜYE DÖN",
            new Vector2(0.39f, 0.035f), new Vector2(0.61f, 0.10f), false, ShowMainPage);
    }

    private Text AddControlCard(Transform parent, string title, string keys, string description,
        int column, int row, Color cyan, Color blue)
    {
        float left = 0.08f + column * 0.285f;
        float bottom = row == 0 ? 0.56f : 0.34f;
        RectTransform card = MakeRect(parent, title + " Kontrol Kartı",
            new Vector2(left, bottom), new Vector2(left + 0.265f, bottom + 0.20f));
        AddImage(card.gameObject, new Color32(10, 23, 36, 255));
        DrawControlIcon(card, title, cyan, blue);
        AddText(card, "Kontrol Başlığı", title, new Vector2(0.33f, 0.67f), new Vector2(0.95f, 0.90f),
            18, Color.white, TextAnchor.MiddleLeft);
        Text keyLabel = AddText(card, "Tuş İkonu", keys, new Vector2(0.33f, 0.39f), new Vector2(0.95f, 0.68f),
            21, column == 1 ? blue : cyan, TextAnchor.MiddleLeft);
        AddText(card, "Kontrol Açıklaması", description, new Vector2(0.33f, 0.07f), new Vector2(0.95f, 0.38f),
            15, new Color32(177, 198, 213, 255), TextAnchor.MiddleLeft);
        return keyLabel;
    }

    private void DrawControlIcon(Transform parent, string kind, Color cyan, Color blue)
    {
        RectTransform sign = MakeRect(parent, kind + " Kare İşaret", new Vector2(0.045f, 0.14f), new Vector2(0.29f, 0.87f));
        AddImage(sign.gameObject, new Color32(20, 37, 53, 255));
        Transform icon = sign.transform;
        DrawStroke(icon, "Piktogram Üst Çerçeve", 0.5f, 0.96f, 0.88f, 0.025f, 0f, cyan);
        DrawStroke(icon, "Piktogram Alt Çerçeve", 0.5f, 0.04f, 0.88f, 0.025f, 0f, cyan);
        DrawStroke(icon, "Piktogram Sol Çerçeve", 0.04f, 0.5f, 0.025f, 0.88f, 0f, cyan);
        DrawStroke(icon, "Piktogram Sağ Çerçeve", 0.96f, 0.5f, 0.025f, 0.88f, 0f, cyan);
        Image pictogram = MakeRect(icon, kind + " Trafik Levhası Piktogramı",
            new Vector2(0.11f, 0.11f), new Vector2(0.89f, 0.89f)).gameObject.AddComponent<Image>();
        if (kind == "Koş")
            pictogram.sprite = LoadVectorControlSprite("Run");
        else if (kind == "Çömel")
            pictogram.sprite = LoadVectorControlSprite("Crouch");
        else
            pictogram.sprite = CreateControlPictogram(kind, new Color32(198, 211, 224, 255));
        pictogram.preserveAspect = true;
    }

    private Sprite LoadVectorControlSprite(string assetName)
    {
        Texture2D texture = Resources.Load<Texture2D>("ControlIcons/" + assetName);
        if (texture == null)
        {
            return null;
        }
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateControlPictogram(string kind, Color tint)
    {
        const int size = 96;
        Color32[] pixels = new Color32[size * size];
        Color32 ink = tint;
        void Dot(int x, int y)
        {
            if (x >= 0 && x < size && y >= 0 && y < size)
                pixels[y * size + x] = ink;
        }
        void Disc(float cx, float cy, float radius)
        {
            int r = Mathf.CeilToInt(radius);
            for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= radius * radius)
                    Dot(Mathf.RoundToInt(cx) + x, Mathf.RoundToInt(cy) + y);
        }
        void Bar(Vector2 a, Vector2 b, float thickness)
        {
            float minX = Mathf.Min(a.x, b.x) - thickness;
            float maxX = Mathf.Max(a.x, b.x) + thickness;
            float minY = Mathf.Min(a.y, b.y) - thickness;
            float maxY = Mathf.Max(a.y, b.y) + thickness;
            float lengthSq = (b - a).sqrMagnitude;
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
            for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
            {
                Vector2 p = new Vector2(x, y);
                float t = lengthSq > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, b - a) / lengthSq) : 0f;
                if ((p - (a + (b - a) * t)).sqrMagnitude <= thickness * thickness)
                    Dot(x, y);
            }
        }
        void Arrow(Vector2 start, Vector2 end, float thickness, float head)
        {
            Bar(start, end, thickness);
            Vector2 direction = (end - start).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x);
            Bar(end, end - direction * head + side * head * 0.72f, thickness);
            Bar(end, end - direction * head - side * head * 0.72f, thickness);
        }

        if (kind == "Hareket")
        {
            Arrow(new Vector2(48, 49), new Vector2(48, 80), 5f, 13f);
            Arrow(new Vector2(47, 48), new Vector2(16, 48), 5f, 13f);
            Arrow(new Vector2(49, 48), new Vector2(80, 48), 5f, 13f);
            Arrow(new Vector2(48, 47), new Vector2(48, 16), 5f, 13f);
        }
        else if (kind == "Etkileşim")
        {
            // Arrow activating a clear square button.
            Bar(new Vector2(55, 40), new Vector2(81, 40), 3f);
            Bar(new Vector2(81, 40), new Vector2(81, 68), 3f);
            Bar(new Vector2(81, 68), new Vector2(55, 68), 3f);
            Bar(new Vector2(55, 68), new Vector2(55, 40), 3f);
            Disc(68, 54, 5f);
            Arrow(new Vector2(15, 54), new Vector2(46, 54), 5f, 12f);
        }
        else if (kind == "Duraklat")
        {
            for (int y = 22; y <= 74; y++)
            for (int x = 28; x <= 39; x++) Dot(x, y);
            for (int y = 22; y <= 74; y++)
            for (int x = 57; x <= 68; x++) Dot(x, y);
        }
        else if (kind == "İncele")
        {
            for (int y = 43; y <= 77; y++)
            for (int x = 18; x <= 52; x++)
            {
                float distance = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(35, 60)) - 17f);
                if (distance < 3.5f) Dot(x, y);
            }
            Bar(new Vector2(49, 46), new Vector2(77, 18), 5f);
        }
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = kind + " Kare Piktogram",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private void DrawStroke(Transform parent, string name, float centerX, float centerY,
        float width, float height, float angle, Color color)
    {
        RectTransform stroke = MakeRect(parent, name,
            new Vector2(centerX - width * 0.5f, centerY - height * 0.5f),
            new Vector2(centerX + width * 0.5f, centerY + height * 0.5f));
        stroke.localRotation = Quaternion.Euler(0f, 0f, angle);
        AddImage(stroke.gameObject, color);
    }

    private void DrawTableHoldIcon(Transform parent, Color cyan, Color blue)
    {
        RectTransform sign = MakeRect(parent, "Deprem Kare İşareti", new Vector2(0.035f, 0.08f), new Vector2(0.17f, 0.92f));
        AddImage(sign.gameObject, new Color32(20, 37, 53, 255));
        DrawStroke(sign, "Deprem Piktogram Çerçeve Üst", 0.5f, 0.96f, 0.88f, 0.025f, 0f, cyan);
        DrawStroke(sign, "Deprem Piktogram Çerçeve Alt", 0.5f, 0.04f, 0.88f, 0.025f, 0f, cyan);
        DrawStroke(sign, "Deprem Piktogram Çerçeve Sol", 0.04f, 0.5f, 0.025f, 0.88f, 0f, cyan);
        DrawStroke(sign, "Deprem Piktogram Çerçeve Sağ", 0.96f, 0.5f, 0.025f, 0.88f, 0f, cyan);
        Image pictogram = MakeRect(sign, "Masa Altında Korunma Piktogramı",
            new Vector2(0.11f, 0.11f), new Vector2(0.89f, 0.89f)).gameObject.AddComponent<Image>();
        pictogram.sprite = LoadVectorControlSprite("TableSafety");
        pictogram.preserveAspect = true;
    }

    private void ShowControlsPage()
    {
        RefreshControlsPageLabels();
        SetPages(controlsPage);
        owner.SetPlayerControls(false);
    }

    private void BuildProvincePage()
    {
        provincePage = MakePage("İl Seçimi", new Color32(10, 20, 32, 255));
        AddText(provincePage.transform, "Başlık", "Türkiye haritasından il seç",
            new Vector2(0.04f, 0.87f), new Vector2(0.70f, 0.96f), 38, Color.white, TextAnchor.MiddleLeft);
        provinceMapSubtitle = AddText(provincePage.transform, "Harita açıklaması", "İl sınırlarının üzerine gel; tıklayarak veya ok tuşlarıyla seç",
            new Vector2(0.04f, 0.82f), new Vector2(0.70f, 0.88f), 17, new Color32(171, 193, 208, 255), TextAnchor.MiddleLeft);

        RectTransform mapFrame = MakeRect(provincePage.transform, "İl Sınırları Haritası Çerçevesi",
            new Vector2(0.035f, 0.155f), new Vector2(0.705f, 0.81f));
        AddImage(mapFrame.gameObject, new Color32(20, 37, 53, 245));
        RectTransform mapRect = MakeRect(mapFrame, "Türkiye İl Haritası",
            Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        RawImage mapImage = mapRect.gameObject.AddComponent<RawImage>();
        mapImage.texture = Resources.Load<Texture2D>("ProvinceMap/turkey-provinces");
        mapImage.color = Color.white;
        mapImage.raycastTarget = false;
        RectTransform overlayRect = MakeRect(mapRect, "İl Vurgu Katmanı", Vector2.zero, Vector2.one);
        RawImage overlay = overlayRect.gameObject.AddComponent<RawImage>();
        overlay.color = Color.white;
        overlay.raycastTarget = false;
        provinceMapView = mapRect.gameObject.AddComponent<ProvinceMapView>();
        provinceMapView.ProvinceHovered += HandleProvinceHover;
        provinceMapView.ProvinceSelected += HandleProvinceSelected;
        provinceMapView.ContinueRequested += ShowIntroPage;
        provinceMapView.Initialize(mapRect, overlay);

        RectTransform details = MakeRect(provincePage.transform, "İl Bilgi Kartı",
            new Vector2(0.73f, 0.155f), new Vector2(0.97f, 0.81f));
        AddImage(details.gameObject, new Color32(20, 37, 53, 245));
        AddText(details, "Seçim etiketi", "İl bilgisi", new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f),
            17, new Color32(94, 215, 196, 255), TextAnchor.MiddleLeft);
        provinceSelectedText = AddText(details, "İl Adı", "Haritada bir il seç",
            new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.84f), 31, Color.white, TextAnchor.MiddleLeft);
        provinceHoverText = AddText(details, "Harita Önizlemesi", "İl sınırlarının üzerine gelerek adını gör.",
            new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.65f), 16, new Color32(171, 193, 208, 255), TextAnchor.MiddleLeft);
        provinceScenarioText = AddText(details, "Senaryo Bilgisi", "İl seçimi yapılınca eğitim senaryosu burada gösterilir.",
            new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.52f), 18, new Color32(198, 211, 224, 255), TextAnchor.UpperLeft);
        provinceContinueButton = AddButton(details, "Tatbikata Devam", "SENARYOYU GÖR",
            new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.23f), true, ShowIntroPage);
        provinceContinueButton.interactable = false;
        AddText(details, "Klavye Yardımı", "← / → il seç   •   Enter devam",
            new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.09f), 15, new Color32(171, 193, 208, 255), TextAnchor.MiddleLeft);

        AddButton(provincePage.transform, "Geri", "ANA MENÜ",
            new Vector2(0.035f, 0.055f), new Vector2(0.155f, 0.12f), false, ShowMainPage);
        AddText(provincePage.transform, "Harita Atfı",
            "İl sınırları: geoBoundaries / OpenStreetMap contributors • CC BY-SA 2.0 • geoboundaries.org",
            new Vector2(0.18f, 0.045f), new Vector2(0.70f, 0.12f), 14, new Color32(142, 164, 180, 255), TextAnchor.MiddleLeft);
    }

    private void BuildIntroPage()
    {
        introPage = MakePage("Senaryo Tanıtımı", new Color32(10, 20, 32, 255));
        introProvinceLabel = AddText(introPage.transform, "Etiket", "İL SEÇİLMEDİ   /   EĞİTİM TATBİKATI",
            new Vector2(0.12f, 0.79f), new Vector2(0.88f, 0.90f), 20, new Color32(94, 215, 196, 255), TextAnchor.MiddleCenter);
        introScenarioTitle = AddText(introPage.transform, "Başlık", "Deprem: Ev içi hazırlık ve güvenli tahliye",
            new Vector2(0.12f, 0.65f), new Vector2(0.88f, 0.80f), 39, Color.white, TextAnchor.MiddleCenter);
        introScenarioInfo = AddText(introPage.transform, "Bilgi",
            "Rafı sabitle, ağır eşyayı aşağı al ve çıkış yolunu aç.\nSarsıntıda sağlam bir eşyanın yanında çök-kapan-tutun.\nSonrasında çevreni kontrol et; gaz kokusu varsa vanayı güvenliyse kapat, kapı ve pencereleri aç ve elektrik düğmelerine dokunmadan toplanma alanına ilerle.",
            new Vector2(0.20f, 0.37f), new Vector2(0.80f, 0.61f), 23, new Color32(198, 211, 224, 255), TextAnchor.MiddleCenter);
        AddButton(introPage.transform, "Başlat", "TATBİKATI BAŞLAT",
            new Vector2(0.36f, 0.20f), new Vector2(0.64f, 0.32f), true, owner.StartPlayableScenario);
        AddButton(introPage.transform, "Geri", "HARİTAYA DÖN",
            new Vector2(0.38f, 0.08f), new Vector2(0.62f, 0.17f), false, ShowProvincePage);
    }

    private void BuildHud()
    {
        hudPage = MakePage("Oyun Arayüzü", new Color(0f, 0f, 0f, 0f));
        RectTransform panel = MakeRect(hudPage.transform, "Görev Paneli", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(26f, -24f), new Vector2(430f, 300f), new Color(0f, 0f, 0f, 0f));
        hudPanelRect = panel;
        AddImage(panel.gameObject, new Color32(10, 20, 32, 220));
        phaseText = AddText(panel, "Aşama", "HAZIRLIK", new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.95f),
            19, new Color32(94, 215, 196, 255), TextAnchor.MiddleLeft);
        taskText = AddText(panel, "Görevler", "", new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.76f),
            18, Color.white, TextAnchor.UpperLeft);
        taskText.supportRichText = true;
        scoreText = AddText(panel, "Puan", "PUAN  0", new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.21f),
            17, new Color32(255, 206, 123, 255), TextAnchor.MiddleLeft);

        RectTransform fpsPanel = MakeRect(hudPage.transform, "FPS Sayacı", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-24f, 24f), new Vector2(130f, 38f), new Color32(10, 20, 32, 190));
        fpsCounterText = AddText(fpsPanel, "FPS Değeri", "FPS  --", new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.96f),
            16, new Color32(235, 248, 244, 255), TextAnchor.MiddleCenter);

        RectTransform prompt = MakeRect(hudPage.transform, "Etkileşim İpucu", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 70f), new Vector2(800f, 54f), new Color32(10, 20, 32, 225));
        promptText = AddText(prompt, "İpucu", "", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f),
            21, Color.white, TextAnchor.MiddleCenter);

        AddText(hudPage.transform, "Nişangâh", "•", new Vector2(0.49f, 0.48f), new Vector2(0.51f, 0.52f),
            26, new Color32(255, 255, 255, 220), TextAnchor.MiddleCenter);
        noticeText = AddText(hudPage.transform, "Bilgilendirme", "", new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.30f),
            21, new Color32(255, 225, 164, 255), TextAnchor.MiddleCenter);
        quakeStartHint = AddText(hudPage.transform, "Deprem Geri Sayımı", "",
            new Vector2(0.70f, 0.86f), new Vector2(0.98f, 0.94f), 17,
            new Color32(255, 225, 164, 255), TextAnchor.MiddleRight);
        landslideDirectionArrowRect = MakeRect(hudPage.transform, "Heyelan Güvenli Alan Yön Oku",
            new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(96f, 72f), new Color32(10, 20, 32, 210));
        AddText(landslideDirectionArrowRect, "Yön Oku", "▲", Vector2.zero, Vector2.one, 58, new Color32(94, 235, 195, 255), TextAnchor.MiddleCenter);
        landslideDirectionArrowRect.gameObject.SetActive(false);

        targetGuideRect = MakeRect(hudPage.transform, "Aktif Görev Yön İşareti",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250f, 42f),
            new Color32(10, 20, 32, 215));
        targetGuideText = AddText(targetGuideRect, "Hedef Adı", "", Vector2.zero, Vector2.one, 16,
            new Color32(235, 248, 244, 255), TextAnchor.MiddleCenter);
        targetGuideRect.gameObject.SetActive(false);
        BuildFloodDialogueOverlay();
        BuildTrappedOverlay();
    }

    private void BuildFloodDialogueOverlay()
    {
        RectTransform overlay = MakeRect(hudPage.transform, "112 ve Resmî Duyuru Diyaloğu", Vector2.zero, Vector2.one);
        floodDialogueOverlay = overlay.gameObject;
        AddImage(floodDialogueOverlay, new Color32(5, 12, 20, 205));

        RectTransform card = MakeRect(overlay, "Diyalog Kartı", new Vector2(0.18f, 0.17f), new Vector2(0.82f, 0.83f));
        AddImage(card.gameObject, new Color32(18, 34, 48, 250));
        floodDialogueTitle = AddText(card, "Diyalog Başlığı", "112 ACİL ÇAĞRI MERKEZİ",
            new Vector2(0.07f, 0.84f), new Vector2(0.93f, 0.96f), 28,
            new Color32(94, 215, 196, 255), TextAnchor.MiddleCenter);
        floodDialogueBody = AddText(card, "Operatör Duyurusu", "",
            new Vector2(0.09f, 0.62f), new Vector2(0.91f, 0.83f), 22,
            Color.white, TextAnchor.MiddleCenter);
        floodDialogueFeedback = AddText(card, "Diyalog Geri Bildirimi", "",
            new Vector2(0.09f, 0.54f), new Vector2(0.91f, 0.62f), 17,
            new Color32(255, 206, 123, 255), TextAnchor.MiddleCenter);

        floodDialogueButtons = new Button[3];
        float[] buttonBottoms = { 0.39f, 0.24f, 0.09f };
        for (int i = 0; i < floodDialogueButtons.Length; i++)
        {
            int choice = i;
            floodDialogueButtons[i] = AddButton(card, "Diyalog Yanıtı " + (i + 1), "",
                new Vector2(0.08f, buttonBottoms[i]), new Vector2(0.92f, buttonBottoms[i] + 0.12f),
                false, () => owner.Scenario?.SelectFloodDialogueChoice(choice));
        }
        floodDialogueHint = AddText(card, "Diyalog Kontrol İpucu", "Yanıtları okumak için bekle",
            new Vector2(0.08f, 0.015f), new Vector2(0.92f, 0.075f), 14,
            new Color32(172, 191, 205, 255), TextAnchor.MiddleCenter);
        floodDialogueOverlay.SetActive(false);
    }

    public void ShowFloodDialogue(string title, string body, string[] options, string feedback)
    {
        if (floodDialogueOverlay == null)
            return;

        floodDialogueTitle.text = title;
        floodDialogueBody.text = body;
        floodDialogueFeedback.text = feedback;
        int readingCharacters = (body ?? string.Empty).Length;
        if (options != null)
            foreach (string option in options)
                readingCharacters += (option ?? string.Empty).Length;
        float readingSeconds = Mathf.Clamp(2.5f + readingCharacters / 75f, 3f, 9f);
        floodDialogueAnswerReadyAt = Time.unscaledTime + readingSeconds;
        for (int i = 0; i < floodDialogueButtons.Length; i++)
        {
            bool visible = options != null && i < options.Length;
            floodDialogueButtons[i].gameObject.SetActive(visible);
            floodDialogueButtons[i].interactable = false;
            if (visible)
                floodDialogueButtons[i].GetComponentInChildren<Text>().text = (i + 1) + "   " + options[i];
        }
        floodDialogueOverlay.SetActive(true);
        floodDialogueOverlay.transform.SetAsLastSibling();
    }

    public void HideFloodDialogue()
    {
        if (floodDialogueOverlay != null)
            floodDialogueOverlay.SetActive(false);
    }

    private void BuildTrappedOverlay()
    {
        RectTransform panel = MakeRect(hudPage.transform, "Enkaz Altı Ekranı", Vector2.zero, Vector2.one);
        trappedOverlay = panel.gameObject;
        trappedOverlayImage = AddImage(trappedOverlay, Color.black);
        trappedOverlay.transform.SetAsLastSibling();
        trappedTitle = AddText(panel, "Enkaz Başlığı", "ENKAZ ALTINDASIN", new Vector2(0.10f, 0.79f),
            new Vector2(0.90f, 0.91f), 34, new Color32(255, 206, 123, 255), TextAnchor.MiddleCenter);
        trappedQuestion = AddText(panel, "Enkaz Sorusu", "", new Vector2(0.12f, 0.66f),
            new Vector2(0.88f, 0.78f), 24, Color.white, TextAnchor.MiddleCenter);
        trappedChoiceButtons = new Button[3];
        float[] top = { 0.62f, 0.47f, 0.32f };
        for (int i = 0; i < trappedChoiceButtons.Length; i++)
        {
            int choiceIndex = i;
            trappedChoiceButtons[i] = AddButton(panel, "Enkaz Seçeneği " + (i + 1), "",
                new Vector2(0.16f, top[i] - 0.11f), new Vector2(0.84f, top[i]), true,
                () => owner.Scenario?.SelectTrappedAnswer(choiceIndex));
        }
        trappedFeedback = AddText(panel, "Enkaz Geri Bildirimi", "", new Vector2(0.12f, 0.11f),
            new Vector2(0.88f, 0.19f), 18, new Color32(174, 230, 218, 255), TextAnchor.MiddleCenter);
        trappedOverlay.SetActive(false);
    }


    private void BuildPausePage()
    {
        pausePage = MakePage("Duraklatma", new Color32(7, 15, 25, 238));

        AddText(pausePage.transform, "Başlık", "OYUN DURAKLATILDI",
            new Vector2(0.22f, 0.72f), new Vector2(0.78f, 0.86f),
            42, Color.white, TextAnchor.MiddleCenter);

        AddButton(pausePage.transform, "Devam", "Oyuna Devam Et",
            new Vector2(0.35f, 0.55f), new Vector2(0.65f, 0.64f),
            true, owner.ResumeGame);

        AddButton(pausePage.transform, "Ayarlar", "Ayarlar",
            new Vector2(0.35f, 0.44f), new Vector2(0.65f, 0.53f),
            false, ShowSettings);

        AddButton(pausePage.transform, "Yeniden Başlat", "Yeniden Başlat",
            new Vector2(0.35f, 0.33f), new Vector2(0.65f, 0.42f),
            false, owner.RestartToMenu);

        AddButton(pausePage.transform, "Menüye Geri Dön", "Menüye Geri Dön",
            new Vector2(0.35f, 0.22f), new Vector2(0.65f, 0.31f),
            false, owner.RestartToMenu);

        AddButton(pausePage.transform, "Oyundan Çık", "Oyundan Çık",
            new Vector2(0.35f, 0.11f), new Vector2(0.65f, 0.20f),
            false, owner.QuitGame);
    }

    private void BuildSettingsPage()
    {
        settingsPage = MakePage("Ayarlar", Color.black);

        RectTransform panel = MakeRect(settingsPage.transform, "Ayarlar Lacivert Panel",
            new Vector2(0.27f, 0.08f), new Vector2(0.73f, 0.92f));
        AddImage(panel.gameObject, new Color32(20, 37, 53, 255));

        AddText(panel, "Ayarlar Başlık", "AYARLAR",
            new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.91f),
            42, Color.white, TextAnchor.MiddleCenter);

        Text sensitivityLabel = AddText(panel, "Hassasiyet Etiketi",
            "HASSASİYET", new Vector2(0.10f, 0.62f), new Vector2(0.90f, 0.70f),
            22, Color.white, TextAnchor.MiddleCenter);

        Text volumeLabel = AddText(panel, "Ses Etiketi",
            "SES SEVİYESİ", new Vector2(0.10f, 0.42f), new Vector2(0.90f, 0.49f),
            22, Color.white, TextAnchor.MiddleCenter);

        PrototypePlayerController player = FindAnyObjectByType<PrototypePlayerController>();

        Slider sensitivitySlider = CreateSettingsSlider(
            panel, "Hassasiyet Kaydırıcısı",
            new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.59f),
            0.02f, 0.30f,
            player != null ? player.GetLookSensitivity() : 0.12f);

        sensitivitySlider.onValueChanged.AddListener(value =>
        {
            sensitivityLabel.text = "HASSASİYET: " + value.ToString("F2");
            PrototypePlayerController currentPlayer = FindAnyObjectByType<PrototypePlayerController>();
            currentPlayer?.SetLookSensitivity(value);
        });

        Slider volumeSlider = CreateSettingsSlider(
            panel, "Ses Kaydırıcısı",
            new Vector2(0.12f, 0.35f), new Vector2(0.88f, 0.40f),
            0f, 1f, PrototypeAudio.GetMasterVolume());

        volumeSlider.onValueChanged.AddListener(value =>
        {
            volumeLabel.text = "SES SEVİYESİ: " + Mathf.RoundToInt(value * 100f) + "%";
            PrototypeAudio.SetMasterVolume(value);
        });

        sensitivityLabel.text = "HASSASİYET: " + sensitivitySlider.value.ToString("F2");
        volumeLabel.text = "SES SEVİYESİ: " + Mathf.RoundToInt(volumeSlider.value * 100f) + "%";

        AddButton(panel, "Tuş Atamaları", "TUŞ ATAMALARI",
            new Vector2(0.22f, 0.21f), new Vector2(0.78f, 0.30f),
            false, ShowKeyBindingsPage);
        AddButton(panel, "Ayarlar Geri", "GERİ",
            new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.17f),
            false, ReturnFromSettings);
    }

    private void BuildKeyBindingsPage()
    {
        keyBindingsPage = MakePage("Tuş Atamaları", Color.black);
        RectTransform panel = MakeRect(keyBindingsPage.transform, "Tuş Atamaları Lacivert Panel",
            new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.92f));
        AddImage(panel.gameObject, new Color32(20, 37, 53, 255));
        AddText(panel, "Tuş Atamaları Başlık", "TUŞ ATAMALARI",
            new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.94f), 34, Color.white, TextAnchor.MiddleCenter);
        AddText(panel, "Tuş Atamaları Açıklama", "İşlemin yanındaki butona bas, ardından kullanmak istediğin tuşa bas.",
            new Vector2(0.08f, 0.73f), new Vector2(0.92f, 0.82f), 16,
            new Color32(177, 198, 213, 255), TextAnchor.MiddleCenter);

        PrototypeKeyBindings.Action[] actions =
        {
            PrototypeKeyBindings.Action.MoveForward, PrototypeKeyBindings.Action.MoveBackward,
            PrototypeKeyBindings.Action.MoveLeft, PrototypeKeyBindings.Action.MoveRight,
            PrototypeKeyBindings.Action.Run, PrototypeKeyBindings.Action.Crouch,
            PrototypeKeyBindings.Action.Interact
        };
        string[] names = { "İleri", "Geri", "Sola", "Sağa", "Koş", "Çömel", "Etkileşim" };
        for (int i = 0; i < actions.Length; i++)
        {
            float top = 0.70f - i * 0.072f;
            AddText(panel, names[i] + " Etiketi", names[i],
                new Vector2(0.12f, top - 0.045f), new Vector2(0.43f, top + 0.025f),
                18, Color.white, TextAnchor.MiddleLeft);
            rebindValueLabels[i] = AddText(panel, names[i] + " Mevcut Tuş",
                PrototypeKeyBindings.GetLabel(actions[i]),
                new Vector2(0.45f, top - 0.045f), new Vector2(0.65f, top + 0.025f),
                18, new Color32(112, 220, 204, 255), TextAnchor.MiddleCenter);
            PrototypeKeyBindings.Action capturedAction = actions[i];
            AddButton(panel, names[i] + " Değiştir", "DEĞİŞTİR",
                new Vector2(0.68f, top - 0.04f), new Vector2(0.88f, top + 0.025f),
                false, () => BeginKeyRebind(capturedAction));
        }

        rebindStatusText = AddText(panel, "Tuş Atama Durumu", "Bir tuş atamak için DEĞİŞTİR'e bas.",
            new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.18f), 15,
            new Color32(177, 198, 213, 255), TextAnchor.MiddleCenter);
        AddButton(panel, "Tuş Atamaları Geri", "AYARLARA DÖN",
            new Vector2(0.32f, 0.045f), new Vector2(0.68f, 0.12f),
            false, ReturnFromKeyBindings);
    }

    private void BeginKeyRebind(PrototypeKeyBindings.Action action)
    {
        waitingForKey = action;
        if (rebindStatusText != null)
            rebindStatusText.text = "Yeni tuşa bas... (ESC ile iptal)";
    }

    private void RefreshKeyBindingLabels()
    {
        PrototypeKeyBindings.Action[] actions =
        {
            PrototypeKeyBindings.Action.MoveForward, PrototypeKeyBindings.Action.MoveBackward,
            PrototypeKeyBindings.Action.MoveLeft, PrototypeKeyBindings.Action.MoveRight,
            PrototypeKeyBindings.Action.Run, PrototypeKeyBindings.Action.Crouch,
            PrototypeKeyBindings.Action.Interact
        };
        for (int i = 0; i < actions.Length; i++)
            if (rebindValueLabels[i] != null)
                rebindValueLabels[i].text = PrototypeKeyBindings.GetLabel(actions[i]);
    }

    private string GetMovementKeysLabel()
    {
        return PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.MoveForward) + " "
            + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.MoveLeft) + " "
            + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.MoveBackward) + " "
            + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.MoveRight);
    }

    private string GetShortControlsSummary()
    {
        return GetMovementKeysLabel() + " hareket  •  "
            + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " / Sol tık etkileşim\n"
            + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Run) + " koş  •  "
            + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Crouch) + " çömel  •  Esc duraklat";
    }

    private void RefreshControlsPageLabels()
    {
        if (moveForwardKeyLabel != null) moveForwardKeyLabel.text = GetMovementKeysLabel();
        if (runKeyLabel != null) runKeyLabel.text = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Run);
        if (crouchKeyLabel != null) crouchKeyLabel.text = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Crouch);
        if (interactKeyLabel != null) interactKeyLabel.text = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " / SOL TIK";
        if (tableHoldKeyLabel != null) tableHoldKeyLabel.text = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " / SOL TIK";
        if (mainMenuControlSummaryText != null) mainMenuControlSummaryText.text = GetShortControlsSummary();
    }

    private void ShowKeyBindingsPage()
    {
        waitingForKey = null;
        RefreshKeyBindingLabels();
        SetPages(keyBindingsPage);
        canvas.sortingOrder = settingsReturnToMainMenu ? 20 : 100;
        owner.SetPlayerControls(false);
    }

    private void ReturnFromKeyBindings()
    {
        waitingForKey = null;
        SetPages(settingsPage);
        canvas.sortingOrder = settingsReturnToMainMenu ? 20 : 100;
        owner.SetPlayerControls(false);
    }

    private Slider CreateSettingsSlider(
        Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax,
        float min, float max, float value)
    {
        RectTransform root = MakeRect(parent, name, anchorMin, anchorMax);
        Image background = AddImage(root.gameObject, new Color32(39, 59, 78, 255));

        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = Mathf.Clamp(value, min, max);
        slider.direction = Slider.Direction.LeftToRight;

        RectTransform fillArea = MakeRect(root, "Dolum Alanı",
            new Vector2(0f, 0.25f), new Vector2(1f, 0.75f),
            new Vector2(8f, 0f), new Vector2(-8f, 0f));

        RectTransform fill = MakeRect(fillArea, "Dolum",
            Vector2.zero, Vector2.one);
        Image fillImage = AddImage(fill.gameObject, new Color32(35, 145, 127, 255));

        RectTransform handleArea = MakeRect(root, "Tutamak Alanı",
            Vector2.zero, Vector2.one,
            new Vector2(8f, 0f), new Vector2(-8f, 0f));

        RectTransform handle = MakeRect(handleArea, "Tutamak",
            new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(-9f, 0f), new Vector2(9f, 0f));

        Image handleImage = AddImage(handle.gameObject, Color.white);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;

        return slider;
    }

    private void ShowSettings()
    {
        settingsReturnToMainMenu = false;
        SetPages(settingsPage);
        canvas.sortingOrder = 100;
        owner.SetPlayerControls(false);
    }

    private void ShowSettingsFromMainMenu()
    {
        settingsReturnToMainMenu = true;
        SetPages(settingsPage);
        canvas.sortingOrder = 20;
        owner.SetPlayerControls(false);
    }

    private void ReturnFromSettings()
    {
        if (settingsReturnToMainMenu)
            ShowMainPage();
        else
            ShowPause();
    }

    private void BuildResultPage()
    {
        resultPage = MakePage("Sonuç Ekranı", new Color32(7, 15, 25, 255));
        resultTitle = AddText(resultPage.transform, "Başlık", "Tatbikat tamamlandı",
            new Vector2(0.17f, 0.78f), new Vector2(0.83f, 0.90f), 42, Color.white, TextAnchor.MiddleCenter);
        resultScore = AddText(resultPage.transform, "Sonuç Puanı", "0 PUAN",
            new Vector2(0.30f, 0.65f), new Vector2(0.70f, 0.77f), 30, new Color32(255, 206, 123, 255), TextAnchor.MiddleCenter);
        resultReview = AddText(resultPage.transform, "Değerlendirme", "",
            new Vector2(0.20f, 0.35f), new Vector2(0.80f, 0.62f), 21, new Color32(198, 211, 224, 255), TextAnchor.MiddleCenter);
        AddButton(resultPage.transform, "Tekrar", "TEKRAR OYNA", new Vector2(0.37f, 0.18f), new Vector2(0.63f, 0.29f),
            true, owner.RestartToMenu);
        AddButton(resultPage.transform, "Menü", "ANA MENÜ", new Vector2(0.39f, 0.07f), new Vector2(0.61f, 0.16f),
            false, owner.RestartToMenu);
    }

    public void ShowMainPage()
    {
        SetPages(mainPage);
        GameManager.Instance?.ReturnToMenu();
        owner.SetPlayerControls(false);
    }

    private void ResetProgress()
    {
        ProvinceManager.Instance?.ResetCompletionProgress();
        provinceMapView?.RefreshProgress();
        if (resetProgressButton != null)
            resetProgressButton.GetComponentInChildren<Text>().text = "İLERLEMEYİ SIFIRLA";
    }

    private void ShowProvincePage()
    {
        SetPages(provincePage);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        GameManager.Instance?.StartProvinceSelection();
        owner.SetPlayerControls(false);
        provinceMapView.RefreshProgress();
        if (ProvinceManager.Instance != null && ProvinceManager.Instance.SelectedProvince != null)
            provinceMapView.FocusAndSelect(ProvinceManager.Instance.SelectedProvince.plateCode);
    }

    private void ShowIntroPage()
    {
        ProvinceInfo selected = ProvinceManager.Instance != null ? ProvinceManager.Instance.SelectedProvince : null;
        if (selected == null)
        {
            owner.ShowNotice("Önce Türkiye haritasından bir il seç.");
            return;
        }

        GameManager.DisasterType disaster = GameManager.Instance != null
            ? GameManager.Instance.SelectedDisaster : GameManager.DisasterType.Earthquake;
        bool flood = disaster == GameManager.DisasterType.Flood;
        bool landslide = disaster == GameManager.DisasterType.Landslide;
        bool wildfire = disaster == GameManager.DisasterType.Wildfire;
        bool storm = disaster == GameManager.DisasterType.Storm;
        bool tornado = disaster == GameManager.DisasterType.Tornado;
        bool avalanche = disaster == GameManager.DisasterType.Avalanche;
        introProvinceLabel.text = selected.name + "  •  PLAKA " + selected.PlateLabel + "  /  EĞİTİM TATBİKATI";
        introScenarioTitle.text = avalanche ? "Çığ: tehlikeli yamaçtan uzaklaş, kapalı güvenli alana geç"
            : tornado ? "Hortum: hazırlık yap, iç odada korun ve güvenle yardım et"
            : flood ? "Sel: evden yüksek ve güvenli alana"
            : landslide ? "Heyelan: yamaçtan yana doğru güvenli alana"
            : wildfire ? "Orman yangını: dumanı bildir, güvenli alana tahliye ol"
            : storm ? "Fırtına: dışarıdaki eşyaları sabitle, sağlam yapıda korun"
            : selected.trainingScenarioTitle;
        introScenarioInfo.text = avalanche
            ? "Levhaları görev olarak kullanma: yamaçtan uzak güvenli alanda taze kar çatlağını ve rüzgârın yığdığı kabarık kar tabakasını çevrede ara. Her bulguya yakından nişan alıp " + PrototypeKeyBindings.GetInteractOrMouseAccusative() + " 2,2 saniye basılı tutarak incele. Taze çatlaklar ve rüzgârla biriken kar, tabakaların kararsız olabileceğine işaret edebilir; yamaca çıkma ve bulguları kurcalama. İki ipucunu inceledikten sonra doğrudan dağ evine git, kapıyı aç ve içeri gir. Çığ hareket ederken içeride, pencerelerden ve dış duvarlardan uzakta kal. Olaydan sonra kar kütlesine veya yamaç altına yaklaşma; güvenli bir noktadan 112'ye konum ve olası kişileri bildir, kendi başına arama-kurtarma yapma ve ekiplerin talimatlarını bekle.\n\nBu, " + selected.name + " için afet farkındalık tatbikatıdır; il için tehlike tahmini veya resmî risk sınıflaması değildir."
            : tornado
            ? "Hortum uyarısı öncesinde ilk yardım setini ve acil çantayı pencerelerden uzak iç bölüme taşı; bahçe sandalyesi ve masasını eve al.\n\nHORTUM UYARISI – GÜVENLİ ALANA GEÇİN! Hortumun mahalle yolundan geçişini güvenli iç bölümde bekle; başını ve boynunu koru, resmî güvenli uyarısı gelene kadar çıkma.\n\nHortum sonrasında hasarlı yapılar ve kopmuş hatlar için güvenli mesafeden kontrol yap; 112'ye bilgi ver ve tehlikesiz biçimde yardım bekleyen kişiyi yönlendir.\n\nBu, il için tehlike tahmini değil; afet farkındalık tatbikatıdır."
            : flood
            ? "Sel uyarısını izle, değerli eşyaları ve ilaçları yukarı kaldır; su basma riski varsa elektriği güvenli biçimde kes.\nSu yükselirken araca binme veya akıntıya girme; evin üst katına ya da belirlenmiş yüksek alana çık.\nSu çekilmeden geri dönme; kirli suya ve elektrik hatlarına yaklaşma, resmî duyuruları takip et.\n\nBu, il için tehlike tahmini değil; afet farkındalık tatbikatıdır."
            : landslide
            ? "Yağış sonrası yamaçta yeni çatlak, su sızıntısı, eğilen ağaç/direk veya alışılmadık sesleri fark edersen bölgeden uzaklaş ve 112'ye bildir.\nHeyelan başlarsa akış hattına yaklaşma; mümkünse hareket yönüne dik biçimde yan tarafa ve daha güvenli yüksek zemine ilerle. Vadiye, dere yatağına ve heyelan alanına girme.\nTehlike geçince geri dönme; resmî ekiplerin ve duyuruların yönlendirmesini bekle.\n\nBu, il için tehlike tahmini değil; afet farkındalık tatbikatıdır."
            : wildfire
            ? "Dumanı veya alevi güvenli bir mesafeden fark edersen konumu 112'ye bildir. Yangına müdahale etmeye çalışma; yetkililerin tahliye uyarılarını izle ve güvenli güzergâhtan açık alana çık. Toplanma alanında kal, yangın bölgesine geri dönme.\n\nBu, il için tehlike tahmini değil; afet farkındalık tatbikatıdır."
            : storm
            ? "Fırtına öncesinde dışarıdaki hafif eşyaları sabitle ve panjurları kapat. Uyarı sırasında sağlam bir binanın içine gir; pencerelerden, ağaçlardan, direklerden ve kıyıdaki dalga sıçrama alanından uzak iç odada kal.\nFırtına geçince kopmuş elektrik hatlarına yaklaşma; güvenli bir yerden 112'ye konum ve tehlikeyi bildir.\n\nBu, il için tehlike tahmini değil; afet farkındalık tatbikatıdır."
            : "Rafı sabitle, ağır eşyayı aşağı al ve çıkış yolunu aç.\nSarsıntıda sağlam bir eşyanın yanında çök-kapan-tutun.\nSonrasında çevreni kontrol et; gaz kokusu varsa vanayı güvenliyse kapat, kapı ve pencereleri aç ve elektrik düğmelerine dokunmadan toplanma alanına iler.\n\n" + selected.trainingScenarioNote;
        SetPages(introPage);
        owner.SetPlayerControls(false);
    }

    private void HandleProvinceHover(int plateCode)
    {
        if (provinceHoverText == null)
            return;

        if (plateCode < 0)
        {
            provinceHoverText.text = "Deniz alanı • il sınırının içine tıkla.";
            RestoreProvinceSelectionInfo();
        }
        else if (plateCode == 0)
        {
            provinceHoverText.text = "Harita üzerinde bir il sınırının üzerine gel.";
            RestoreProvinceSelectionInfo();
        }
        else
        {
            ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.GetProvince(plateCode) : null;
            if (province == null)
            {
                provinceHoverText.text = string.Empty;
                return;
            }

            GameManager.DisasterType disaster = ProvinceManager.Instance.GetPrimaryDisasterForProvince(plateCode);
            bool flood = disaster == GameManager.DisasterType.Flood;
            bool landslide = disaster == GameManager.DisasterType.Landslide;
            bool wildfire = disaster == GameManager.DisasterType.Wildfire;
            bool storm = disaster == GameManager.DisasterType.Storm;
            bool avalanche = disaster == GameManager.DisasterType.Avalanche;
            provinceHoverText.text = "ÖNİZLEME • " + province.name + " / " + province.PlateLabel
                + " • AFET: " + (avalanche ? "ÇIĞ" : disaster == GameManager.DisasterType.Tornado ? "HORTUM" : flood ? "SEL" : landslide ? "HEYELAN" : wildfire ? "ORMAN YANGINI" : storm ? "FIRTINA" : "DEPREM");
            DisplayProvinceInfo(plateCode, false);
        }
    }

    private void HandleProvinceSelected(int plateCode)
    {
        if (plateCode <= 0)
        {
            RestoreProvinceSelectionInfo();
            return;
        }
        DisplayProvinceInfo(plateCode, true);
    }

    private void DisplayProvinceInfo(int plateCode, bool selected)
    {
        ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.GetProvince(plateCode) : null;
        if (province == null)
            return;

        GameManager.DisasterType disaster = ProvinceManager.Instance.GetPrimaryDisasterForProvince(plateCode);
        if (selected)
            GameManager.Instance?.SelectDisaster(disaster);
        bool flood = disaster == GameManager.DisasterType.Flood;
        bool landslide = disaster == GameManager.DisasterType.Landslide;
        bool wildfire = disaster == GameManager.DisasterType.Wildfire;
        bool storm = disaster == GameManager.DisasterType.Storm;
        bool tornado = disaster == GameManager.DisasterType.Tornado;
        bool avalanche = disaster == GameManager.DisasterType.Avalanche;
        provinceSelectedText.text = province.name + "  •  PLAKA " + province.PlateLabel;
        bool completed = ProvinceManager.Instance.IsScenarioCompleted(plateCode, disaster);
        provinceScenarioText.text = "Afet türü: " + (avalanche ? "Çığ" : tornado ? "Hortum" : flood ? "Sel" : landslide ? "Heyelan" : wildfire ? "Orman yangını" : storm ? "Fırtına" : "Deprem")
            + "\n" + (avalanche ? "Çığ: kar tehlikesi işaretlerini fark et, kapalı alana geç, 112'yi güvenli mesafeden ara"
                : tornado ? "Hortum: hazırlık yap, pencerelerden uzak iç bölüme sığın, hasarı bildir"
                : flood ? "Sel: güvenli tahliye"
                : landslide ? "Heyelan: işaretleri fark et, akış hattından dik yönde uzaklaş"
                : wildfire ? "Orman yangını: dumanı bildir, açık alana tahliye ol"
                : storm ? "Fırtına: eşyaları sabitle, iç odada korun ve tehlikeyi bildir"
                : province.trainingScenarioTitle)
            + (completed ? "\n\n✓ Bu afet türü tamamlandı — iller afet türüne özel renkle gösterilir; tekrar seçilebilir." : "\n\n" + (avalanche
                ? "Çığ farkındalık tatbikatı; il-senaryo eşleştirmesi eğitim amaçlıdır, resmî risk sınıflaması değildir."
                : tornado
                ? "Hortum farkındalık tatbikatı için Antalya eğitim ili; resmî risk sınıflaması değildir."
                : flood
                ? "Sel olaylarına göre seçilmiş eğitim ili."
                : landslide ? "Heyelan farkındalık tatbikatı için seçilmiş eğitim ili; resmî risk sınıflaması değildir."
                : wildfire ? "Orman yangını farkındalık tatbikatı için seçilmiş eğitim ili; resmî risk sınıflaması değildir."
                : storm ? "Fırtına farkındalık tatbikatı için seçilmiş eğitim ili; resmî risk sınıflaması değildir."
                : province.trainingScenarioNote));
        provinceContinueButton.interactable = selected;
    }

    private void RestoreProvinceSelectionInfo()
    {
        int selectedPlate = provinceMapView != null ? provinceMapView.SelectedPlate : 0;
        if (selectedPlate > 0)
        {
            DisplayProvinceInfo(selectedPlate, true);
            return;
        }

        provinceSelectedText.text = "Haritada bir il seç";
        provinceScenarioText.text = "İl seçtiğinde o il için belirlenen yaygın afet burada gösterilir. Gri iller tamamlandı; yeniden seçilebilir.";
        provinceContinueButton.interactable = false;
    }

    public void ShowHud()
    {
        SetPages(hudPage);
    }

    public void ShowPause()
    {
        SetPages(pausePage);

        pausePage.transform.SetAsLastSibling();
        canvas.sortingOrder = 100;

        owner.SetPlayerControls(false);
    }
    public void ShowResults(int score, string review, string title = "Tatbikat tamamlandı")
    {
        resultTitle.text = title;
        resultScore.text = "PUAN   " + score + " puan";
        resultReview.text = review;
        SetPages(resultPage);
        owner.SetPlayerControls(false);
    }

    public void RefreshHud(string phase, string tasks, string shelter, string valve, string windows, string exit, int score, float holdProgress, float preparationCountdown)
    {
        if (phaseText == null)
            return;
        phaseText.text = phase;
        string fullTasks;
        if (phase.StartsWith("DEPREM ÖNCESİ"))
            fullTasks = tasks;
        else if (phase.StartsWith("SEL") || phase.StartsWith("ORMAN YANGINI") || phase.StartsWith("FIRTINA") || phase.StartsWith("HORTUM") || phase.StartsWith("ÇIĞ")
            || (owner != null && owner.Scenario != null && owner.Scenario.IsAvalancheScenario))
            fullTasks = tasks;
        else if (phase.StartsWith("DEPREM ANI"))
        {
            PrototypeScenario scenario = owner != null ? owner.Scenario : null;
            bool crouchDone = scenario != null && scenario.CrouchConditionComplete;
            bool holdDone = scenario != null && scenario.TableHoldConditionComplete;
            bool holding = scenario != null && scenario.IsTableHoldActive;
            string crouch = (crouchDone ? "✓" : "○") + " Çökme: güvenli bölgede " + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Crouch) + " ile çök";
            string hold = holdDone
                ? "✓ Masaya tutunma: tamamlandı"
                : holding ? "◉ Masaya tutunma: sürüyor"
                : "○ Masaya tutunma: " + PrototypeKeyBindings.GetInteractOrMouseAction() + " başlat";
            string progress = holdProgress > 0f && !holdDone
                ? "\nGüvenli pozisyonu koru: " + Mathf.RoundToInt(holdProgress * 100f) + "%"
                : string.Empty;
            fullTasks = "ÇÖK-KAPAN-TUTUN\n" + crouch + "\n" + hold + progress
                + "\n\nÖnce ışıklı halkaya geç, sonra çök ve sarsıntı boyunca masaya tutun.";
        }
        else if (phase.StartsWith("ENKAZ ALTINDA"))
            fullTasks = "Enkaz altında güvenli davranış adımlarını tamamla.";
        else
            fullTasks = shelter + "\n" + valve + "\n" + windows + "\n" + exit;
        taskText.text = fullTasks;
        if (hudPanelRect != null)
        {
            // Long flood warnings/tasks must push the score row downward, not overlap it.
            float requiredPanelHeight = (taskText.preferredHeight + 24f) / 0.55f;
            hudPanelRect.sizeDelta = new Vector2(430f, Mathf.Clamp(requiredPanelHeight, 300f, 560f));
        }
        scoreText.text = "PUAN   " + score;
        PrototypeScenario currentScenario = owner != null ? owner.Scenario : null;
        if (preparationCountdown > 0.05f && currentScenario != null && !currentScenario.IsLandslideScenario)
        {
            string disasterName = currentScenario.IsAvalancheScenario ? "ÇIĞ "
                : currentScenario.IsTornadoScenario ? "HORTUM "
                : currentScenario.IsStormScenario ? "FIRTINA "
                : currentScenario.IsWildfireScenario ? "ORMAN YANGINI "
                : currentScenario.IsFloodScenario ? "SEL " : "DEPREM ";
            quakeStartHint.text = disasterName + Mathf.CeilToInt(preparationCountdown) + " SANİYE İÇİNDE BAŞLIYOR";
        }
        else
            quakeStartHint.text = string.Empty;
    }

    public void SetLandslideDirectionArrow(bool visible, Vector3 targetPosition)
    {
        if (landslideDirectionArrowRect != null)
            landslideDirectionArrowRect.gameObject.SetActive(false);
        Camera camera = Camera.main;
        if (camera == null) return;
        if (landslideWorldArrow == null)
            CreateLandslideWorldArrow(camera.transform);
        if (landslideWorldArrow.parent != camera.transform)
            landslideWorldArrow.SetParent(camera.transform, false);
        landslideWorldArrow.localPosition = new Vector3(0f, -0.43f, 1.35f);
        if (landslideWorldArrowRenderer != null)
            landslideWorldArrowRenderer.enabled = visible;
        if (!visible) return;

        // Use compass bearing on the ground plane. Camera pitch and the safe-zone
        // elevation must not make the direction indicator swing up or down.
        Vector3 toTarget = targetPosition - camera.transform.position;
        toTarget.y = 0f;
        Vector3 horizontalForward = camera.transform.forward;
        horizontalForward.y = 0f;
        Vector3 horizontalRight = camera.transform.right;
        horizontalRight.y = 0f;
        if (horizontalForward.sqrMagnitude > 0.0001f) horizontalForward.Normalize();
        if (horizontalRight.sqrMagnitude > 0.0001f) horizontalRight.Normalize();
        Vector2 projected = new Vector2(Vector3.Dot(toTarget, horizontalRight),
            Vector3.Dot(toTarget, horizontalForward));
        if (projected.sqrMagnitude < 0.0001f) projected = Vector2.up;
        float angle = Mathf.Atan2(projected.y, projected.x) * Mathf.Rad2Deg - 90f;
        landslideWorldArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void CreateLandslideWorldArrow(Transform cameraTransform)
    {
        GameObject arrow = new GameObject("3B Heyelan Güvenli Alan Oku");
        arrow.transform.SetParent(cameraTransform, false);
        Mesh mesh = new Mesh { name = "Kabartmalı Yön Oku" };
        Vector2[] outline =
        {
            new Vector2(-0.11f, -0.32f), new Vector2(0.11f, -0.32f),
            new Vector2(0.11f, 0.04f), new Vector2(0.29f, 0.04f),
            new Vector2(0f, 0.43f), new Vector2(-0.29f, 0.04f),
            new Vector2(-0.11f, 0.04f)
        };
        Vector3[] vertices = new Vector3[16];
        for (int i = 0; i < 7; i++)
        {
            vertices[i] = new Vector3(outline[i].x, outline[i].y, -0.035f);
            vertices[i + 8] = new Vector3(outline[i].x, outline[i].y, 0.035f);
        }
        vertices[7] = new Vector3(0f, 0.02f, -0.035f);
        vertices[15] = new Vector3(0f, 0.02f, 0.035f);
        int[] triangles = new int[7 * 3 * 2 + 7 * 6];
        int t = 0;
        for (int i = 0; i < 7; i++)
        {
            int next = (i + 1) % 7;
            triangles[t++] = 7; triangles[t++] = i; triangles[t++] = next;
            triangles[t++] = 15; triangles[t++] = next + 8; triangles[t++] = i + 8;
            triangles[t++] = i; triangles[t++] = i + 8; triangles[t++] = next + 8;
            triangles[t++] = i; triangles[t++] = next + 8; triangles[t++] = next;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        arrow.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer meshRenderer = arrow.AddComponent<MeshRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            Material material = new Material(shader);
            material.name = "Heyelan Oku - Fosforlu Turkuaz";
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color32(73, 255, 210, 255));
            else if (material.HasProperty("_Color")) material.SetColor("_Color", new Color32(73, 255, 210, 255));
            meshRenderer.sharedMaterial = material;
        }
        landslideWorldArrow = arrow.transform;
        landslideWorldArrowRenderer = meshRenderer;
    }

    public void UpdateTargetGuide(Camera camera, Vector3 targetPosition, bool unobstructed,
        string targetDisplayName, string actionName, float distance)
    {
        if (targetGuideRect == null || camera == null)
            return;

        Vector3 viewport = camera.WorldToViewportPoint(targetPosition);
        bool behind = viewport.z <= 0f;
        if (behind)
        {
            viewport.x = 1f - viewport.x;
            viewport.y = 1f - viewport.y;
        }

        bool onScreen = !behind && unobstructed && viewport.x >= 0.08f && viewport.x <= 0.92f
            && viewport.y >= 0.12f && viewport.y <= 0.82f;
        targetGuideRect.gameObject.SetActive(true);
        if (onScreen)
        {
            targetGuideRect.anchoredPosition = new Vector2((viewport.x - 0.5f) * 1920f, (viewport.y - 0.5f) * 1080f + 34f);
            targetGuideRect.sizeDelta = new Vector2(390f, 42f);
            targetGuideText.text = "◆ HEDEF  " + targetDisplayName + "  •  " + actionName + "  •  " + distance.ToString("0") + " m";
        }
        else
        {
            Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.up;
            direction.Normalize();
            float tx = Mathf.Abs(direction.x) > 0.001f ? 0.40f / Mathf.Abs(direction.x) : float.PositiveInfinity;
            float ty = Mathf.Abs(direction.y) > 0.001f ? 0.34f / Mathf.Abs(direction.y) : float.PositiveInfinity;
            Vector2 edge = new Vector2(0.5f, 0.5f) + direction * Mathf.Min(tx, ty);
            targetGuideRect.anchoredPosition = new Vector2((edge.x - 0.5f) * 1920f, (edge.y - 0.5f) * 1080f);
            targetGuideRect.sizeDelta = new Vector2(390f, 42f);
            targetGuideText.text = DirectionArrow(direction) + "  " + targetDisplayName + "  •  " + actionName + "  •  " + distance.ToString("0") + " m";
        }
    }

    public void HideTargetGuide()
    {
        if (targetGuideRect != null)
            targetGuideRect.gameObject.SetActive(false);
    }

    private string DirectionArrow(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        int index = Mathf.RoundToInt(angle / 45f);
        string[] arrows = { "→", "↗", "↑", "↖", "←", "↙", "↓", "↘" };
        index = (index + 8) % 8;
        return arrows[index];
    }

    public void SetPrompt(string prompt)
    {
        if (promptText != null)
            promptText.text = prompt;
    }

    public void SetNotice(string message)
    {
        if (noticeText != null)
            noticeText.text = message;
    }

    public void ShowBlackout()
    {
        trappedOverlay.SetActive(true);
        trappedOverlayImage.color = Color.black;
        trappedTitle.text = string.Empty;
        trappedQuestion.text = string.Empty;
        trappedFeedback.text = string.Empty;
        foreach (Button button in trappedChoiceButtons)
            button.gameObject.SetActive(false);
    }

    public void ShowTrappedQuestion(int step, string question, string[] choices, string feedback)
    {
        trappedOverlay.SetActive(true);
        trappedOverlayImage.color = Color.black;
        int totalSteps = owner != null && owner.Scenario != null ? owner.Scenario.TrappedQuestionCount : step;
        trappedTitle.text = "ENKAZ ALTINDASIN  •  ADIM " + step + "/" + totalSteps;
        trappedQuestion.text = question;
        trappedFeedback.text = feedback;
        for (int i = 0; i < trappedChoiceButtons.Length; i++)
        {
            Button button = trappedChoiceButtons[i];
            button.gameObject.SetActive(true);
            button.interactable = true;
            button.GetComponentInChildren<Text>().text = (i + 1) + "   " + choices[i];
        }
    }

    public void SetTrappedFeedback(string feedback)
    {
        if (trappedFeedback != null)
            trappedFeedback.text = feedback;
    }

    private GameObject MakePage(string name, Color color)
    {
        RectTransform rect = MakeRect(canvas.transform, name, Vector2.zero, Vector2.one);
        AddImage(rect.gameObject, color);
        return rect.gameObject;
    }

    private RectTransform MakeRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private RectTransform MakeRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        RectTransform rect = MakeRect(parent, name, anchorMin, anchorMax);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return rect;
    }

    private Image AddImage(GameObject go, Color color)
    {
        Image image = go.GetComponent<Image>();
        if (image == null)
            image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private Text AddText(Transform parent, string name, string value, Vector2 anchorMin, Vector2 anchorMax, int size, Color color, TextAnchor alignment)
    {
        RectTransform rect = MakeRect(parent, name, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(12, size - 4);
        text.resizeTextMaxSize = size;
        return text;
    }

    private Button AddButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, bool primary, Action action)
    {
        RectTransform rect = MakeRect(parent, name, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = primary ? new Color32(35, 145, 127, 255) : new Color32(39, 59, 78, 255);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(220, 255, 247, 255);
        colors.pressedColor = new Color32(174, 230, 218, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            PrototypeAudio.PlayUiSelect();
            action?.Invoke();
        });
        AddText(rect, "Metin", label, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f),
            18, Color.white, TextAnchor.MiddleCenter);
        return button;
    }

    private void SetPages(GameObject active)
    {
        mainPage.SetActive(active == mainPage);
        controlsPage.SetActive(active == controlsPage);
        provincePage.SetActive(active == provincePage);
        introPage.SetActive(active == introPage);
        hudPage.SetActive(active == hudPage);
        pausePage.SetActive(active == pausePage);
        settingsPage.SetActive(active == settingsPage);
        keyBindingsPage.SetActive(active == keyBindingsPage);
        resultPage.SetActive(active == resultPage);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}





