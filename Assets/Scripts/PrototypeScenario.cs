using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PrototypeScenario : MonoBehaviour
{
    public enum Phase { Preparation, Shaking, Landslide, Flooding, Wildfire, Storm, Tornado, Blackout, Trapped, Aftershock, Completed, Avalanche }
    private enum FloodDialogueMode { None, EmergencyCall, OfficialBulletin, WildfireCall, StormCall, TornadoCall, AvalancheCall }

    private const float QuakeDuration = 10f;
    private const float RequiredHoldDuration = 5f;
    private const float HoldZoneRadius = 0.72f;
    private const float CollapseChance = 0.5f;
    private const float BlackoutDuration = 2.5f;
    private const int RequiredBagItemCount = 6;
    private const float PreparationCountdownDuration = 5f;
    private const int TrappedQuestionPoints = 50;
    private const float FloodRiseDuration = 18f;
    private const float FloodRecessionDelay = 8f;
    private const float FloodRecessionDuration = 8f;
    private const float FloodDrowningDuration = 5f;
    private const float LandslideRunDuration = 18f;
    private const float AvalancheRunDuration = 18f;
    private const int AvalanchePreparationStageCount = 3;
    private const float AvalancheEvidenceHoldDuration = 2.2f;
    private const float AvalancheEvidenceDiscoveryRadius = 2.8f;
    private const float WildfireRunDuration = 24f;
    private const float WildfireSafeHoldDuration = 3f;
    private const float StormDuration = 18f;
    private const float StormGustInterval = 3.8f;

    private static readonly string[] TrappedQuestions =
    {
        "Yeni bir hareketle çevredeki toz havalandı. Yakınında kumaş var; solunumunu korurken hangi davranış birleşimi daha güvenlidir?",
        "Bacağın ağrıyor ve bir parçanın altında sıkışmış olabilir. Durumunu anlamaya çalışırken hangi yaklaşım en az ek risk yaratır?",
        "Arama kurtarma ekibinin sesini duyuyorsun ama seni henüz fark etmediler. Sesini duyurup enerjini korumak için ne yaparsın?",
        "Elinin yakınında metal bir boru var; çevresindeki küçük parçaların sabit olup olmadığından emin değilsin. Nasıl sinyal verirsin?",
        "Şebeke aralıklı geliyor ve telefonun pili düşük. Yardım çağrısı ile pil yönetimini nasıl önceliklendirirsin?",
        "Yakındaki küçük parçayı oynatınca yukarıdan toz ve kırıntılar döküldü. Yeni bir hareket yapmadan önce neye öncelik vermelisin?"
    };

    private static readonly string[][] TrappedChoices =
    {
        new[] { "Kumaşı ağzıma ve burnuma yerleştirir, tozu artırmamak için gereksiz hareket etmem.", "Kumaşı nemlendirmek için önce çevrede su ararım; bu sırada bulunduğum yerde kalırım.", "Daha rahat nefes almak için kumaşı yüzümden uzaklaştırıp tozun yatışmasını beklerim." },
        new[] { "Bacağın hareket edip etmediğini birkaç kez dener, sonra nasıl çıkaracağıma karar veririm.", "Bacağı zorlamadan mümkün olduğunca sabit tutar, sıkışmayı artıracak parçaları çekmem ve yardım sinyali veririm.", "Ağrı azalsın diye ağırlığımı diğer tarafa verip bacağımı enkazdan kurtarmaya çalışırım." },
        new[] { "Sesleri duyduğum sürece bağırmayı sürdürür, ekipler yaklaşana kadar sesimi kesmem.", "Sesin geldiği yöne doğru ilerleyip daha kolay fark edileceğim bir boşluk ararım.", "Önce sesleri dinler, uygun aralıklarla seslenip aralarda yeniden dinleyerek enerjimi korurum." },
        new[] { "Ekipler sesimi kaçırmasın diye boruya uzun süre ve aralıksız vururum.", "Borunun yerini değiştirmeden kısa aralıklarla vurur, her sinyalden sonra ekipleri dinlerim.", "Daha güçlü ses çıkarmak için yakındaki parçayı boruya vurmak üzere alıp çevredeki malzemeyi oynatırım." },
        new[] { "Önce konumumu ve acil durumumu 112'ye kısa ve net iletir, sonra ekranı kapatıp olası geri aramayı duyabileceğim biçimde telefonu açık tutarım.", "Sinyal biraz daha güçlenene kadar bekler, bu sırada bağlantı gelip gelmediğini sık sık kontrol ederim.", "Konumumu ilettikten sonra pil az olsa da mesajların ve aramaların durumunu görmek için ekranı açık bırakırım." },
        new[] { "Gevşek parçayı yavaşça çekip üstümdeki alanı genişletirim.", "Üzerime düşen tozu temizlemek için kısa süre hızla hareket eder, sonra dururum.", "Hareketi keser, gevşek parçayı zorlamaz; başımı koruyup toz yatışınca sesleri dinlerim." }
    };

    private static readonly int[] TrappedCorrectChoices = { 0, 1, 2, 1, 0, 2 };
    private static readonly string[] TrappedCorrectFeedback =
    {
        "Kumaş ağız ve burnu kapatmaya yardımcı olur; enkaz içinde su aramak ve gereksiz hareket tozu artırabilir.",
        "Sıkışan veya ağrıyan uzvu çekmek yaralanmayı ağırlaştırabilir ya da çevredeki parçaları oynatabilir. Zorlamadan yardım sinyali ver.",
        "Aralıklı seslenip aralarda dinlemek hem enerjini korur hem de ekiplerin sesini duymanı sağlar.",
        "Boruya yalnızca güvenle erişebiliyorsan yerini oynatmadan kısa aralıklarla vur; her sinyalden sonra dinle.",
        "Önce acil yardım ve konum bilgisini ilet; ardından ekranı kapatıp telefonu olası geri aramayı duyabileceğin biçimde açık tut.",
        "Toz ve kırıntı yeni bir hareketin parçaları oynatabileceğini gösterir. Dur, başını koru ve hareket etmeden sinyal ver."
    };
    private static readonly string[] TrappedWrongFeedback =
    {
        "Kumaşı kullanmak tozu solumayı azaltmaya yardımcı olur; enkaz içinde su aramak ve hareket etmek yeni toz kaldırabilir.",
        "Sıkışan bacağı sınamak veya çekmek yaralanmayı ve üstteki parçaların hareket etme riskini artırabilir.",
        "Sürekli bağırmak enerjiyi tüketir. Aralıklı seslen ve aralarda ekiplerin sesini dinle.",
        "Gevşek malzemeyi oynatmak çökme riskini artırabilir. Boruya ancak yerini değiştirmeden güvenle erişebiliyorsan kısa aralıklarla vur.",
        "Zayıf şebekede tekrar tekrar bağlantı kontrolü yapmak pil tüketir. Acil durum ve konumunu ilet; ardından ekranı kapatıp olası geri arama için telefonu açık tut.",
        "Toz ve kırıntı dökülmesi parçaların oynayabileceğini gösterir. Hareketi durdur, başını koru ve ekipleri dinle."
    };

    private readonly List<PrototypeInteractable> preparationTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> floodPreparationTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> floodAfterTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> landslidePreparationTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> landslideAfterTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> wildfirePreparationTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> stormPreparationTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> stormAfterTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> tornadoPreparationTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> tornadoAfterTasks = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> tornadoGardenItems = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> tornadoEmergencySupplies = new List<PrototypeInteractable>();
    private readonly List<PrototypeInteractable> avalancheEvidenceTasks = new List<PrototypeInteractable>();
    private readonly List<Rigidbody> looseObjects = new List<Rigidbody>();
    private readonly Dictionary<Rigidbody, PrototypeInteractable> furniture = new Dictionary<Rigidbody, PrototypeInteractable>();

    private PrototypeBootstrap bootstrap;
    private PrototypePlayerController player;
    private PrototypeInteractable disasterBag;
    private PrototypeInteractable heldBagItem;
    private PrototypeInteractable heldFloodItem;
    private Quaternion heldFloodItemRotation;
    private float heldFloodItemGroundingOffset;
    private Vector3 safeTablePosition;
    private float quakeTimer;
    private float holdTimer;
    private float preparationCountdownRemaining;
    private int lastFloodCountdownDisplayed = -1;
    private int baggedItemCount;
    private bool disasterBagOpen;
    private bool bagTaskSkipped;
    private bool preparationCountdownStarted;
    private bool safeActionComplete;
    private bool gasValveClosed;
    private bool windowsOpened;
    private bool exitDoorOpened;
    private bool exitHintShown;
    private bool collapseOccurred;
    private int trappedQuestionIndex;
    private int trappedCorrectAnswerCount;
    private bool floodScenario;
    private bool floodEvacuated;
    private Transform floodWater;
    private float floodTimer;
    private float floodWaterStartY;
    private float floodWaterEndY = 1.65f;
    private Vector3 floodSafeCenter = new Vector3(-7f, 2.8f, -2f);
    private int floodPreparationIndex;
    private int floodAfterIndex;
    private FloodDialogueMode floodDialogueMode;
    private int floodDialogueStep;
    private int avalancheCallStep;
    private PrototypeInteractable floodDialogueTarget;
    private bool floodAllClearAnnounced;
    private bool floodAllClearNoticeShown;
    private bool floodWaterContactNotified;
    private bool floodEvacuationScoreAwarded;
    private float floodDrowningTimer;
    private bool floodDrowningStarted;
    private bool landslideScenario;
    private bool landslideEvacuated;
    private bool landslideWrongDirectionWarned;
    private bool landslideCallActive;
    private PrototypeInteractable landslideCallTarget;
    private int landslideCallStep;
    private int landslideCallCorrectAnswers;
    private Vector3 landslideStartPosition;
    private float landslideTimer;
    private Vector3 landslideSafeCenter = new Vector3(-22f, 0f, 22f);
    private int landslidePreparationIndex;
    private bool avalancheScenario;
    private bool avalancheShelterAwarded;
    private bool avalancheOutsideWarningShown;
    private float avalancheTimer;
    private Vector3 avalancheSafeCenter = new Vector3(11f, 0f, 7f);
    private int avalanchePreparationIndex;
    private PrototypeInteractable avalancheEvidenceHoldTask;
    private float avalancheEvidenceHoldTimer;
    private PrototypeInteractable avalancheAfterTask;
    private PrototypeInteractable avalancheCabinDoor;
    private int wildfirePreparationIndex;
    private bool wildfireScenario;
    private bool wildfireEvacuated;
    private bool wildfireSafeBonusAwarded;
    private float wildfireTimer;
    private float wildfireSafeHoldTimer;
    private Vector3 wildfireSafeCenter = new Vector3(17f, 0f, 7f);
    private int wildfireCorrectChoice;
    private int wildfireShuffledStep = -1;
    private string[] wildfireShuffledOptions;
    private bool stormScenario;
    private bool stormSheltered;
    private bool stormWasSheltered;
    private bool stormShelterAwarded;
    private PrototypeInteractable stormDoor;
    private float stormTimer;
    private float stormGustTimer;
    private Vector3 stormShelterCenter = new Vector3(0f, 0f, 5f);
    private int stormPreparationIndex;
    private int stormCallCorrectChoice;
    private int stormShuffledStep = -1;
    private string[] stormShuffledOptions;
    private bool tornadoScenario;
    private Vector3 tornadoShelterCenter;
    private int tornadoPreparationIndex;
    private int tornadoAfterIndex;
    private bool tornadoHazardObserved;
    private float tornadoTimer;
    private float tornadoShelterHold;
    private bool tornadoSheltered;
    private bool tornadoShelterAwarded;
    private PrototypeInteractable tornadoGardenStorage;
    private PrototypeInteractable tornadoEmergencyBag;
    private PrototypeInteractable tornadoSafeRoomTask;
    private PrototypeInteractable tornadoSafeRoomDoor;
    private PrototypeInteractable tornadoFirstAidKit;
    private PrototypeInteractable tornadoHeldGardenItem;
    private bool tornadoEmergencyBagOpen;
    private int tornadoGardenStoredCount;
    private int tornadoSupplyPackedCount;
    private float tornadoSafeRoomPreparationHold;
    private bool tornadoResidentAssessed;
    private bool tornadoMedicalKitRetrieved;
    private bool tornadoDepartureStarted;
    private float tornadoDepartureTimer;
    private Vector3 tornadoHazardPosition = new Vector3(8f, 0f, 1f);
    private const float TornadoDuration = 12f;
    private const float TornadoDepartureDuration = 4.8f;
    private const float TornadoShelterRequired = 3f;
    private const float TornadoSafeRoomPreparationRequired = 3f;

    public Phase CurrentPhase { get; private set; } = Phase.Preparation;
    public bool IsShaking => CurrentPhase == Phase.Shaking;
    public bool IsFloodScenario => floodScenario;
    public bool IsLandslideScenario => landslideScenario;
    public bool IsAvalancheScenario => avalancheScenario;
    public bool IsWildfireScenario => wildfireScenario;
    public bool IsStormScenario => stormScenario;
    public bool IsTornadoScenario => tornadoScenario;
    public bool IsLandslideActive => landslideScenario && CurrentPhase == Phase.Landslide;
    public bool IsLandslideEvacuated => landslideEvacuated;
    public Vector3 LandslideSafePosition => landslideSafeCenter;
    public int LandslideSecondsRemaining => Mathf.CeilToInt(Mathf.Max(0f, LandslideRunDuration - landslideTimer));
    public bool IsFlooding => floodScenario && CurrentPhase == Phase.Flooding;
    public bool IsFloodEvacuated => floodEvacuated;
    public Vector3 FloodSafePosition => floodSafeCenter;
    public bool IsPlayerInFloodSafeZone => player != null && IsInFloodSafeZone(player.transform.position);
    public bool IsFloodDrowning => floodDrowningStarted;
    public int FloodDrowningSecondsRemaining => Mathf.CeilToInt(Mathf.Max(0f, FloodDrowningDuration - floodDrowningTimer));
    public bool IsPlayerInFloodWater => floodScenario
        && (CurrentPhase == Phase.Flooding || CurrentPhase == Phase.Aftershock)
        && floodWater != null && player != null
        && player.transform.position.y < floodWater.position.y + floodWater.localScale.y * 0.5f - 0.3f;
    public bool IsTrapped => CurrentPhase == Phase.Trapped;
    public int TrappedQuestionCount => TrappedQuestions.Length;
    public bool IsPostQuake => CurrentPhase == Phase.Aftershock;
    public bool IsDisasterBagOpen => disasterBagOpen;
    public bool HasFloodItemInHand => heldFloodItem != null;
    public bool IsTornadoEmergencyBagOpen => tornadoEmergencyBagOpen;
    public bool HasItemInHand => heldBagItem != null;
    public int BaggedItemCount => baggedItemCount;
    public bool IsBagTaskSkipped => bagTaskSkipped;
    public float PreparationCountdownRemaining => preparationCountdownStarted
        ? Mathf.Max(0f, preparationCountdownRemaining) : 0f;
    public int Score { get; private set; }
    public float HoldProgress => Mathf.Clamp01(holdTimer / RequiredHoldDuration);
    public Vector3 HoldZonePosition => safeTablePosition + new Vector3(-0.35f, 0f, -0.15f);
    public bool CrouchConditionComplete => safeActionComplete
        || (player != null && player.IsCrouched && player.IsInSafeZone(HoldZonePosition, HoldZoneRadius));
    public bool TableHoldConditionComplete => safeActionComplete;
    public bool IsTableHoldActive => player != null && player.IsHoldingTable;
    public bool HasTableProtectionAnimation => player != null && player.HasTableProtectionAnimation;

    public string HoldGuidanceMessage
    {
        get
        {
            if (player == null)
                return "Sağlam masanın önündeki ışıklı halkaya ilerle.";
            if (player.IsHoldingTable)
                return "Masaya tutunuyorsun. Sarsıntı boyunca pozisyonunu koru; bırakmak için E.";
            if (!player.IsInSafeZone(HoldZonePosition, HoldZoneRadius))
            {
                Vector3 offset = player.transform.position - safeTablePosition;
                offset.y = 0f;
                return offset.magnitude < 2.6f
                    ? "Masanın diğer tarafına geç. Yerdeki ışıklı halkaya gir."
                    : "Sağlam masanın önündeki ışıklı halkaya yaklaş.";
            }
            return "Yeşil alanın içindesin. " + PrototypeKeyBindings.GetInteractOrMouseAction() + " tutun; merkeze yerleşeceksin.";
        }
    }

    public PrototypeInteractable CurrentPreparationTarget
    {
        get
        {
            if (landslideScenario)
            {
                if (CurrentPhase == Phase.Preparation)
                    return landslidePreparationIndex < landslidePreparationTasks.Count
                        ? landslidePreparationTasks[landslidePreparationIndex] : null;
                if (CurrentPhase == Phase.Aftershock)
                    return landslideAfterTasks.Count > 0 ? landslideAfterTasks[0] : null;
                return null;
            }
            if (avalancheScenario)
            {
                if (CurrentPhase == Phase.Aftershock)
                    return avalancheAfterTask;
                if (CurrentPhase == Phase.Preparation && avalanchePreparationIndex < avalancheEvidenceTasks.Count)
                {
                    PrototypeInteractable evidence = avalancheEvidenceTasks[avalanchePreparationIndex];
                    if (evidence != null && IsPlayerNearAvalanchePoint(evidence.transform.position,
                        AvalancheEvidenceDiscoveryRadius))
                        return evidence;
                }
                if ((CurrentPhase == Phase.Preparation || CurrentPhase == Phase.Avalanche)
                    && avalancheCabinDoor != null
                    && IsPlayerNearAvalanchePoint(avalancheCabinDoor.transform.position, 4.5f))
                    return avalancheCabinDoor;
                return null;
            }
            if (wildfireScenario)
            {
                if (CurrentPhase == Phase.Preparation)
                    return wildfirePreparationIndex < wildfirePreparationTasks.Count
                        ? wildfirePreparationTasks[wildfirePreparationIndex] : null;
                return null;
            }
            if (stormScenario)
            {
                if (CurrentPhase == Phase.Preparation)
                    return stormPreparationIndex < stormPreparationTasks.Count
                        ? stormPreparationTasks[stormPreparationIndex] : null;
                if (CurrentPhase == Phase.Aftershock && stormPreparationIndex >= stormPreparationTasks.Count
                    && stormAfterTasks.Count > 0)
                    return stormAfterTasks[0];
                return null;
            }
            if (tornadoScenario)
            {
                if (CurrentPhase == Phase.Preparation)
                    return GetTornadoPreparationTarget();
                if (CurrentPhase == Phase.Aftershock)
                    return GetTornadoAftershockTarget();
                return null;
            }
            if (floodScenario)
            {
                if (CurrentPhase == Phase.Preparation)
                    return floodPreparationIndex < floodPreparationTasks.Count
                        ? floodPreparationTasks[floodPreparationIndex] : null;
                if (CurrentPhase == Phase.Aftershock)
                    return floodAfterIndex < floodAfterTasks.Count
                        ? floodAfterTasks[floodAfterIndex] : null;
                return null;
            }

            if (CurrentPhase != Phase.Preparation)
                return null;
            for (int i = 0; i < preparationTasks.Count; i++)
            {
                if (preparationTasks[i] != null && !preparationTasks[i].IsComplete
                    && !(preparationTasks[i].Action == PrototypeAction.PrepareDisasterBag && bagTaskSkipped))
                    return preparationTasks[i];
            }
            return null;
        }
    }

    public void Initialize(PrototypeBootstrap owner, PrototypePlayerController playerController, Vector3 refugePosition)
    {
        bootstrap = owner;
        player = playerController;
        safeTablePosition = refugePosition;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureFlood(Transform water, Vector3 safeCenter)
    {
        floodScenario = true;
        floodWater = water;
        floodWaterStartY = water != null ? water.position.y : 0f;
        if (water != null)
        {
            Transform visualSurface = water.Find("Yükselen Sel Suyu Görsel Yüzeyi");
            if (visualSurface != null)
            {
                Vector3 visualPosition = visualSurface.localPosition;
                visualPosition.y = -3.2f;
                visualSurface.localPosition = visualPosition;
                visualSurface.gameObject.SetActive(false);
            }
        }
        floodSafeCenter = safeCenter;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureLandslide(Vector3 safeCenter)
    {
        landslideScenario = true;
        landslideSafeCenter = safeCenter;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureAvalanche(Vector3 safeCenter)
    {
        avalancheScenario = true;
        avalancheSafeCenter = safeCenter;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureWildfire(Vector3 safeCenter)
    {
        wildfireScenario = true;
        wildfireSafeCenter = safeCenter;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureStorm(Vector3 shelterCenter)
    {
        stormScenario = true;
        stormShelterCenter = shelterCenter;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureTornado(Vector3 shelterCenter)
    {
        tornadoScenario = true;
        tornadoShelterCenter = shelterCenter;
        CurrentPhase = Phase.Preparation;
    }

    public void ConfigureTornadoHazard(Vector3 hazardPosition)
    {
        tornadoHazardPosition = hazardPosition;
    }

    public void ConfigureTornadoTaskStations(PrototypeInteractable gardenStorage,
        PrototypeInteractable emergencyBag, PrototypeInteractable safeRoom,
        PrototypeInteractable safeRoomDoor,
        PrototypeInteractable firstAidKit)
    {
        tornadoGardenStorage = gardenStorage;
        tornadoEmergencyBag = emergencyBag;
        tornadoSafeRoomTask = safeRoom;
        tornadoSafeRoomDoor = safeRoomDoor;
        tornadoFirstAidKit = firstAidKit;
        tornadoGardenStorage?.PreserveAuthoredColors();
        tornadoEmergencyBag?.PreserveAuthoredColors();
        tornadoSafeRoomTask?.PreserveAuthoredColors();
        tornadoSafeRoomDoor?.PreserveAuthoredColors();
        tornadoFirstAidKit?.PreserveAuthoredColors();
        tornadoGardenStorage?.SetActionName("Bahçedeki 3 eşyayı güvene al (0/3)");
        tornadoEmergencyBag?.SetActionName("Acil durum çantasını hazırla (0/3)");
    }

    public void AddTornadoGardenItem(PrototypeInteractable item)
    {
        item?.PreserveAuthoredColors();
        if (item != null && !tornadoGardenItems.Contains(item))
            tornadoGardenItems.Add(item);
    }

    public void AddTornadoEmergencySupply(PrototypeInteractable item)
    {
        item?.PreserveAuthoredColors();
        if (item != null && !tornadoEmergencySupplies.Contains(item))
            tornadoEmergencySupplies.Add(item);
    }

    private PrototypeInteractable GetTornadoPreparationTarget()
    {
        if (tornadoPreparationIndex >= tornadoPreparationTasks.Count)
            return null;

        if (tornadoPreparationIndex == 0)
            return tornadoHeldGardenItem != null ? tornadoGardenStorage : GetFirstIncomplete(tornadoGardenItems);

        if (tornadoPreparationIndex == 1)
        {
            if (heldBagItem != null)
                return tornadoEmergencyBag;
            if (!tornadoEmergencyBagOpen)
                return tornadoEmergencyBag;
            PrototypeInteractable supply = GetFirstIncomplete(tornadoEmergencySupplies);
            return supply != null ? supply : tornadoEmergencyBag;
        }

        if (tornadoPreparationIndex == 2)
        {
            if (!IsPlayerInTornadoShelter())
                return tornadoSafeRoomDoor;
            if (tornadoSafeRoomDoor != null && tornadoSafeRoomDoor.IsTornadoDoorOpen)
                return tornadoSafeRoomDoor;
            return tornadoSafeRoomTask;
        }

        return null;
    }

    private PrototypeInteractable GetTornadoAftershockTarget()
    {
        if (tornadoAfterIndex >= tornadoAfterTasks.Count)
            return null;
        if (tornadoAfterIndex == 0 && tornadoHazardObserved && tornadoAfterTasks.Count > 1)
            return tornadoAfterTasks[1];
        if (tornadoAfterIndex < 2)
            return tornadoAfterTasks[tornadoAfterIndex];
        if (!tornadoResidentAssessed)
            return tornadoAfterTasks[2];
        if (heldBagItem == tornadoFirstAidKit)
            return tornadoAfterTasks[2];
        if (!tornadoMedicalKitRetrieved)
            return tornadoEmergencyBagOpen ? tornadoFirstAidKit : tornadoEmergencyBag;
        return tornadoAfterTasks[2];
    }

    private static PrototypeInteractable GetFirstIncomplete(List<PrototypeInteractable> targets)
    {
        for (int i = 0; i < targets.Count; i++)
            if (targets[i] != null && !targets[i].IsComplete)
                return targets[i];
        return null;
    }

    public string GetTornadoInteractionPrompt(PrototypeInteractable target)
    {
        if (!tornadoScenario || target == null)
            return null;
        if (target.Action == PrototypeAction.ToggleTornadoDoor)
            return "Kapı  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " " + target.ActionName;
        if (target == CurrentPreparationTarget)
        {
            if (target == tornadoEmergencyBag)
            {
                if (CurrentPhase == Phase.Preparation && heldBagItem != null)
                    return "Taşınıyor: " + heldBagItem.TargetDisplayName
                        + "  •  Ön cebe veya iç tabana nişan al, " + PrototypeKeyBindings.GetInteractBracketLabel() + " ile yerleştir";
                if (CurrentPhase == Phase.Preparation && tornadoEmergencyBagOpen
                    && tornadoSupplyPackedCount >= tornadoEmergencySupplies.Count)
                    return "Acil durum çantası  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Kapat ve hazırla";
                if (CurrentPhase == Phase.Aftershock && tornadoEmergencyBagOpen)
                    return "Acil durum çantası  •  İlk yardım setini al";
                return "Acil durum çantası  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " "
                    + (tornadoEmergencyBagOpen ? "Açık" : "Aç");
            }
            if (target.Action == PrototypeAction.CollectBagItem)
                return heldBagItem != null
                    ? "Taşınıyor: " + heldBagItem.TargetDisplayName + "  •  Çantaya dönüp " + PrototypeKeyBindings.GetInteractBracketLabel() + " ile yerleştir"
                    : target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Al";
            if (target == tornadoSafeRoomTask)
                return "Penceresiz güvenli oda  •  İçeride kal ve kapıyı kapat";
            if (tornadoGardenItems.Contains(target))
                return target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Taşımak için al";
            if (target == tornadoGardenStorage)
                return "Alt raf  •  Boş bölüme nişan al, " + PrototypeKeyBindings.GetInteractBracketLabel() + " Eşyayı bırak";
            if (CurrentPhase == Phase.Aftershock && target.Action == PrototypeAction.AssistTornadoResident)
                return tornadoResidentAssessed
                    ? heldBagItem == tornadoFirstAidKit
                        ? "Yaralı komşu  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " İlk yardımı uygula"
                        : "Yaralı komşu  •  İlk yardım setini getir"
                    : "Yaralı komşu  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Durumunu kontrol et";
            return target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " " + target.ActionName;
        }
        return null;
    }

    public void AddTornadoPreparationTask(PrototypeInteractable task)
    {
        task?.PreserveAuthoredColors();
        if (task != null && !tornadoPreparationTasks.Contains(task)) tornadoPreparationTasks.Add(task);
    }

    public void AddTornadoAfterTask(PrototypeInteractable task)
    {
        task?.PreserveAuthoredColors();
        if (task != null && !tornadoAfterTasks.Contains(task)) tornadoAfterTasks.Add(task);
    }

    public void ConfigureStormDoor(PrototypeInteractable door)
    {
        stormDoor = door;
    }

    public void AddStormPreparationTask(PrototypeInteractable task)
    {
        if (task != null && !stormPreparationTasks.Contains(task))
            stormPreparationTasks.Add(task);
    }

    public void SetStormAfterTask(PrototypeInteractable task)
    {
        if (task != null && !stormAfterTasks.Contains(task))
            stormAfterTasks.Add(task);
    }

    public void AddWildfirePreparationTask(PrototypeInteractable task)
    {
        if (task != null && !wildfirePreparationTasks.Contains(task))
            wildfirePreparationTasks.Add(task);
    }

    public void AddLandslidePreparationTask(PrototypeInteractable task)
    {
        if (task != null && !landslidePreparationTasks.Contains(task))
            landslidePreparationTasks.Add(task);
    }

    public void SetAvalancheAfterTask(PrototypeInteractable task)
    {
        avalancheAfterTask = task;
    }

    public void SetAvalancheCabinDoor(PrototypeInteractable task)
    {
        avalancheCabinDoor = task;
    }

    public void AddAvalancheEvidenceTask(PrototypeInteractable task)
    {
        if (task != null && !avalancheEvidenceTasks.Contains(task))
            avalancheEvidenceTasks.Add(task);
    }

    public void ClearAvalancheEvidenceTasks()
    {
        avalancheEvidenceTasks.Clear();
        avalanchePreparationIndex = 0;
        avalancheEvidenceHoldTask = null;
        avalancheEvidenceHoldTimer = 0f;
    }

    public void SetLandslideAfterTask(PrototypeInteractable task)
    {
        if (task != null && !landslideAfterTasks.Contains(task))
            landslideAfterTasks.Add(task);
    }

    public void AddFloodPreparationTask(PrototypeInteractable task)
    {
        if (task != null && !floodPreparationTasks.Contains(task))
            floodPreparationTasks.Add(task);
    }

    public void AddFloodAfterTask(PrototypeInteractable task)
    {
        if (task != null && !floodAfterTasks.Contains(task))
            floodAfterTasks.Add(task);
    }

    public void AddPreparationTask(PrototypeInteractable task)
    {
        if (task != null && !preparationTasks.Contains(task))
            preparationTasks.Add(task);
    }

    public void SetDisasterBag(PrototypeInteractable bag)
    {
        disasterBag = bag;
    }

    public void RegisterLooseObject(Rigidbody body)
    {
        if (body == null)
            return;

        if (!looseObjects.Contains(body))
            looseObjects.Add(body);
        if (body.GetComponent<PrototypeImpactAudio>() == null)
            body.gameObject.AddComponent<PrototypeImpactAudio>();
    }

    public void RegisterFurniture(Rigidbody body, PrototypeInteractable anchorTask)
    {
        if (body != null && anchorTask != null)
        {
            furniture[body] = anchorTask;
            if (body.GetComponent<PrototypeImpactAudio>() == null)
                body.gameObject.AddComponent<PrototypeImpactAudio>();
        }
    }

    public void TryInteract(PrototypeInteractable target)
    {
        if (CurrentPhase == Phase.Completed || IsShaking)
            return;

        if (landslideScenario)
        {
            TryInteractLandslide(target);
            return;
        }

        if (avalancheScenario)
        {
            TryInteractAvalanche(target);
            return;
        }

        if (wildfireScenario)
        {
            TryInteractWildfire(target);
            return;
        }

        if (stormScenario)
        {
            TryInteractStorm(target);
            return;
        }
        if (tornadoScenario)
        {
            TryInteractTornado(target);
            return;
        }

        if (floodScenario)
        {
            TryInteractFlood(target);
            return;
        }

        if (target == null)
        {
            PrototypeInteractable active = CurrentPreparationTarget;
            bootstrap.ShowNotice(active != null
                ? "Burada görev hedefi yok. Aktif hedef işaretini izle: " + active.ActionName + "."
                : "Bu noktada etkileşimli bir görev hedefi yok.");
            return;
        }

        if (target.IsComplete)
        {
            bootstrap.ShowNotice("Bu görev tamamlandı. Sıradaki hedefi görev işaretinden bul.");
            return;
        }

        if (target.Action == PrototypeAction.PrepareDisasterBag)
        {
            InteractWithDisasterBag(target);
            return;
        }

        if (target.Action == PrototypeAction.CollectBagItem)
        {
            InteractWithBagItem(target);
            return;
        }

        if (target.Action == PrototypeAction.ShutGasValve)
        {
            if (!IsPostQuake)
            {
                bootstrap.ShowNotice("Bu adım deprem sonrasında uygulanır.");
                return;
            }

            target.CompleteAction();
            gasValveClosed = true;
            PrototypeAudio.PlayGasValve();
            Score += 100;
            bootstrap.ShowNotice("Gaz vanası kapatıldı. Kapı ve pencereleri aç; elektrik düğmelerine dokunmadan binayı terk et.");
            RefreshHud();
            return;
        }

        if (target.Action == PrototypeAction.OpenWindows)
        {
            if (!IsPostQuake)
            {
                bootstrap.ShowNotice("Pencereyi sarsıntı durduktan sonra aç.");
                return;
            }

            target.CompleteAction();
            bootstrap.LoadEarthquakeOutdoorEnvironmentOnFirstReveal();
            windowsOpened = true;
            PrototypeAudio.PlayWindowSlide();
            Score += 100;
            bootstrap.ShowNotice("Pencere açıldı. Elektrik düğmelerine dokunmadan binayı terk et.");
            RefreshHud();
            return;
        }

        if (target.Action == PrototypeAction.OpenExitDoor)
        {
            if (!IsPostQuake)
            {
                bootstrap.ShowNotice("Kapı deprem öncesinde ve sarsıntı sırasında açılmaz. Deprem bittikten sonra yeniden dene.");
                return;
            }

            target.OpenExitDoor();
            exitDoorOpened = true;
            bootstrap.LoadEarthquakeOutdoorEnvironmentOnFirstReveal();
            PrototypeAudio.PlayDoorOpen();
            bootstrap.ShowNotice("Kapı açıldı. Gaz ve pencere görevlerini tamamlayıp toplanma alanına ilerle.");
            RefreshHud();
            return;
        }

        if (CurrentPhase != Phase.Preparation)
        {
            bootstrap.ShowNotice("Bu nesne şu anki deprem sonrası görevin hedefi değil.");
            return;
        }

        if (!preparationTasks.Contains(target))
        {
            bootstrap.ShowNotice("Bu nesne hazırlık görevlerinden biri değil. Aktif hedef işaretini izle.");
            return;
        }

        PrototypeInteractable currentTarget = CurrentPreparationTarget;
        if (target != currentTarget)
        {
            bootstrap.ShowNotice(currentTarget != null
                ? "Önce aktif görevi tamamla: " + currentTarget.ActionName + "."
                : "Hazırlık görevleri tamamlandı.");
            return;
        }

        target.CompleteAction();
        PrototypeAudio.PlayFurnitureSound(target.Action);
        PrototypeAudio.PlayTaskComplete();
        switch (target.Action)
        {
            case PrototypeAction.SecureFurniture:
                Score += 100;
                bootstrap.ShowNotice("Rafı sabitledin. Büyük mobilyaları duvara veya zemine uygun biçimde sabitle. +100 puan.");
                break;
            case PrototypeAction.LowerHeavyItem:
                Score += 100;
                bootstrap.ShowNotice("Ağır eşyayı aşağı aldın. Ağır nesneleri alt raflarda tut. +100 puan.");
                break;
            case PrototypeAction.ClearExit:
                Score += 100;
                bootstrap.ShowNotice("Çıkış yolu açıldı. Geçişleri eşya ile kapatma. +100 puan.");
                break;
        }

        RefreshHud();
        if (PreparationComplete())
            StartPreparationCountdown();
    }

    private void TryInteractLandslide(PrototypeInteractable target)
    {
        PrototypeInteractable expected = CurrentPreparationTarget;
        if (target == null || target != expected)
        {
            bootstrap.ShowNotice(expected != null
                ? "Önce aktif heyelan görevini tamamla: " + expected.ActionName + "."
                : IsLandslideActive
                    ? "Heyelan akış hattında! Yeşil işaretli yan güzergâhtan hızla uzaklaş."
                    : "Bu hedef şu an aktif değil.");
            return;
        }

        if (CurrentPhase == Phase.Preparation)
        {
            target.CompleteAction();
            landslidePreparationIndex++;
            Score += 60;
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice("Sahadaki heyelan belirtisini doğru fark ettin ve bildirdin. +60 puan.");
            if (landslidePreparationIndex >= landslidePreparationTasks.Count)
                StartPreparationCountdown();
        }
        else if (CurrentPhase == Phase.Aftershock)
        {
            if (!IsPlayerInLandslideSafeZone())
            {
                bootstrap.ShowNotice("112'yi aramadan önce güvenli çayırın içinde kal.");
                return;
            }
            BeginLandslideEmergencyCall(target);
        }
        RefreshHud();
    }

    private void TryInteractAvalanche(PrototypeInteractable target)
    {
        PrototypeInteractable expected = CurrentPreparationTarget;
        if (target != null && target == avalancheCabinDoor && CurrentPhase != Phase.Completed)
        {
            bool opened = target.ToggleAvalancheDoor();
            PrototypeAudio.PlayDoorOpen();
            bootstrap.ShowNotice(opened
                ? "Dağ evi kapısını açtın. İçeri girip güvenli alanın içinde kal."
                : "Dağ evi kapısını kapattın.");
            RefreshHud();
            return;
        }

        if (CurrentPhase == Phase.Preparation)
        {
            bootstrap.ShowNotice(expected != null
                ? "Tek tıklama görevi bitirmez. İpucuna nişan al, " + PrototypeKeyBindings.GetInteractOrMouseAccusative() + " en az 2,2 saniye basılı tut ve inceleme boyunca nişanı üzerinde tut."
                : "Levhalar görev değildir. Taze çatlak izini ve rüzgârın yığdığı kabarık kar tabakasını çevrede ara; bulgulara yaklaşıp incele.");
            RefreshHud();
            return;
        }

        if (target == null || target != expected)
        {
            bootstrap.ShowNotice(expected != null
                ? "Önce aktif çığ güvenliği hedefini tamamla: " + expected.ActionName + "."
                : CurrentPhase == Phase.Avalanche
                    ? "Çığ hareket ediyor. Dağ evinin içine gir ve dış duvarlardan uzakta kal."
                    : "Bu hedef şu an aktif değil.");
            return;
        }

        if (CurrentPhase == Phase.Aftershock)
        {
            if (!IsPlayerInAvalancheShelter())
            {
                bootstrap.ShowNotice("112'yi aramadan önce dağ evinin içindeki güvenli alana dön; kar kütlesine yaklaşma.");
                return;
            }
            BeginAvalancheEmergencyCall(target);
        }
        RefreshHud();
    }

    private void BeginAvalancheEmergencyCall(PrototypeInteractable target)
    {
        if (floodDialogueMode != FloodDialogueMode.None)
            return;

        floodDialogueTarget = target;
        floodDialogueMode = FloodDialogueMode.AvalancheCall;
        avalancheCallStep = 0;
        target.SetFloodPhoneRaised(true);
        bootstrap.SetPlayerControls(false);
        PrototypeAudio.PlayPhoneRing();
        string province = ProvinceManager.Instance != null && ProvinceManager.Instance.SelectedProvince != null
            ? ProvinceManager.Instance.SelectedProvince.name : "Erzurum";
        StartCoroutine(ConnectAvalancheEmergencyCall(target, province));
    }

    private IEnumerator ConnectAvalancheEmergencyCall(PrototypeInteractable target, string province)
    {
        yield return new WaitForSecondsRealtime(1.1f);
        if (floodDialogueMode != FloodDialogueMode.AvalancheCall || floodDialogueTarget != target)
            yield break;

        PrototypeAudio.PlayPhoneConnect();
        bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
            "Operatör: " + province + " ilinde dağ evi yakınındaki çığdan söz ediyorsunuz. Tam olarak hangi noktadasınız ve etkilenmiş kişi sayısını biliyor musunuz?",
            new[]
            {
                province + " ilindeyim; dağ evinin yakınındaki yol kenarındaki çığ akışını bildiriyorum. Kaç kişinin etkilendiğini bilmiyorum; güvenli noktadayım ve ekiplerin talimatını bekliyorum.",
                province + " ilindeyim; dağ evi yakınında çığ oldu. Şu an görünür yaralı yok, bu yüzden başka kişilerin etkilenmediğini varsayıyorum.",
                province + " ilindeyim; dağ evi yakınındaki çığı bildiriyorum. Kişi sayısını netleştirmek için güvenli olduğum kapalı alandan çıkıp yamaçtan kontrol edeceğim."
            }, "Konumu ve olası kişileri güvenli noktadan bildir; çığ alanına kendin girme.");
    }

    private void SelectAvalancheCallChoice(int choiceIndex)
    {
        if (floodDialogueMode != FloodDialogueMode.AvalancheCall || floodDialogueTarget == null
            || choiceIndex < 0 || choiceIndex > 2)
            return;

        bool correct = choiceIndex == 0;
        if (!correct)
        {
            Score = Mathf.Max(0, Score - 40);
            PrototypeAudio.PlayAnswerWrong();
        }
        else
        {
            PrototypeAudio.PlayAnswerCorrect();
            Score += 60;
        }

        if (avalancheCallStep == 0)
        {
            avalancheCallStep = 1;
            bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
                "Operatör: Görüşme sonrasında ne yapacaksınız?",
                new[]
                {
                    "Dağ evinde kalacağım; yeni bilgi edinmek için dışarı çıkmadan bildiklerimi aktarır, ekiplerin yönlendirmesini beklerim.",
                    "Çığ durmuş görünüyorsa kısa süreliğine kapıdan çıkıp karın ulaştığı sınırı kontrol eder, sonra içeri dönerim.",
                    "Yakındaki kişilerin sesini duyarsam konumlarını ekiplere bildiririm; ulaşamıyorsam karı yalnızca yüzeyden açmaya çalışırım."
                }, correct
                    ? "Doğru. Güvenli alanda kalıp konumu ve bildiğin bilgileri paylaş; çığ bölgesine girme. +60 puan."
                    : "Yanlış yanıt: -40 puan. Çığ alanına yaklaşma; sıradaki soruya geç.");
            return;
        }

        PrototypeInteractable completedTarget = floodDialogueTarget;
        completedTarget.SetFloodPhoneRaised(false);
        completedTarget.CompleteAction();
        floodDialogueMode = FloodDialogueMode.None;
        floodDialogueTarget = null;
        bootstrap.HideFloodDialogue();
        bootstrap.SetPlayerControls(true);
        PrototypeAudio.PlayTaskComplete();
        if (correct)
            bootstrap.ShowNotice("112'ye güvenli mesafeden haber verdin. Çığ alanına girme; ekiplerin talimatlarını bekle.");
        else
            bootstrap.ShowNotice("112 görüşmesi tamamlandı. Yanlış yanıt için puan düşürüldü; çığ alanına yaklaşma.");
        FinishScenario();
    }

    private void TryInteractWildfire(PrototypeInteractable target)
    {
        PrototypeInteractable expected = CurrentPreparationTarget;
        if (CurrentPhase != Phase.Preparation || target == null || target != expected)
        {
            bootstrap.ShowNotice(expected != null
                ? "Aktif hedefe yaklaş: " + expected.ActionName + "."
                : CurrentPhase == Phase.Wildfire
                    ? "Duman ve alevlerden uzaklaş; açık alandaki yeşil tahliye fenerine ilerle."
                    : "Güvenli alanda kal ve tatbikat yönergelerini izle.");
            return;
        }

        if (target.Action != PrototypeAction.CallForWildfireHelp)
        {
            bootstrap.ShowNotice("Bu, yangın ihbarı için kullanılacak cihaz değil.");
            return;
        }

        BeginWildfireEmergencyCall(target);
    }

    private void TryInteractStorm(PrototypeInteractable target)
    {
        if (target != null && target.Action == PrototypeAction.ToggleStormDoor
            && (CurrentPhase == Phase.Preparation || CurrentPhase == Phase.Storm || CurrentPhase == Phase.Aftershock))
        {
            bool isOpen = target.ToggleStormDoor();
            PrototypeAudio.PlayDoorOpen();
            bool stormActive = CurrentPhase == Phase.Storm;
            PrototypeAudio.SetStormRain(stormActive, isOpen);
            bootstrap.SetStormDoorExposureVisual(stormActive && isOpen);
            bootstrap.ShowNotice(isOpen
                ? stormActive
                    ? "Kapı açık kaldı: rüzgâr içeri vuruyor ve yağmur suyu zeminde ilerliyor. Hemen kapat."
                    : "Kapıyı açtın. İç odaya geç; fırtına başladığında kapıyı kapat."
                : "Giriş kapısını kapattın. Fırtına sırasında sağlam binanın iç odasında kal.");
            RefreshHud();
            return;
        }

        PrototypeInteractable expected = CurrentPreparationTarget;
        if (target == null || target != expected)
        {
            bootstrap.ShowNotice(expected != null
                ? "Önce aktif fırtına hazırlığını tamamla: " + expected.ActionName + "."
                : CurrentPhase == Phase.Storm
                    ? "Rüzgâr ve uçuşan cisimler sürüyor. Pencerelerden uzak iç odada kal."
                    : CurrentPhase == Phase.Aftershock
                        ? "112 ihbarı için sığınağın içindeki acil telefona git."
                        : "Bu hedef şu an aktif değil.");
            return;
        }

        if (CurrentPhase == Phase.Preparation)
        {
            target.CompleteAction();
            stormPreparationIndex++;
            Score += 70;
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice("Fırtına hazırlığı tamamlandı. +70 puan.");
            if (PreparationComplete())
                StartPreparationCountdown();
        }
        else if (CurrentPhase == Phase.Aftershock && target.Action == PrototypeAction.CallForStormHelp)
        {
            if (!IsPlayerInStormShelter())
            {
                bootstrap.ShowNotice("Kopmuş hat ve fırtına sonrası tehlikelerden uzakta, sağlam yapının içinde kal.");
                return;
            }
            BeginStormEmergencyCall(target);
        }
        RefreshHud();
    }

    private void TryInteractTornado(PrototypeInteractable target)
    {
        if (target == null)
        {
            PrototypeInteractable active = CurrentPreparationTarget;
            bootstrap.ShowNotice(active != null
                ? "Etkileşim için " + active.TargetDisplayName + " nesnesine yaklaş ve nişan al."
                : "Burada etkileşilebilir bir hortum görevi yok.");
            return;
        }

        if (target.Action == PrototypeAction.ToggleTornadoDoor)
        {
            bool isRefugeDoor = target == tornadoSafeRoomDoor;
            if (CurrentPhase == Phase.Tornado && !target.IsTornadoDoorOpen && !isRefugeDoor)
            {
                bootstrap.ShowNotice("Hortum sürüyor. Kapıyı açma; penceresiz güvenli odada kal ve resmî uyarıyı bekle.");
                return;
            }
            bool opened = target.ToggleTornadoDoor();
            PrototypeAudio.PlayDoorOpen();
            bootstrap.ShowNotice(opened ? isRefugeDoor && CurrentPhase == Phase.Tornado
                    ? "Güvenli oda kapısı açıldı. İçeri yürü ve kapıyı hemen kapat."
                    : "Kapı açıldı. Eşiği yürüyerek geç; içeri girdikten sonra kapat."
                : "Kapı kapandı.");
            RefreshHud();
            return;
        }

        if (CurrentPhase == Phase.Tornado)
        {
            bootstrap.ShowNotice("Hortum geçiyor. Penceresiz güvenli odadan çıkma; dışarıdaki etkileşimler güvenli uyarısından sonra açılır.");
            return;
        }

        if (CurrentPhase == Phase.Preparation)
        {
            TryInteractTornadoPreparation(target);
            return;
        }

        if (CurrentPhase != Phase.Aftershock)
        {
            bootstrap.ShowNotice("Bu hortum etkileşimi şu anda kullanılamıyor.");
            return;
        }

        PrototypeInteractable expected = CurrentPreparationTarget;
        if (target != expected)
        {
            bootstrap.ShowNotice(expected != null
                ? "Önce aktif hedefe yürü: " + expected.TargetDisplayName + "."
                : "Hortum sonrası görevler tamamlandı.");
            return;
        }

        if (target.Action == PrototypeAction.InspectTornadoHazard)
        {
            float targetDistance = Vector3.Distance(FlatPosition(player.transform.position), FlatPosition(target.transform.position));
            float wireDistance = Vector3.Distance(FlatPosition(player.transform.position), FlatPosition(tornadoHazardPosition));
            if (targetDistance > 2.35f)
            {
                bootstrap.ShowNotice("Sarı elektrik tehlikesi levhasına yaklaş; kablolara değil, güvenli bildirim noktasına etkileş.");
                return;
            }
            if (wireDistance < 3.1f)
            {
                bootstrap.ShowNotice("Kopmuş kablolara yaklaşma. Güvenli mesafedeki sarı bildirim levhasına dön.");
                return;
            }
            tornadoHazardObserved = true;
            PrototypeAudio.PlayUiSelect();
            bootstrap.ShowNotice("Kopmuş hattı güvenli mesafeden fark ettin. Hatta yaklaşma; güvenli odadaki telefondan 112'ye bildir.");
            RefreshHud();
            return;
        }

        if (target.Action == PrototypeAction.CallForTornadoHelp)
        {
            if (!IsPlayerInTornadoShelter())
            {
                bootstrap.ShowNotice("112 aramasını penceresiz güvenli odadaki sabit telefondan yap. Kopmuş hatta yaklaşma.");
                return;
            }
            if (Vector3.Distance(player.transform.position, target.transform.position) > 2.2f)
            {
                bootstrap.ShowNotice("Güvenli odadaki duvar telefonuna yaklaş ve ahizeyi kaldır.");
                return;
            }
            BeginTornadoEmergencyCall(target);
            return;
        }

        if (target.Action == PrototypeAction.AssistTornadoResident)
        {
            if (Vector3.Distance(player.transform.position, target.transform.position) > 2.2f)
            {
                bootstrap.ShowNotice("Yardım etmeden önce çevreyi kontrol edip yaralı komşuya güvenli biçimde yaklaş.");
                return;
            }
            if (!tornadoResidentAssessed)
            {
                tornadoResidentAssessed = true;
                bootstrap.ShowNotice("Komşun bilinci açık; ayak bileği incinmiş. Onu çekip kaldırma. Evdeki acil çantadan ilk yardım setini alıp buraya getir.");
                RefreshHud();
                return;
            }
            if (!tornadoMedicalKitRetrieved || heldBagItem != tornadoFirstAidKit)
            {
                bootstrap.ShowNotice("İlk yardım seti yanında değil. Güvenli odadaki acil çantadan alıp komşunun yanına yürü.");
                return;
            }

            Vector3 kitPosition = target.transform.position + target.transform.right * 0.62f + Vector3.up * 0.02f;
            player.ReleaseBagItem(tornadoFirstAidKit, kitPosition, Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f));
            heldBagItem = null;
            tornadoFirstAidKit.CompleteAction();
            target.CompleteAction();
            tornadoAfterIndex++;
            Score += 100;
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice("Komşunun bileğini ilk yardım setiyle sabitledin. Bilincini ve nefesini izleyip ekipleri bekle. +100 puan.");
            RefreshHud();
            if (tornadoAfterIndex >= tornadoAfterTasks.Count)
                FinishScenario();
            return;
        }

        if (target == tornadoEmergencyBag && !tornadoMedicalKitRetrieved && tornadoResidentAssessed)
        {
            if (!tornadoEmergencyBagOpen)
            {
                tornadoEmergencyBagOpen = true;
                target.SetBagOpenVisual(true);
                tornadoFirstAidKit?.SetHeld(false);
                PrototypeAudio.PlayBagOpen();
                bootstrap.ShowNotice("Çantayı açtın. İlk yardım setini al; su ve fener çantada kalsın.");
                RefreshHud();
            }
            return;
        }

        if (target == tornadoFirstAidKit && tornadoResidentAssessed && tornadoEmergencyBagOpen)
        {
            if (heldBagItem != null)
            {
                bootstrap.ShowNotice("Taşıdığın eşyayı önce güvenli bir yere bırak.");
                return;
            }
            heldBagItem = tornadoFirstAidKit;
            tornadoMedicalKitRetrieved = true;
            player.HoldBagItem(tornadoFirstAidKit);
            PrototypeAudio.PlayItemPickup();
                bootstrap.ShowNotice("İlk yardım setini taşıyorsun. Yaralı komşuya yürüyerek dön ve yaralanmasını destekle.");
            RefreshHud();
        }
    }

    private void TryInteractTornadoPreparation(PrototypeInteractable target)
    {
        PrototypeInteractable expected = CurrentPreparationTarget;
        if (expected == null || target != expected)
        {
            if (target == null && expected == tornadoGardenStorage && tornadoHeldGardenItem != null)
            {
                bootstrap.ShowNotice("Eşyayı alt rafın boş bir bölümüne doğrult ve " + PrototypeKeyBindings.GetInteractOrMouseAction() + " bas.");
                return;
            }
            if (target == null && expected == tornadoEmergencyBag && heldBagItem != null)
            {
                bootstrap.ShowNotice("Açık çantanın ön cebine veya boş iç tabanına doğrult ve " + PrototypeKeyBindings.GetInteractOrMouseAction() + " bas.");
                return;
            }
            bootstrap.ShowNotice(expected != null
                ? "Önce aktif hortum hazırlık adımına yürü: " + expected.TargetDisplayName + "."
                : "Hortum hazırlığı tamamlandı; penceresiz odaya geç.");
            return;
        }

        if (tornadoPreparationIndex == 0)
        {
            if (target == tornadoGardenStorage)
            {
                if (tornadoHeldGardenItem == null || heldBagItem != tornadoHeldGardenItem)
                {
                    bootstrap.ShowNotice("Güvenli eşya köşesine bırakmadan önce bahçedeki sandalyeyi, masayı veya saksıyı eline al.");
                    return;
                }
                Vector3[] storageSlots =
                {
                    // The shortened rack sits in the entrance room; keep one item centered
                    // on each of its three shelf sections.
                    new Vector3(-11.17f, 0.17f, -3.95f),
                    new Vector3(-11.17f, 0.17f, -2.80f),
                    new Vector3(-11.17f, 0.17f, -1.65f)
                };
                int slot = Mathf.Clamp(tornadoGardenStoredCount, 0, storageSlots.Length - 1);
                float storageYaw = tornadoHeldGardenItem == tornadoGardenItems[0] ? 270f
                    : tornadoHeldGardenItem == tornadoGardenItems[1] ? 90f : 0f;
                player.ReleaseBagItem(tornadoHeldGardenItem, storageSlots[slot], Quaternion.Euler(0f, storageYaw, 0f));
                tornadoHeldGardenItem.CompleteAction();
                tornadoGardenStoredCount++;
                tornadoGardenStorage.SetActionName("Bahçedeki 3 eşyayı güvene al (" + tornadoGardenStoredCount + "/3)");
                heldBagItem = null;
                tornadoHeldGardenItem = null;
                Score += 20;
                PrototypeAudio.PlayBagStore();
                if (tornadoGardenStoredCount >= tornadoGardenItems.Count)
                {
                    tornadoGardenStorage.CompleteAction();
                    tornadoPreparationIndex++;
                    PrototypeAudio.PlayTaskComplete();
                    bootstrap.ShowNotice("Bahçedeki üç hafif eşyayı güvenli iç köşeye taşıdın. +60 puan.");
                }
                else
                    bootstrap.ShowNotice("Eşya güvenli köşeye bırakıldı. " + tornadoGardenStoredCount + "/" + tornadoGardenItems.Count + ". Sıradaki eşyayı bahçeden al.");
                RefreshHud();
                return;
            }

            if (tornadoGardenItems.Contains(target) && !target.IsComplete && heldBagItem == null)
            {
                tornadoHeldGardenItem = target;
                heldBagItem = target;
                // Garden furniture and the planter use the same prominent, hand-free
                // carry presentation so the pot does not collapse into the small grip pose.
                bool useLowerRightSlot = true;
                player.HoldBagItem(target, useLowerRightSlot);
                PrototypeAudio.PlayItemPickup();
                bootstrap.ShowNotice(target.TargetDisplayName + " taşınıyor. Evin açık kapısından geçerek güvenli eşya köşesine götür.");
                RefreshHud();
                return;
            }
        }

        if (tornadoPreparationIndex == 1)
        {
            if (target == tornadoEmergencyBag)
            {
                if (heldBagItem != null)
                {
                    if (!tornadoEmergencySupplies.Contains(heldBagItem))
                    {
                        bootstrap.ShowNotice("Bahçe eşyasını önce güvenli eşya köşesine bırak.");
                        return;
                    }
                    if (!tornadoEmergencyBagOpen)
                    {
                        tornadoEmergencyBagOpen = true;
                        target.SetBagOpenVisual(true);
                        PrototypeAudio.PlayBagOpen();
                        bootstrap.ShowNotice("Çantayı açtın. Eşyayı iç tabana yerleştirmek için tekrar etkileş.");
                        RefreshHud();
                        return;
                    }
                    Vector3[] bagSlots =
                    {
                        // The open-bag tray sits at local Y=0.35; set each item's base on that tray.
                        new Vector3(-0.22f, 0.39f, -0.06f),
                        new Vector3(0f, 0.39f, 0.02f),
                        new Vector3(0.22f, 0.39f, 0.08f)
                    };
                    int slot = Mathf.Clamp(tornadoSupplyPackedCount, 0, bagSlots.Length - 1);
                    player.ReleaseBagItem(heldBagItem);
                    heldBagItem.PackBagItem(tornadoEmergencyBag.BagContentsRoot, bagSlots[slot], 0.14f);
                    tornadoSupplyPackedCount++;
                    tornadoEmergencyBag.SetActionName("Acil durum çantasını hazırla (" + tornadoSupplyPackedCount + "/3)");
                    heldBagItem = null;
                    PrototypeAudio.PlayBagStore();
                    bootstrap.ShowNotice(tornadoSupplyPackedCount >= tornadoEmergencySupplies.Count
                        ? "Su, fener ve ilk yardım seti çantada. " + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " ile çantayı kapatıp hazırlığı tamamla."
                        : "Gerekli malzeme çantaya kondu. " + tornadoSupplyPackedCount + "/" + tornadoEmergencySupplies.Count + ". Sıradaki malzemeyi al.");
                    RefreshHud();
                    return;
                }

                if (!tornadoEmergencyBagOpen)
                {
                    tornadoEmergencyBagOpen = true;
                    target.SetBagOpenVisual(true);
                    PrototypeAudio.PlayBagOpen();
                    bootstrap.ShowNotice("Çantayı açtın. Tezgâhtaki suyu, feneri ve ilk yardım setini teker teker içine yerleştir.");
                }
                else if (tornadoSupplyPackedCount >= tornadoEmergencySupplies.Count)
                {
                    tornadoEmergencyBagOpen = false;
                    target.SetBagOpenVisual(false);
                    target.CompleteAction();
                    tornadoPreparationIndex++;
                    Score += 60;
                    PrototypeAudio.PlayBagClose();
                    PrototypeAudio.PlayTaskComplete();
                    bootstrap.ShowNotice("Acil durum çantası hazır ve kapalı. +60 puan.");
                    if (PreparationComplete()) StartPreparationCountdown();
                }
                else
                    bootstrap.ShowNotice("Çantada " + tornadoSupplyPackedCount + "/" + tornadoEmergencySupplies.Count + " malzeme var. Eksikleri tezgâhtan al.");
                RefreshHud();
                return;
            }

            if (tornadoEmergencySupplies.Contains(target) && tornadoEmergencyBagOpen
                && !target.IsComplete && heldBagItem == null)
            {
                heldBagItem = target;
                player.HoldBagItem(target);
                PrototypeAudio.PlayItemPickup();
                bootstrap.ShowNotice(target.TargetDisplayName + " taşınıyor. Acil durum çantasına dönüp içine koy.");
                RefreshHud();
                return;
            }
        }

        if (tornadoPreparationIndex == 2 && target == tornadoSafeRoomTask)
        {
            bootstrap.ShowNotice("Penceresiz arka odaya yürüyerek gir, kapıyı kapat ve görev tamamlanana kadar içeride kal.");
            return;
        }

        bootstrap.ShowNotice("Bu nesne şu an hortum hazırlığı için kullanılmıyor.");
    }

    private static Vector3 FlatPosition(Vector3 position)
    {
        position.y = 0f;
        return position;
    }

    private void BeginTornadoEmergencyCall(PrototypeInteractable target)
    {
        if (floodDialogueMode != FloodDialogueMode.None)
            return;
        floodDialogueTarget = target;
        floodDialogueMode = FloodDialogueMode.TornadoCall;
        floodDialogueStep = 0;
        stormShuffledStep = -1;
        stormShuffledOptions = null;
        target.SetFloodPhoneRaised(true);
        bootstrap.SetPlayerControls(false);
        PrototypeAudio.PlayPhoneRing();
        bootstrap.ShowNotice("112 Acil Çağrı Merkezi aranıyor...");
        StartCoroutine(ConnectTornadoEmergencyCall());
    }

    private IEnumerator ConnectTornadoEmergencyCall()
    {
        yield return new WaitForSecondsRealtime(1.1f);
        PrototypeAudio.PlayPhoneConnect();
        ShowTornadoCallStep(string.Empty);
    }

    private void ShowTornadoCallStep(string feedback)
    {
        string province = ProvinceManager.Instance != null && ProvinceManager.Instance.SelectedProvince != null
            ? ProvinceManager.Instance.SelectedProvince.name : "seçilen il";
        if (floodDialogueStep == 0)
        {
            PresentTornadoCallOptions(new[]
            {
                province + " ilindeyim. Mahalle yolunun yanındaki tek katlı evin iç bölümündeyim; dışarı çıkmadan binanın yola göre yerini tarif ediyorum.",
                province + " ilindeyim. Evde güvenli bölümdeyim; sokak adını bilmiyorum, ekipler ararsa çevredeki belirgin yapıları tarif edeceğim.",
                province + " ilindeyim. Mahallede hortum hasarı var; önce çevredeki hasarın kapsamını kontrol edip sonra bulunduğum yeri tarif edeceğim."
            }, 0, feedback);
        }
        else if (floodDialogueStep == 1)
        {
            PresentTornadoCallOptions(new[]
            {
                "Devrilmiş direk ve yere düşmüş hat var. Kıvılcım görmesem de hattı enerjili kabul edip yaklaşmadan konumunu bildiriyorum.",
                "Hat yerde ama kıvılcım yok; elektrik kesilmiş olabilir. Güvenli mesafeden gözleyip sonra konumunu aktaracağım.",
                "Hat yolun bir kısmını kapatıyor. Dokunmadan direğin diğer tarafından geçip çevrede yaralı var mı kontrol edeceğim."
            }, 0, feedback);
        }
        else
        {
            PresentTornadoCallOptions(new[]
            {
                "Yardım isteyen kişiyi ve bulunduğu yeri bildiririm; yapı veya hat tehlikesi varsa yaklaşmadan ekiplerin yönlendirmesini beklerim.",
                "Kişi yürüyebiliyor görünüyorsa hasarlı yapıdan uzaklaşmasına eşlik eder, ardından 112'ye bilgi veririm.",
                "Önce kişinin yarasının ne kadar ciddi olduğunu yakından değerlendirir, müdahale edip edemeyeceğime sonra karar veririm."
            }, 0, feedback);
        }
    }

    private void PresentTornadoCallOptions(string[] options, int correctIndex, string feedback)
    {
        if (stormShuffledOptions == null || stormShuffledStep != floodDialogueStep)
        {
            List<string> shuffled = new List<string>(options);
            int correctOption = correctIndex;
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                string temp = shuffled[i];
                shuffled[i] = shuffled[swapIndex];
                shuffled[swapIndex] = temp;
                if (correctOption == i) correctOption = swapIndex;
                else if (correctOption == swapIndex) correctOption = i;
            }
            stormShuffledStep = floodDialogueStep;
            stormShuffledOptions = shuffled.ToArray();
            stormCallCorrectChoice = correctOption;
        }

        string question = floodDialogueStep == 0
            ? "Operatör: Hangi il ve mahalledesiniz? Güvenli bir yerde misiniz?"
            : floodDialogueStep == 1
                ? "Operatör: Çevrede hangi acil tehlike var? Hatta dokundunuz mu?"
                : "Operatör: Yardım bekleyen kişi nerede ve sonrasında ne yapacaksınız?";
        bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ", question, stormShuffledOptions, feedback);
    }

    private void BeginStormEmergencyCall(PrototypeInteractable target)
    {
        if (floodDialogueMode != FloodDialogueMode.None)
            return;
        floodDialogueTarget = target;
        floodDialogueMode = FloodDialogueMode.StormCall;
        floodDialogueStep = 0;
        stormShuffledStep = -1;
        stormShuffledOptions = null;
        target.SetFloodPhoneRaised(true);
        bootstrap.SetPlayerControls(false);
        PrototypeAudio.PlayPhoneRing();
        bootstrap.ShowNotice("112 Acil Çağrı Merkezi aranıyor...");
        StartCoroutine(ConnectStormEmergencyCall());
    }

    private IEnumerator ConnectStormEmergencyCall()
    {
        yield return new WaitForSecondsRealtime(1.25f);
        PrototypeAudio.PlayPhoneConnect();
        ShowStormCallStep(string.Empty);
    }

    private void ShowStormCallStep(string feedback)
    {
        if (floodDialogueStep == 0)
        {
            PresentStormCallOptions(new[]
            {
                GetSelectedProvinceName() + " ilindeyim. Mahalle yolunun yakınındaki sağlam binanın iç bölümündeyim; ekiplerin ulaşabileceği yolu tarif edebilirim.",
                GetSelectedProvinceName() + " ilindeyim. Mahalledeki sağlam binanın içindeyim; sokak adını bilmiyorum, dışarı çıkmadan çevredeki belirgin noktaları tarif edeceğim.",
                GetSelectedProvinceName() + " ilindeyim. Fırtınanın etkilediği mahalledeyim; önce rüzgârın yönünü ve hasarın boyutunu netleştirip sonra adresi tarif edeceğim."
            }, 0, feedback);
        }
        else if (floodDialogueStep == 1)
        {
            PresentStormCallOptions(new[]
            {
                "Yere düşmüş hattı ve yerini bildiririm; kıvılcım olmasa da enerjili kabul edip yaklaşmam, yaralı veya mahsur kişi görüp görmediğimi ayrıca söylerim.",
                "Hattın çevresinde kimseyi görmüyorum. Kıvılcım çıkmadığı için elektrik kesilmiş olabilir; güvenli mesafeden biraz daha gözleyip ararım.",
                "Hattın geçtiği yolu ve yakınındaki binayı tarif ederim; kabloya dokunmadan çevredeki kişilerin durumunu kontrol etmek için yaklaşırım."
            }, 0, feedback);
        }
        else
        {
            PresentStormCallOptions(new[]
            {
                "Pencere ve dış duvarlardan uzakta kalırım; yeni bir talimat veya güvenli tahliye yönlendirmesi gelmeden dışarı çıkmam.",
                "Rüzgâr hafiflediğinde kapıdan kısa süre bakıp yakın çevredeki hasarı kontrol eder, tehlike görürsem içeri dönerim.",
                "Yakındaki kişilerin durumunu öğrenmek için binadan çıkar, hasarlı alanlara girmeden sokaktan ilerlerim."
            }, 0, feedback);
        }
    }

    private void PresentStormCallOptions(string[] options, int correctIndex, string feedback)
    {
        if (stormShuffledOptions == null || stormShuffledStep != floodDialogueStep)
        {
            List<string> shuffled = new List<string>(options);
            int correctOption = correctIndex;
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                string temp = shuffled[i];
                shuffled[i] = shuffled[swapIndex];
                shuffled[swapIndex] = temp;
                if (correctOption == i) correctOption = swapIndex;
                else if (correctOption == swapIndex) correctOption = i;
            }
            stormShuffledStep = floodDialogueStep;
            stormShuffledOptions = shuffled.ToArray();
            stormCallCorrectChoice = correctOption;
        }

        string question = floodDialogueStep == 0
            ? "Operatör: " + GetSelectedProvinceName() + " ilinde hangi mahalle/yol bölümündesiniz? Şu anda nerede ve güvende misiniz?"
            : floodDialogueStep == 1
                ? "Operatör: Kopmuş hattın veya yaralı olabilecek kişilerin yeri ve durumu hakkında ne biliyorsunuz?"
                : "Operatör: Görüşmeden sonra nerede kalacaksınız ve nasıl hareket edeceksiniz?";
        bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ", question, stormShuffledOptions, feedback);
    }

    private void BeginWildfireEmergencyCall(PrototypeInteractable target)
    {
        if (floodDialogueMode != FloodDialogueMode.None)
            return;
        floodDialogueTarget = target;
        floodDialogueMode = FloodDialogueMode.WildfireCall;
        floodDialogueStep = 0;
        wildfireShuffledStep = -1;
        wildfireShuffledOptions = null;
        target.SetFloodPhoneRaised(true);
        bootstrap.SetPlayerControls(false);
        PrototypeAudio.PlayPhoneRing();
        bootstrap.ShowNotice("112 Acil Çağrı Merkezi aranıyor...");
        StartCoroutine(ConnectWildfireEmergencyCall());
    }

    private IEnumerator ConnectWildfireEmergencyCall()
    {
        yield return new WaitForSecondsRealtime(1.25f);
        PrototypeAudio.PlayPhoneConnect();
        ShowWildfireCallStep(string.Empty);
    }

    private void ShowWildfireCallStep(string feedback)
    {
        if (floodDialogueStep == 0)
        {
            PresentWildfireCallOptions(new[]
            {
                GetSelectedProvinceName() + " ilindeyim; orman girişindeki gözetleme kulübesinin yanındaki acil telefondayım. Dumanı patika yönünde görüyorum ve yaklaşmıyorum.",
                GetSelectedProvinceName() + " ilindeyim; gözetleme kulübesinin yakınındaki orman yolundayım. Dumanın tam başladığı yeri bilmiyorum ama en yakın erişim noktasını tarif edebilirim.",
                GetSelectedProvinceName() + " ilindeyim; ormanlık alanda duman var. Konumu eksik vermemek için önce en yakın yol tabelasını bulup sonra aramayı sürdüreceğim."
            }, 0, feedback);
        }
        else if (floodDialogueStep == 1)
        {
            PresentWildfireCallOptions(new[]
            {
                "Kendi konumumu ve güvenli olduğumu bildirir; gördüğüm kişileri, yaralı veya tahliye desteği bekleyenleri yalnızca doğrulayabildiğim kadarıyla aktarırım.",
                "Güvenli olduğumu ve yakın çevredeki yapıların yerini bildiririm; içeride kimse olup olmadığını göremediğimi özellikle belirtirim.",
                "Önce kendi durumumu bildiririm; çevredeki kişilerle ilgili bilgiyi ancak operatör ayrıca sorarsa paylaşırım."
            }, 0, feedback);
        }
        else
        {
            PresentWildfireCallOptions(new[]
            {
                "Duman ve alevden uzak, işaretli tahliye patikasını izler; güvenli açık alana ulaştıktan sonra ekiplerin talimatını beklerim.",
                "Bilinen en kısa patikayı kullanırım; dumanı kısa bir bölümde geçmem gerekirse hızla geçip açık alana çıkarım.",
                "Yakında kalmış olabilecek kişileri 112'ye bildiririm; görünmüyorlarsa seslenerek tahliye alanının çevresini kontrol ederim."
            }, 0, feedback);
        }
    }

    private void PresentWildfireCallOptions(string[] options, int correctIndex, string feedback)
    {
        if (wildfireShuffledOptions == null || wildfireShuffledStep != floodDialogueStep)
        {
            List<string> shuffled = new List<string>(options);
            int correctOption = correctIndex;
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                string temp = shuffled[i];
                shuffled[i] = shuffled[swapIndex];
                shuffled[swapIndex] = temp;
                if (correctOption == i) correctOption = swapIndex;
                else if (correctOption == swapIndex) correctOption = i;
            }
            wildfireShuffledStep = floodDialogueStep;
            wildfireShuffledOptions = shuffled.ToArray();
            wildfireCorrectChoice = correctOption;
        }
        string provinceName = GetSelectedProvinceName();
        bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
            floodDialogueStep == 0 ? "Operatör: " + provinceName + " ilinde tam olarak hangi noktadasınız? En yakın yol veya yapıyı tarif edin."
                : floodDialogueStep == 1 ? "Operatör: Siz ve çevredeki kişilerin durumu nedir?"
                : "Operatör: Görüşme sonrası nasıl hareket edeceksiniz?",
            wildfireShuffledOptions, feedback);
    }

    private static string GetSelectedProvinceName()
    {
        return ProvinceManager.Instance != null && ProvinceManager.Instance.SelectedProvince != null
            ? ProvinceManager.Instance.SelectedProvince.name
            : "seçilen il";
    }

    private void BeginLandslideEmergencyCall(PrototypeInteractable target)
    {
        if (landslideCallActive)
            return;
        landslideCallActive = true;
        landslideCallStep = 0;
        landslideCallCorrectAnswers = 0;
        landslideCallTarget = target;
        target.SetFloodPhoneRaised(true);
        target.CompleteAction();
        bootstrap.SetPlayerControls(false);
        PrototypeAudio.PlayPhoneRing();
        StartCoroutine(ConnectLandslideEmergencyCall());
    }

    private IEnumerator ConnectLandslideEmergencyCall()
    {
        yield return new WaitForSecondsRealtime(1.1f);
        if (!landslideCallActive || landslideCallTarget == null)
            yield break;

        PrototypeAudio.PlayPhoneConnect();
        string provinceName = GetSelectedProvinceName();
        bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
            "Operatör: Heyelanı ve konumunuzu anlatın. " + provinceName + " ilinde hangi yol veya yerleşim yakınındasınız; güvenli bir noktada mısınız?",
            new[]
            {
                provinceName + " ilindeyim; heyelan mahalle yolunun yamaç tarafında. Güvenli mesafedeyim ve ekiplerin ulaşabileceği yol girişini tarif ediyorum.",
                provinceName + " ilindeyim; heyelanı yerleşimin üst tarafındaki yolda gördüm. Tam noktayı belirlemek için güvenli alandan biraz daha yaklaşıp tarif edebilirim.",
                provinceName + " ilindeyim; yamaçtan malzeme indi. Önce yakındaki yolun kapanıp kapanmadığını kontrol edip sonra güvenli olduğum yeri söyleyeceğim."
            }, "Ahizeyi kaldırdın. Konumu açık ve kısa biçimde paylaş.");
    }

    private void SelectLandslideCallChoice(int choiceIndex)
    {
        if (!landslideCallActive || choiceIndex < 0 || choiceIndex > 2)
            return;
        if (landslideCallStep >= 2)
        {
            CompleteLandslideEmergencyCall();
            return;
        }

        if (landslideCallStep == 0)
        {
            string feedback;
            if (choiceIndex == 0)
            {
                landslideCallCorrectAnswers++;
                Score += 50;
                feedback = "Doğru. İl/mahalle, yol bağlantısı ve güvenli konum bilgisi yardım ekiplerinin ulaşmasını kolaylaştırır. +50 puan.";
            }
            else if (choiceIndex == 2)
            {
                Score = Mathf.Max(0, Score - 50);
                feedback = "Yamaç tarafına geri dönme. Güvenli alanda kal ve bildiğin konumu aktar. -50 puan.";
            }
            else
            {
                Score = Mathf.Max(0, Score - 25);
                feedback = "Konumu belirsiz bırakma; il, en yakın yerleşim/yol ve yaklaşım yönünü bildir. -25 puan.";
            }

            landslideCallStep = 1;
            bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
                "Operatör: Yaralı veya mahsur kalmış olabilecek kişiler hakkında ne biliyorsunuz? Heyelan alanına girmeden nasıl hareket edeceksiniz?",
                new[]
                {
                    "Görüş alanımda yaralı görmüyorum; bu nedenle kimsenin mahsur kalmadığını varsayıp aramayı bitireceğim.",
                    "Gördüğüm olası kişileri ve son görüldükleri yeri aktarırım; güvenli alanda kalıp ekiplerin yönlendirmesini beklerim.",
                    "Kişi sesi duyarsam konumu tarif ederim; ses kesilirse daha net bilgi vermek için yamaç tarafına yaklaşırım."
                }, feedback);
            return;
        }

        if (choiceIndex == 1)
        {
            landslideCallCorrectAnswers++;
            Score += 50;
            bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
                "Operatör: Bilgiyi aldım. Güvenli alanda kalın, heyelan bölgesine girmeyin ve ekiplerin yönlendirmesini bekleyin.",
                new[] { "Anlaşıldı. Güvenli alanda kalıp ekipleri bekliyorum." },
                "Doğru. Kendini tehlikeye atmadan durumu bildir ve kurtarma işini ekiplere bırak. +50 puan.");
            landslideCallStep = 2;
            return;
        }

        Score = Mathf.Max(0, Score - 50);
        bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
            "Operatör: Heyelan alanına kesinlikle yaklaşmayın. İkincil kayma olabilir; güvenli alanda kalıp ekipleri bekleyin.",
            new[] { "Anlaşıldı. Alana geri dönmüyorum; ekipleri bekliyorum." },
            "Olay yerine geri dönmek yeni bir heyelana yakalanmana yol açabilir. -50 puan.");
        landslideCallStep = 2;
    }

    private void CompleteLandslideEmergencyCall()
    {
        landslideCallActive = false;
        landslideCallTarget?.SetFloodPhoneRaised(false);
        landslideCallTarget = null;
        bootstrap.HideFloodDialogue();
        bootstrap.SetPlayerControls(true);
        PrototypeAudio.PlayTaskComplete();
        bootstrap.ShowNotice("112'ye heyelan konumunu ve olası mahsur kişileri bildirdin. Güvenli alanda kal. Tatbikat tamamlandı.");
        FinishScenario();
    }

    private void TryInteractFlood(PrototypeInteractable target)
    {
        bool placingHeldFloodItem = false;
        if (CurrentPhase == Phase.Preparation && heldFloodItem != null)
        {
            if (!IsPlayerInFloodSafeZone)
            {
                bootstrap.ShowNotice("Eşyayı bırakmak için merdivenlerden üst kata çık. Aşağı kattan üst kata yerleştiremezsin.");
                return;
            }

            if (player == null || !player.TryGetFloodUpperFloorDropPoint(floodSafeCenter.y - 0.15f, out Vector3 floorPoint))
            {
                bootstrap.ShowNotice("Eşyayı bırakmak için üst katın zeminine nişan al ve "
                    + PrototypeKeyBindings.GetInteractOrMouseAction() + " bas.");
                return;
            }

            target = heldFloodItem;
            Vector3 restingPosition = floorPoint + Vector3.up * heldFloodItemGroundingOffset;
            player.ReleaseBagItem(target, restingPosition, heldFloodItemRotation);
            heldFloodItem = null;
            placingHeldFloodItem = true;
        }
        else if (target == null)
        {
            return;
        }

        PrototypeInteractable expected = CurrentPreparationTarget;
        if (target != expected)
        {
            bootstrap.ShowNotice(expected != null
                ? "Önce aktif görevi tamamla: " + expected.ActionName + "."
                : CurrentPhase == Phase.Flooding
                    ? "Su yükseliyor. Eşyalarla oyalanma; üst kata çık."
                    : "Bu hedef şu an aktif değil.");
            return;
        }

        if (!placingHeldFloodItem && CurrentPhase == Phase.Preparation
            && (target.Action == PrototypeAction.RaiseFloodValuables
                || target.Action == PrototypeAction.RaiseFloodElectronics))
        {
            heldFloodItem = target;
            heldFloodItemRotation = target.transform.rotation;
            Vector3 originalSize = target.OriginalVisualBoundsSize;
            Vector3 originalCenterOffset = target.OriginalVisualCenterOffset;
            heldFloodItemGroundingOffset = originalSize.y * 0.5f - originalCenterOffset.y;
            player.HoldBagItem(target, useLowerRightSlot: true);
            PrototypeAudio.PlayItemPickup();
            bootstrap.ShowNotice(target.TargetDisplayName + " alındı. Üst kata taşı; üst kat zeminine bakıp "
                + PrototypeKeyBindings.GetInteractOrMouseAction() + " ile bırak.");
            RefreshHud();
            return;
        }

        if (CurrentPhase == Phase.Aftershock && target.Action == PrototypeAction.CallForFloodHelp)
        {
            if (!floodAllClearAnnounced && !IsPlayerInFloodSafeZone)
            {
                bootstrap.ShowNotice("Sel suyu henüz çekilmedi. Üst katta kal ve aşağı inme.");
                return;
            }
            BeginFloodEmergencyCall(target);
            return;
        }

        if (CurrentPhase == Phase.Aftershock && target.Action == PrototypeAction.WaitForFloodAllClear)
        {
            if (!IsPlayerInFloodSafeZone)
            {
                bootstrap.ShowNotice("Resmî duyuruyu üst katta bekle. Sel suyu çekilene kadar aşağı inme.");
                return;
            }
            if (!floodAllClearAnnounced)
            {
                bootstrap.ShowNotice("Resmî duyuru bekleniyor. Su seviyesi hâlâ yüksek; üst katta kal ve ekrandaki bildirimi takip et.");
                return;
            }

            BeginFloodOfficialBulletin(target);
            return;
        }

        target.CompleteAction();
        if (CurrentPhase == Phase.Preparation)
        {
            Score += 75;
            floodPreparationIndex++;
            bootstrap.ShowNotice(target.Action == PrototypeAction.RaiseFloodValuables
                    || target.Action == PrototypeAction.RaiseFloodElectronics
                ? "Eşyayı üst katın zeminine bıraktın. +75 puan."
                : "Sel hazırlık adımı tamamlandı. +75 puan.");
            if (floodPreparationIndex >= floodPreparationTasks.Count)
                StartPreparationCountdown();
        }
        else if (CurrentPhase == Phase.Aftershock)
        {
            Score += 75;
            floodAfterIndex++;
            bootstrap.ShowNotice("Sel sonrası adım tamamlandı. +75 puan.");
            if (floodAfterIndex >= floodAfterTasks.Count)
                FinishScenario();
        }
        RefreshHud();
    }

    private void BeginFloodEmergencyCall(PrototypeInteractable target)
    {
        if (floodDialogueMode != FloodDialogueMode.None)
            return;

        floodDialogueTarget = target;
        floodDialogueMode = FloodDialogueMode.EmergencyCall;
        floodDialogueStep = 0;
        target.SetFloodPhoneRaised(true);
        bootstrap.SetPlayerControls(false);
        PrototypeAudio.PlayPhoneRing();
        bootstrap.ShowNotice("Ahizeyi kaldırdın. 112 Acil Çağrı Merkezi aranıyor...");
        StartCoroutine(ConnectFloodEmergencyCall());
    }

    private IEnumerator ConnectFloodEmergencyCall()
    {
        yield return new WaitForSecondsRealtime(1.25f);
        PrototypeAudio.PlayPhoneConnect();
        ShowFloodCallStep(string.Empty);
    }

    private void ShowFloodCallStep(string feedback)
    {
        if (floodDialogueStep == 0)
        {
            string provinceName = GetSelectedProvinceName();
            bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
                "Operatör: Sel nedeniyle bulunduğunuz yeri tarif edin. Hangi il ve mahalledesiniz, binanın neresindesiniz ve ekipler hangi yoldan ulaşabilir?",
                new[]
                {
                    provinceName + " ilindeyim. Sel Mahallesi'nde su basan iki katlı evin üst katındayım; bina numarasını bilmiyorum, mahalle ana yolundan ulaşılabiliyor.",
                    provinceName + " ilindeyim. Sel Mahallesi'nde iki katlı evin üst katındayım; numarayı su nedeniyle göremiyorum, ekipler gelince dışarıdan kontrol edebilirim.",
                    provinceName + " ilindeyim. Sel Mahallesi'ndeyim; mahalle yolundaki kavşağın yakınındayım, ekipler geldiğinde binayı tarif ederim."
                }, feedback);
        }
        else if (floodDialogueStep == 1)
        {
            bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
                "Operatör: Binada kaç kişi var? Yaralı, çocuk, yaşlı veya özel yardıma ihtiyacı olan biri var mı?",
                new[]
                {
                    "Ben üst kattayım; yaralı değilim. Alt katı göremediğim için binada benden başka kimse olmadığını düşünüyorum.",
                    "Bu binada şu an yalnızım ve yaralı değilim. Komşu binaların içini göremediğimden diğer kişilerin durumunu doğrulayamıyorum.",
                    "Kendi durumumu bildiriyorum; komşularımı dışarıda görmediğim için yakın evlerde yardıma ihtiyacı olan olmadığını düşünüyorum."
                }, feedback);
        }
        else
        {
            bootstrap.ShowFloodDialogue("112 ACİL ÇAĞRI MERKEZİ",
                "Operatör: Üst katta ve güvenli bir yerde kalın. Su basmış yola ya da akıntıya girmeyin; ekiplerin yönlendirmesini bekleyin ve görevli görüşmeyi bitirene kadar hattı kapatmayın.",
                new[]
                {
                    "Üst katta kalacağım. Su çekilse bile yetkililer bölgeye dönüşün güvenli olduğunu bildirmeden aşağı inmeyeceğim; yeni bilgi olursa iletirim.",
                    "Su kapı eşiğinin altına indiğinde önce merdivenleri ve çıkışı kontrol eder, kuru görünüyorsa binadan ayrılırım.",
                    "Üst katta beklerim; dışarıdan su akışı durduğunda mahalle yolunu kontrol edip tahliye gerekip gerekmediğine karar veririm."
                }, feedback);
        }
    }

    private void BeginFloodOfficialBulletin(PrototypeInteractable target)
    {
        floodDialogueTarget = target;
        floodDialogueMode = FloodDialogueMode.OfficialBulletin;
        bootstrap.SetPlayerControls(false);
        string provinceName = ProvinceManager.Instance != null
            && ProvinceManager.Instance.SelectedProvince != null
            ? ProvinceManager.Instance.SelectedProvince.name : "seçilen il";
        bootstrap.ShowFloodDialogue("RESMÎ TAŞKIN BİLGİLENDİRMESİ",
            provinceName + " için su seviyesinin düştüğü bildiriliyor. Bu duyuru bölgedeki yolların ve binaların güvenli olduğu anlamına gelmez. Dere yatağına, su basmış yola ve hasarlı binaya yaklaşmayın; yetkililerin tahliye ve dönüş talimatlarını bekleyin.",
            new[]
            {
                "Su seviyesi gerilediği için önce binanın dışını ve yolu kontrol eder; hasar görmüyorsam dikkatlice aşağı inerim.",
                "Binada kalırım; su seviyesinin düşmesi tek başına binanın veya yolun güvenli olduğunu göstermez. Yetkililerin açık dönüş/tahliye talimatını beklerim.",
                "Üst katta bekler, mahalleden tanıdık biri güvenli olduğunu söylerse onun bilgisine göre binadan çıkarım."
            }, string.Empty);
    }

    private string GetCorrect112StepFeedback(FloodDialogueMode mode, int answeredStep)
    {
        int points = GetCorrect112StepPoints(mode, answeredStep);
        if (mode == FloodDialogueMode.WildfireCall)
            return "Doğru. Yangına yaklaşmadan konumu ve gördüğün tehlikeyi aktar; tahliye uyarılarını izle. +" + points + " puan.";
        if (mode == FloodDialogueMode.TornadoCall)
            return answeredStep == 0
                ? "Doğru. Bulunduğun yeri ve güvenli durumda olduğunu netçe bildir. +" + points + " puan."
                : "Doğru. Yalnızca doğrulayabildiğin bilgileri paylaş; tehlikeye yaklaşma. +" + points + " puan.";
        if (mode == FloodDialogueMode.StormCall)
            return answeredStep == 0
                ? "Doğru. Konumunu ve güvenli durumda olup olmadığını bildir. +" + points + " puan."
                : "Doğru. Kopmuş hatta yaklaşmadan tehlikeyi bildir ve içeride kal. +" + points + " puan.";
        return answeredStep == 0
            ? "Doğru. İl, mahalle, bulunduğun kat ve ekiplerin ulaşabileceği yolu tarif et. +" + points + " puan."
            : "Doğru. Yalnızca kendi durumunu ve doğrulayabildiğin kişileri bildir; güvenli yerde kal. +" + points + " puan.";
    }

    private int GetCorrect112StepPoints(FloodDialogueMode mode, int answeredStep)
    {
        if (mode == FloodDialogueMode.WildfireCall)
            return answeredStep == 2 ? 34 : 33;
        if (mode == FloodDialogueMode.StormCall || mode == FloodDialogueMode.TornadoCall)
            return 40;
        return 25;
    }

    public void SelectFloodDialogueChoice(int choiceIndex)
    {
        if (floodDialogueMode == FloodDialogueMode.AvalancheCall)
        {
            SelectAvalancheCallChoice(choiceIndex);
            return;
        }
        if (landslideCallActive)
        {
            SelectLandslideCallChoice(choiceIndex);
            return;
        }
        if (floodDialogueMode == FloodDialogueMode.None || floodDialogueTarget == null)
            return;

        int correctChoice = floodDialogueMode == FloodDialogueMode.WildfireCall
            ? wildfireCorrectChoice
            : floodDialogueMode == FloodDialogueMode.StormCall || floodDialogueMode == FloodDialogueMode.TornadoCall
            ? stormCallCorrectChoice
            : floodDialogueMode == FloodDialogueMode.OfficialBulletin
            ? 1
            : floodDialogueStep == 0 ? 0
            : floodDialogueStep == 1 ? 1 : 0;
        int optionCount = 3;
        if (choiceIndex < 0 || choiceIndex >= optionCount)
            return;

        bool answerCorrect = choiceIndex == correctChoice;
        if (!answerCorrect)
        {
            Score = Mathf.Max(0, Score - 25);
            PrototypeAudio.PlayAnswerWrong();
            string feedback = floodDialogueMode == FloodDialogueMode.WildfireCall
                ? "Operatör: Yaklaşmayın. Konumu ve gördüğünüz bilgileri net biçimde aktarın; güvenli yerde kalın."
                : floodDialogueMode == FloodDialogueMode.TornadoCall
                ? "Operatör: Hasarlı yapıya ve kopmuş hatta yaklaşmayın. Konumu, tehlikeyi ve yardım bekleyen kişiyi güvenli yerden bildirin."
                : floodDialogueMode == FloodDialogueMode.StormCall
                ? "Operatör: Kopmuş hatta ve fırtına hasarına yaklaşmayın. Bildiğiniz konumu ve doğrulayabildiğiniz bilgileri güvenli yerden aktarın."
                : floodDialogueMode == FloodDialogueMode.EmergencyCall
                    ? "Operatör: Güvenli alandan ayrılmayın. Konumunuzu ve içeridekilerin durumunu bildirin."
                    : "Duyuru: Su çekilse bile yollar ve yapılar tehlikeli olabilir. Güvenli alanda kalın.";
            feedback += " Yanlış yanıt: -25 puan.";
            RefreshHud();
            bool is112Call = floodDialogueMode == FloodDialogueMode.EmergencyCall
                || floodDialogueMode == FloodDialogueMode.WildfireCall
                || floodDialogueMode == FloodDialogueMode.StormCall
                || floodDialogueMode == FloodDialogueMode.TornadoCall;
            if (is112Call && floodDialogueStep < 2)
            {
                floodDialogueStep++;
                if (floodDialogueMode == FloodDialogueMode.WildfireCall)
                    ShowWildfireCallStep(feedback);
                else if (floodDialogueMode == FloodDialogueMode.StormCall)
                    ShowStormCallStep(feedback);
                else if (floodDialogueMode == FloodDialogueMode.TornadoCall)
                    ShowTornadoCallStep(feedback);
                else
                    ShowFloodCallStep(feedback);
                return;
            }
            if (floodDialogueMode == FloodDialogueMode.OfficialBulletin)
            {
                PrototypeInteractable bulletinTarget = floodDialogueTarget;
                floodDialogueMode = FloodDialogueMode.None;
                floodDialogueTarget = null;
                bootstrap.HideFloodDialogue();
                bootstrap.SetPlayerControls(true);
                bulletinTarget?.CompleteAction();
                floodAfterIndex++;
                bootstrap.ShowNotice("Yanlış seçim: -25 puan. Su seviyesinin düşmesi dönüş izni değildir; yetkililerin açık talimatını bekle.");
                if (floodAfterIndex >= floodAfterTasks.Count) FinishScenario();
                RefreshHud();
                return;
            }
        }

        if (answerCorrect)
        {
            PrototypeAudio.PlayAnswerCorrect();
            if (floodDialogueMode == FloodDialogueMode.EmergencyCall
                || floodDialogueMode == FloodDialogueMode.WildfireCall
                || floodDialogueMode == FloodDialogueMode.StormCall
                || floodDialogueMode == FloodDialogueMode.TornadoCall)
                Score += GetCorrect112StepPoints(floodDialogueMode, floodDialogueStep);
        }
        if ((floodDialogueMode == FloodDialogueMode.EmergencyCall
                || floodDialogueMode == FloodDialogueMode.WildfireCall
                || floodDialogueMode == FloodDialogueMode.StormCall
                || floodDialogueMode == FloodDialogueMode.TornadoCall)
            && floodDialogueStep < 2)
        {
            string feedback = GetCorrect112StepFeedback(floodDialogueMode, floodDialogueStep);
            floodDialogueStep++;
            if (floodDialogueMode == FloodDialogueMode.WildfireCall)
                ShowWildfireCallStep(feedback);
            else if (floodDialogueMode == FloodDialogueMode.StormCall)
                ShowStormCallStep(feedback);
            else if (floodDialogueMode == FloodDialogueMode.TornadoCall)
                ShowTornadoCallStep(feedback);
            else
                ShowFloodCallStep(feedback);
            return;
        }

        PrototypeInteractable completedTarget = floodDialogueTarget;
        FloodDialogueMode completedMode = floodDialogueMode;
        if (completedMode == FloodDialogueMode.EmergencyCall
            || completedMode == FloodDialogueMode.WildfireCall
            || completedMode == FloodDialogueMode.StormCall
            || completedMode == FloodDialogueMode.TornadoCall)
            completedTarget.SetFloodPhoneRaised(false);
        floodDialogueMode = FloodDialogueMode.None;
        floodDialogueTarget = null;
        bootstrap.HideFloodDialogue();
        bootstrap.SetPlayerControls(true);
        if (completedMode == FloodDialogueMode.WildfireCall)
        {
            completedTarget.CompleteAction();
            wildfirePreparationIndex++;
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice(answerCorrect
                ? "Dumanı ve konumu 112'ye bildirdin. Yangına yaklaşmadan tahliye patikasını izle."
                : "112 görüşmesi tamamlandı. Yanlış son yanıt için puan düşürüldü; tahliye patikasını izle.");
            if (PreparationComplete()) StartPreparationCountdown();
            RefreshHud();
        }
        else if (completedMode == FloodDialogueMode.StormCall)
        {
            completedTarget.CompleteAction();
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice(answerCorrect
                ? "Kopmuş elektrik hattını ve konumunu 112'ye bildirdin. Hatta yaklaşmadan içeride kal ve resmî talimatları bekle."
                : "112 görüşmesi tamamlandı. Yanlış son yanıt için puan düşürüldü; içeride kal ve resmî talimatları bekle.");
            FinishScenario();
        }
        else if (completedMode == FloodDialogueMode.TornadoCall)
        {
            if (tornadoHazardObserved && tornadoAfterTasks.Count > 0 && tornadoAfterIndex == 0)
            {
                tornadoAfterTasks[0].CompleteAction();
                tornadoAfterIndex = 1;
                Score += 75;
            }
            completedTarget.CompleteAction();
            tornadoAfterIndex = Mathf.Max(tornadoAfterIndex + 1, 2);
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice(answerCorrect
                ? "Konumunu, kopmuş hattı ve yardım bekleyen kişiyi 112'ye bildirdin. Hattan uzak kal ve ekiplerin yönlendirmesini bekle."
                : "112 görüşmesi tamamlandı. Yanlış son yanıt için puan düşürüldü; hattan uzak kal ve ekiplerin yönlendirmesini bekle.");
            RefreshHud();
        }
        else if (completedMode == FloodDialogueMode.EmergencyCall)
        {
            completedTarget.CompleteAction();
            floodAfterIndex++;
            bootstrap.ShowNotice(answerCorrect
                ? "112'ye konum ve kişi bilgilerini ilettin. Talimatları bekle."
                : "112 görüşmesi tamamlandı. Yanlış son yanıt için puan düşürüldü; güvenli alanda kal ve talimatları bekle.");
            if (floodAfterIndex >= floodAfterTasks.Count) FinishScenario();
            RefreshHud();
        }
        else
            CompleteFloodAfterTask(completedTarget,
                "Resmî duyuruyu okudun; güvenli alanda kalma talimatını onayladın. +75 puan.");
    }

    private void CompleteFloodAfterTask(PrototypeInteractable target, string notice)
    {
        target.CompleteAction();
        Score += 75;
        floodAfterIndex++;
        bootstrap.ShowNotice(notice);
        if (floodAfterIndex >= floodAfterTasks.Count)
            FinishScenario();
        RefreshHud();
    }

    private void InteractWithDisasterBag(PrototypeInteractable target)
    {
        if (CurrentPhase != Phase.Preparation || CurrentPreparationTarget != target)
        {
            PrototypeInteractable active = CurrentPreparationTarget;
            bootstrap.ShowNotice(active != null
                ? "Önce aktif görevi tamamla: " + active.ActionName
                : "Hazırlık görevleri tamamlandı.");
            return;
        }

        if (!disasterBagOpen)
        {
            disasterBagOpen = true;
            target.SetBagOpenVisual(true);
            PrototypeAudio.PlayBagOpen();
            bootstrap.ShowNotice("Çantayı açtın. Evin içindeki 6 eşyayı bulup teker teker çantaya koy.");
            RefreshHud();
            return;
        }

        if (heldBagItem == null)
        {
            if (!CorePreparationTasksComplete())
            {
                bootstrap.ShowNotice("Önce diğer hazırlık görevlerini tamamla.");
                return;
            }

            disasterBagOpen = false;
            target.SetBagOpenVisual(false);
            PrototypeAudio.PlayBagClose();
            bagTaskSkipped = true;
            bootstrap.ShowNotice("Çanta bonus görevini atladın. Deprem 5 saniye içinde başlayacak.");
            RefreshHud();
            StartPreparationCountdown();
            return;
        }

        Vector3[] bagSlots =
        {
            new Vector3(-0.23f, 0.37f, -0.10f), new Vector3(0f, 0.37f, -0.10f), new Vector3(0.23f, 0.37f, -0.10f),
            new Vector3(-0.23f, 0.37f, 0.10f), new Vector3(0f, 0.37f, 0.10f), new Vector3(0.23f, 0.37f, 0.10f)
        };
        player.ReleaseBagItem(heldBagItem);
        heldBagItem.PackBagItem(disasterBag.BagContentsRoot, bagSlots[baggedItemCount], 0.14f);
        PrototypeAudio.PlayBagStore();
        heldBagItem = null;
        baggedItemCount++;

        if (baggedItemCount >= RequiredBagItemCount)
        {
            target.SetBagOpenVisual(false);
            target.CompleteAction();
            PrototypeAudio.PlayBagClose();
            PrototypeAudio.PlayTaskComplete();
            Score += 75;
            bootstrap.ShowNotice("Çanta hazırlandı. +75 ek puan.");
        }
        else
        {
            bootstrap.ShowNotice("Eşya çantaya kondu. " + baggedItemCount + "/" + RequiredBagItemCount);
        }

        RefreshHud();
        if (PreparationComplete())
            StartPreparationCountdown();
    }

    private void InteractWithBagItem(PrototypeInteractable item)
    {
        if (CurrentPhase != Phase.Preparation || CurrentPreparationTarget != disasterBag)
        {
            PrototypeInteractable active = CurrentPreparationTarget;
            bootstrap.ShowNotice(active != null
                ? "Önce aktif hazırlık görevini tamamla: " + active.ActionName
                : "Hazırlık görevleri tamamlandı.");
            return;
        }

        if (!disasterBagOpen)
        {
            bootstrap.ShowNotice("Önce koltuğun üzerindeki afet çantasını aç.");
            return;
        }

        if (heldBagItem != null)
        {
            bootstrap.ShowNotice("Önce elindekini çantaya koy.");
            return;
        }

        heldBagItem = item;
        player.HoldBagItem(item);
        PrototypeAudio.PlayItemPickup();
        bootstrap.ShowNotice("Eşyayı aldın. Çantaya dönüp " + PrototypeKeyBindings.GetInteractOrMouseAction() + " içine koy.");
        RefreshHud();
    }

    private void StartPreparationCountdown()
    {
        if (preparationCountdownStarted || !PreparationComplete())
            return;

        preparationCountdownStarted = true;
        preparationCountdownRemaining = PreparationCountdownDuration;
        lastFloodCountdownDisplayed = floodScenario || landslideScenario || avalancheScenario || wildfireScenario || stormScenario || tornadoScenario
            ? Mathf.CeilToInt(preparationCountdownRemaining) : -1;
        bootstrap.ShowNotice(avalancheScenario
            ? "Çığ uyarısı verildi. Dağ evinin içindeki güvenli alanda kal; çığ 5 saniye içinde hareket edecek."
            : tornadoScenario
            ? "Hortum uyarısı verildi! Güvenli odada kalmaya hazır ol; hortum 5 saniye içinde yaklaşacak."
            : stormScenario
            ? "Fırtına uyarısı başladı. Dışarıdaki eşyaları güvene al ve panjurları kapat; 5 saniye içinde fırtına başlayacak."
            : wildfireScenario
            ? "İhbar alındı. Tahliye tatbikatı 5 saniye içinde başlayacak."
            : landslideScenario
            ? "Hazırlık tamamlandı. Heyelan senaryosu yaklaşık 5 saniye içinde başlayacak."
            : floodScenario
                ? "Hazırlık tamamlandı. Sel suyu yaklaşık 5 saniye içinde yükselmeye başlayacak."
                : GameManager.Instance != null && GameManager.Instance.SelectedDisaster == GameManager.DisasterType.Avalanche
                    ? "Hazırlık tamamlandı. Çığ yaklaşık 5 saniye içinde başlayacak."
                    : "Hazırlık tamamlandı. Deprem yaklaşık 5 saniye içinde başlayacak.");
        RefreshHud();
    }

    private bool CorePreparationTasksComplete()
    {
        if (landslideScenario)
            return landslidePreparationTasks.Count > 0
                && landslidePreparationIndex >= landslidePreparationTasks.Count;

        if (avalancheScenario)
            return avalanchePreparationIndex >= AvalanchePreparationStageCount;

        if (wildfireScenario)
            return wildfirePreparationTasks.Count > 0
                && wildfirePreparationIndex >= wildfirePreparationTasks.Count;

        if (stormScenario)
            return stormPreparationTasks.Count > 0
                && stormPreparationIndex >= stormPreparationTasks.Count;
        if (tornadoScenario)
            return tornadoPreparationTasks.Count > 0 && tornadoPreparationIndex >= tornadoPreparationTasks.Count;

        if (preparationTasks.Count == 0)
            return false;

        for (int i = 0; i < preparationTasks.Count; i++)
        {
            PrototypeInteractable task = preparationTasks[i];
            if (task != null && task.Action != PrototypeAction.PrepareDisasterBag && !task.IsComplete)
                return false;
        }
        return true;
    }

    public bool PreparationComplete()
    {
        if (landslideScenario)
            return CorePreparationTasksComplete();
        if (avalancheScenario)
            return CorePreparationTasksComplete();
        if (wildfireScenario)
            return CorePreparationTasksComplete();
        if (stormScenario)
            return stormPreparationTasks.Count > 0
                && stormPreparationIndex >= stormPreparationTasks.Count;
        if (tornadoScenario)
            return CorePreparationTasksComplete();
        if (floodScenario)
            return floodPreparationTasks.Count > 0 && floodPreparationIndex >= floodPreparationTasks.Count;
        return CorePreparationTasksComplete()
            && (bagTaskSkipped || (disasterBag != null && disasterBag.IsComplete));
    }

    public void StartEarthquake()
    {
        if (!PreparationComplete() || CurrentPhase != Phase.Preparation)
        {
            bootstrap.ShowNotice("Önce tüm hazırlık görevlerini tamamla.");
            return;
        }

        if (floodScenario)
        {
            StartFlooding();
            return;
        }

        if (landslideScenario)
        {
            StartLandslide();
            return;
        }

        if (avalancheScenario)
        {
            StartAvalanche();
            return;
        }

        if (wildfireScenario)
        {
            StartWildfire();
            return;
        }

        if (stormScenario)
        {
            StartStorm();
            return;
        }
        if (tornadoScenario)
        {
            StartTornado();
            return;
        }

        CurrentPhase = Phase.Shaking;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        quakeTimer = 0f;
        holdTimer = 0f;
        safeActionComplete = false;
        bootstrap.SetHoldZoneVisible(true);
        GameManager.Instance?.StartScenario();

        foreach (KeyValuePair<Rigidbody, PrototypeInteractable> pair in furniture)
        {
            if (pair.Key == null || (pair.Value != null && pair.Value.IsComplete))
                continue;

            pair.Key.isKinematic = false;
            pair.Key.AddTorque(Random.insideUnitSphere * 3.5f, ForceMode.Impulse);
            pair.Key.AddForce(new Vector3(Random.Range(-1.5f, 1.5f), 0.2f, Random.Range(-1f, 1f)), ForceMode.Impulse);
        }

        foreach (Rigidbody body in looseObjects)
        {
            if (body == null)
                continue;
            body.isKinematic = false;
            body.AddForce(new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.5f, 1.2f), Random.Range(-1.2f, 1.2f)), ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * 2.5f, ForceMode.Impulse);
        }

        bootstrap.ShowNotice("Deprem başladı. Çıkışa koşma. Yeşil güvenli alanın içine girip " + PrototypeKeyBindings.GetInteractOrMouseAction() + " tutun; merkeze yerleşeceksin.");
        RefreshHud();
    }

    private void StartLandslide()
    {
        CurrentPhase = Phase.Landslide;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        landslideTimer = 0f;
        landslideEvacuated = false;
        landslideWrongDirectionWarned = false;
        landslideCallActive = false;
        landslideStartPosition = player != null ? player.transform.position : Vector3.zero;
        GameManager.Instance?.StartScenario();
        bootstrap.BeginLandslideVisual();
        bootstrap.ShowNotice("Heyelan başladı! Yamaçtan yana, hareket yönüne dik kaç. Vadiden aşağı veya akış hattına doğru koşma; yeşil güvenli alana ulaş.");
        RefreshHud();
    }

    private void StartAvalanche()
    {
        CurrentPhase = Phase.Avalanche;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        avalancheTimer = 0f;
        avalancheShelterAwarded = false;
        avalancheOutsideWarningShown = false;
        GameManager.Instance?.StartScenario();
        bootstrap.BeginAvalancheVisual();
        PrototypeAudio.PlayAvalanche();
        bootstrap.ShowNotice("Çığ başladı! Dağ evinin içinde, pencerelerden ve dış duvarlardan uzakta kal; akış durana kadar dışarı çıkma.");
        RefreshHud();
    }

    private void StartWildfire()
    {
        CurrentPhase = Phase.Wildfire;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        wildfireTimer = 0f;
        wildfireSafeHoldTimer = 0f;
        wildfireEvacuated = false;
        wildfireSafeBonusAwarded = false;
        GameManager.Instance?.StartScenario();
        bootstrap.BeginWildfireVisual();
        bootstrap.ShowNotice("Orman yangını başladı. Alevlere yaklaşma veya söndürmeye çalışma; açık tahliye patikasından yeşil fenerli toplanma alanına git.");
        RefreshHud();
    }

    private void StartStorm()
    {
        CurrentPhase = Phase.Storm;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        stormTimer = 0f;
        stormGustTimer = StormGustInterval;
        stormSheltered = false;
        stormWasSheltered = false;
        stormShelterAwarded = false;
        GameManager.Instance?.StartScenario();
        foreach (PrototypeInteractable task in stormPreparationTasks)
            if (task != null) task.SetGuidance(false);
        bootstrap.BeginStormVisual();
        PrototypeAudio.SetStormRain(true, stormDoor != null && stormDoor.IsStormDoorOpen);
        bootstrap.SetStormDoorExposureVisual(stormDoor != null && stormDoor.IsStormDoorOpen);
        bootstrap.ShowNotice("Fırtına başladı! Ağaçlardan, pencerelerden ve direklerden uzaklaş. En yakın sağlam binanın penceresiz iç bölümüne gir ve fırtına boyunca dışarı çıkma.");
        RefreshHud();
    }

    private void StartTornado()
    {
        CurrentPhase = Phase.Tornado;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        tornadoTimer = 0f;
        tornadoHazardObserved = false;
        tornadoDepartureTimer = 0f;
        tornadoDepartureStarted = false;
        tornadoShelterHold = 0f;
        tornadoSheltered = false;
        tornadoShelterAwarded = false;
        foreach (PrototypeInteractable task in tornadoPreparationTasks)
            if (task != null) task.SetGuidance(false);
        GameManager.Instance?.StartScenario();
        bootstrap.BeginTornadoVisual();
        PrototypeAudio.SetTornadoWind(0f);
        bootstrap.ShowNotice("HORTUM UYARISI – GÜVENLİ ALANA GEÇİN! Hortum mahalle yolunu geçecek. Pencerelerden uzak iç bölüme gir, başını koru ve resmî güvenli uyarısına kadar çıkma.");
        RefreshHud();
    }

    private void UpdateTornado()
    {
        if (CurrentPhase != Phase.Tornado) return;
        tornadoTimer += Time.deltaTime;
        bool insideRoom = IsPlayerInTornadoShelter();
        bool doorClosed = tornadoSafeRoomDoor == null || !tornadoSafeRoomDoor.IsTornadoDoorOpen;
        bool inside = insideRoom && doorClosed;
        float windProgress = Mathf.Clamp01(tornadoTimer / TornadoDuration);
        float windStrength = tornadoTimer < TornadoDuration
            ? Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tornadoTimer / 4.5f)))
            : Mathf.Lerp(1f, 0f, Mathf.Clamp01(tornadoDepartureTimer / TornadoDepartureDuration));
        PrototypeAudio.SetTornadoWind(windStrength * (inside ? 0.38f : 1f));

        if (!tornadoDepartureStarted)
            bootstrap.UpdateTornadoVisual(tornadoTimer, TornadoDuration);
        else
        {
            tornadoDepartureTimer += Time.deltaTime;
            bootstrap.UpdateTornadoDeparture(tornadoDepartureTimer, TornadoDepartureDuration);
        }

        if (inside)
        {
            tornadoShelterHold += Time.deltaTime;
            if (!tornadoShelterAwarded && tornadoShelterHold >= TornadoShelterRequired)
            {
                tornadoSheltered = true;
                tornadoShelterAwarded = true;
                Score += 150;
                PrototypeAudio.PlayTaskComplete();
                bootstrap.ShowNotice("Güvenli odada korunuyorsun. Hortum geçene ve resmî uyarı gelene kadar içeride kal. +150 puan.");
            }
        }
        else
        {
            tornadoShelterHold = 0f;
            tornadoSheltered = false;
            // Wind can push the player toward the room only while outside its walls.
            // An open door still blocks the shelter award, but should not move someone
            // who has already reached the protected room interior.
            if (!insideRoom && !tornadoShelterAwarded && player != null)
            {
                Vector3 toward = (tornadoShelterCenter - player.transform.position).normalized;
                player.ApplyStormWind(toward * Time.deltaTime * Mathf.Lerp(0.28f, 1.15f, windProgress));
                player.SetShake(Mathf.Lerp(0.004f, 0.016f, windProgress));
            }
        }

        if (!tornadoDepartureStarted && tornadoTimer >= TornadoDuration)
        {
            if (!tornadoShelterAwarded || !inside)
            {
                FailTornadoScenario("Hortum geçene kadar güvenli iç bölümde kalınamadı.");
                return;
            }
            tornadoDepartureStarted = true;
            tornadoDepartureTimer = 0f;
            bootstrap.BeginTornadoDeparture();
            bootstrap.ShowNotice("Hortum mahalle yolundan uzaklaşıyor. Güvenli odada kal; ortam sakinleşene kadar çıkma.");
            RefreshHud();
        }

        if (tornadoDepartureStarted && tornadoDepartureTimer >= TornadoDepartureDuration)
        {
            if (!tornadoShelterAwarded || !inside)
            {
                FailTornadoScenario("Resmî güvenli uyarısından önce güvenli odadan çıkıldı.");
                return;
            }
            player?.SetShake(0f);
            PrototypeAudio.SetTornadoWind(0f);
            CurrentPhase = Phase.Aftershock;
            bootstrap.EndTornadoVisual();
            Score += 25;
            bootstrap.ShowNotice("HORTUM GEÇTİ — resmî güvenli uyarısı verildi. Dışarı çıkmadan önce çevre tehlikelerini kontrol et.");
            RefreshHud();
            return;
        }
        if (Time.frameCount % 8 == 0) RefreshHud();
    }

    private void FailTornadoScenario(string reason)
    {
        if (CurrentPhase == Phase.Completed) return;
        CurrentPhase = Phase.Completed;
        PrototypeAudio.SetTornadoWind(0f);
        bootstrap.EndTornadoVisual();
        player?.SetShake(0f);
        GameManager.Instance?.ShowResults();
        bootstrap.ShowResults(Score, "Hortum tatbikatı başarısız oldu. " + reason + " Uyarı sırasında penceresiz iç odaya sığın ve hortum geçene kadar orada kal.", "HORTUMDA GÜVENLİ ALANA SIĞINILAMADI");
    }

    private void UpdateStorm()
    {
        if (CurrentPhase != Phase.Storm)
        {
            // The wind ends before water that entered through an open door may have
            // fully drained. Keep advancing the shoreline during the after-storm phase.
            if (CurrentPhase == Phase.Aftershock)
                bootstrap.SetStormDoorExposureVisual(false);
            return;
        }

        stormTimer += Time.deltaTime;
        bool doorOpen = stormDoor != null && stormDoor.IsStormDoorOpen;
        bool isSheltered = IsPlayerInStormShelter() && !doorOpen;
        bootstrap.UpdateStormVisual(stormTimer, isSheltered);
        PrototypeAudio.SetStormRain(true, doorOpen);
        bootstrap.SetStormDoorExposureVisual(doorOpen);
        bool isInsideHouse = IsPlayerInsideStormHouse();
        if (isSheltered)
        {
            if (!stormShelterAwarded)
            {
                stormShelterAwarded = true;
                Score += 160;
                PrototypeAudio.PlayTaskComplete();
                bootstrap.ShowNotice("Pencerelerden uzaktaki sağlam iç odaya sığındın. Fırtına dinene kadar içeride kal. +160 puan.");
            }
            stormSheltered = true;
            stormWasSheltered = true;
        }
        else
        {
            if (stormWasSheltered)
            {
                stormWasSheltered = false;
                stormSheltered = false;
                if (!isInsideHouse || doorOpen)
                {
                    Score = Mathf.Max(0, Score - 35);
                    bootstrap.ShowNotice(doorOpen
                        ? "Kapıyı açık bıraktığın için yağmur suyu içeri yayıldı; iç oda güvenli değil. Kapat. -35 puan."
                        : "Fırtına sürerken güvenli alanın dışına çıktın. Hemen sağlam binanın içine dön. -35 puan.");
                }
            }

            if (!isInsideHouse || doorOpen)
            {
                float gustEnvelope = 0.30f + 0.70f * Mathf.Max(0f, Mathf.Sin(stormTimer * 1.75f));
                if (doorOpen)
                    gustEnvelope *= 0.72f;
                Vector3 wind = doorOpen
                    ? new Vector3(0.28f, 0f, 1f).normalized
                    : new Vector3(1f, 0f, 0.18f).normalized;
                if (player != null)
                {
                    float windStrength = doorOpen ? 1.35f : 0.78f;
                    player.ApplyStormWind(wind * (gustEnvelope * Time.deltaTime * windStrength));
                    player.SetShake(gustEnvelope * (doorOpen ? 0.012f : 0.004f));
                }
                stormGustTimer -= Time.deltaTime;
                if (stormGustTimer <= 0f)
                {
                    stormGustTimer = StormGustInterval + Mathf.Sin(stormTimer * 0.7f) * 0.8f;
                    bootstrap.ShowNotice(doorOpen
                        ? "Kapı açık: rüzgâr içeri vuruyor, su eşikten zemine yayılıyor. Kapıyı kapatıp pencerelerden uzak dur."
                        : "Kuvvetli rüzgâr açık alanda dengenizi bozuyor. Sağlam binanın içine sığın.");
                }
            }
            else
            {
                player?.SetShake(0f);
                stormGustTimer = StormGustInterval;
            }
        }

        if (stormTimer >= StormDuration)
        {
            if (!stormSheltered || !IsPlayerInStormShelter() || (stormDoor != null && stormDoor.IsStormDoorOpen))
            {
                FailStormScenario("Fırtına dinene kadar sağlam yapının içinde ve pencerelerden uzakta kalınamadı.");
                return;
            }

            CurrentPhase = Phase.Aftershock;
            bootstrap.EndStormVisual();
            bootstrap.ShowNotice("Fırtına zayıfladı. Dışarı çıkma; iç odadaki acil telefondan 112'ye kopmuş hattı ve konumunu bildir.");
            RefreshHud();
            return;
        }

        if (Time.frameCount % 8 == 0)
            RefreshHud();
    }

    private bool IsPlayerInStormShelter()
    {
        if (player == null)
            return false;
        Vector3 offset = player.transform.position - stormShelterCenter;
        return Mathf.Abs(offset.x) <= 3.65f && Mathf.Abs(offset.z) <= 3.65f;
    }

    private bool IsPlayerInTornadoShelter()
    {
        if (player == null)
            return false;
        Vector3 offset = player.transform.position - tornadoShelterCenter;
        return Mathf.Abs(offset.x) <= 3.80f && Mathf.Abs(offset.z) <= 2.00f
            && player.transform.position.y > -0.2f && player.transform.position.y < 2.2f;
    }

    private void UpdateTornadoSafeRoomPreparation()
    {
        if (tornadoPreparationIndex != 2 || tornadoSafeRoomTask == null)
        {
            tornadoSafeRoomPreparationHold = 0f;
            return;
        }

        bool inside = IsPlayerInTornadoShelter();
        bool doorClosed = tornadoSafeRoomDoor == null || !tornadoSafeRoomDoor.IsTornadoDoorOpen;
        if (!inside || !doorClosed)
        {
            tornadoSafeRoomPreparationHold = 0f;
            return;
        }

        tornadoSafeRoomPreparationHold += Time.deltaTime;
        if (tornadoSafeRoomPreparationHold < TornadoSafeRoomPreparationRequired)
        {
            if (Time.frameCount % 10 == 0)
                RefreshHud();
            return;
        }

        tornadoSafeRoomTask.CompleteAction();
        tornadoPreparationIndex++;
        tornadoSafeRoomPreparationHold = 0f;
        Score += 60;
        PrototypeAudio.PlayTaskComplete();
        bootstrap.ShowNotice("Penceresiz güvenli odada kaldın ve kapıyı kapattın. Hazırlık tamamlandı. +60 puan.");
        if (PreparationComplete())
            StartPreparationCountdown();
        RefreshHud();
    }

    private bool IsPlayerInsideStormHouse()
    {
        if (player == null)
            return false;
        Vector3 position = player.transform.position;
        return Mathf.Abs(position.x) <= 4.7f && position.z >= -1.75f && position.z <= 7.75f;
    }

    private void FailStormScenario(string reason)
    {
        if (CurrentPhase == Phase.Completed)
            return;
        CurrentPhase = Phase.Completed;
        bootstrap.EndStormVisual();
        GameManager.Instance?.ShowResults();
        ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.SelectedProvince : null;
        bootstrap.ShowResults(Score,
            (province != null ? province.name + " fırtına tatbikatı başarısız oldu. " : "Fırtına tatbikatı başarısız oldu. ")
                + reason + " Fırtına uyarısında sağlam binanın içine daha erken sığınarak tekrar dene.", "FIRTINADA GÜVENLİ ALANA SIĞINILAMADI");
    }

    private void UpdateWildfire()
    {
        if (CurrentPhase != Phase.Wildfire)
            return;

        wildfireTimer += Time.deltaTime;
        bootstrap.UpdateWildfireVisual(wildfireTimer);
        if (player != null)
        {
            Vector3 position = player.transform.position;
            Vector3 offset = position - wildfireSafeCenter;
            bool inSafeClearing = Mathf.Abs(offset.x) <= 4.4f && Mathf.Abs(offset.z) <= 4.4f
                && position.y >= wildfireSafeCenter.y - 0.35f;
            if (inSafeClearing)
            {
                if (!wildfireEvacuated)
                {
                    wildfireEvacuated = true;
                    wildfireSafeHoldTimer = 0f;
                    if (!wildfireSafeBonusAwarded)
                    {
                        wildfireSafeBonusAwarded = true;
                        Score += 150;
                        PrototypeAudio.PlayTaskComplete();
                        bootstrap.ShowNotice("Açık toplanma alanına ulaştın. Burada kal, yangın bölgesine geri dönme ve ekiplerin yönlendirmesini bekle. +150 puan.");
                    }
                    else
                    {
                        bootstrap.ShowNotice("Güvenli alana geri döndün. Üç saniye boyunca burada kal ve ekiplerin yönlendirmesini bekle.");
                    }
                }
                wildfireSafeHoldTimer += Time.deltaTime;
                if (wildfireSafeHoldTimer >= WildfireSafeHoldDuration)
                {
                    CurrentPhase = Phase.Aftershock;
                    FinishScenario();
                    return;
                }
            }
            else if (wildfireEvacuated)
            {
                wildfireEvacuated = false;
                wildfireSafeHoldTimer = 0f;
                bootstrap.ShowNotice("Güvenli alandan çıktın. Yeşil sınırın içine dön ve orman tarafına yaklaşma.");
            }

            float fireEdge = -13f + Mathf.Clamp(Mathf.Floor(wildfireTimer / 4.8f), 0f, 3f) * 4.4f;
            if (position.x < 8.5f && position.z < fireEdge + 1.8f && position.z > -16f)
            {
                FailWildfireScenario("Alev cephesinin ilerlediği orman koridorunda kaldın.");
                return;
            }
        }

        if (wildfireTimer >= WildfireRunDuration)
        {
            FailWildfireScenario("Alevler tahliye patikasına ulaştı; güvenli toplanma alanına zamanında çıkılamadı.");
            return;
        }
        if (Time.frameCount % 10 == 0)
            RefreshHud();
    }

    private void FailWildfireScenario(string reason)
    {
        if (CurrentPhase == Phase.Completed)
            return;
        CurrentPhase = Phase.Completed;
        GameManager.Instance?.ShowResults();
        ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.SelectedProvince : null;
        bootstrap.ShowResults(Score,
            (province != null ? province.name + " orman yangını tatbikatı başarısız oldu. " : "Orman yangını tatbikatı başarısız oldu. ")
                + reason + " Tahliye yolunu daha erken kullanarak tekrar dene.", "GÜVENLİ ALANA ULAŞILAMADI");
    }

    private void StartFlooding()
    {
        CurrentPhase = Phase.Flooding;
        preparationCountdownStarted = false;
        preparationCountdownRemaining = 0f;
        floodTimer = 0f;
        floodWaterContactNotified = false;
        floodEvacuated = false;
        floodEvacuationScoreAwarded = false;
        floodDrowningTimer = 0f;
        floodDrowningStarted = false;
        if (floodWater != null)
        {
            floodWater.gameObject.SetActive(true);
            Transform visualSurface = floodWater.Find("Yükselen Sel Suyu Görsel Yüzeyi");
            if (visualSurface != null)
            {
                Vector3 visualPosition = visualSurface.localPosition;
                visualPosition.y = 0f;
                visualSurface.localPosition = visualPosition;
                visualSurface.gameObject.SetActive(true);
            }
        }
        GameManager.Instance?.StartScenario();
        bootstrap.ShowNotice("Sel başladı. Yeşil çizgiyi takip edip merdivenlerden üst kata çık. Üst katın herhangi bir bölümünde, su tamamen çekilene ve resmî uyarı gelene kadar kal.");
        RefreshHud();
    }

    public void TryStartTableHold()
    {
        if (!IsShaking || player == null || player.IsHoldingTable)
            return;

        if (!player.IsInSafeZone(HoldZonePosition, HoldZoneRadius))
        {
            Vector3 offset = player.transform.position - HoldZonePosition;
            offset.y = 0f;
            string message = offset.magnitude < 2.6f
                ? "Yeşil güvenli alanın içine gir, sonra " + PrototypeKeyBindings.GetInteractOrMouseAction() + " tutun."
                : "Sağlam masanın önündeki yeşil güvenli alana yaklaş.";
            bootstrap.ShowNotice(message);
            return;
        }

        holdTimer = 0f;
        player.BeginTableHold(HoldZonePosition, safeTablePosition);
        PrototypeAudio.PlayHoldStart();
        bootstrap.ShowNotice("Güvenli alana geçtin ve masaya tutunuyorsun; sarsıntı boyunca burada kal.");
        RefreshHud();
    }
    public void CancelTableHold(string message)
    {
        if (player == null || !player.IsHoldingTable)
            return;

        player.EndTableHold();
        PrototypeAudio.PlayCrouch();
        if (!safeActionComplete)
            holdTimer = 0f;
        bootstrap.ShowNotice(message);
        RefreshHud();
    }


    public void RegisterHoldInput()
    {
        if (!IsShaking || player == null)
            return;

        if (!player.IsHoldingTable || !player.IsCrouched
            || !player.IsInSafeZone(HoldZonePosition, HoldZoneRadius))
        {
            if (!safeActionComplete)
                holdTimer = 0f;


            return;
        }

        if (!player.IsHoldPoseAligned)
        {

            return;
        }

        holdTimer = Mathf.Min(RequiredHoldDuration, holdTimer + Time.deltaTime);


        if (!safeActionComplete && holdTimer >= RequiredHoldDuration)
        {
            safeActionComplete = true;
            Score += 100;
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice("Doğru: güvenli alanda çöktün ve masaya tutunarak pozisyonunu korudun.");
            RefreshHud();
        }
    }


    private void Update()
    {
        if (tornadoScenario && CurrentPhase == Phase.Preparation && !preparationCountdownStarted)
            UpdateTornadoSafeRoomPreparation();
        if (avalancheScenario && CurrentPhase == Phase.Preparation && !preparationCountdownStarted)
        {
            UpdateAvalanchePreparation();
            if (!preparationCountdownStarted && Time.frameCount % 10 == 0)
                RefreshHud();
        }

        if (CurrentPhase == Phase.Preparation && preparationCountdownStarted)
        {
            preparationCountdownRemaining = Mathf.Max(0f, preparationCountdownRemaining - Time.deltaTime);
            if (floodScenario || landslideScenario || avalancheScenario || wildfireScenario || stormScenario || tornadoScenario)
            {
                int displayedCountdown = Mathf.CeilToInt(preparationCountdownRemaining);
                if (displayedCountdown > 0 && displayedCountdown != lastFloodCountdownDisplayed)
                {
                    lastFloodCountdownDisplayed = displayedCountdown;
                    bootstrap.ShowNotice(avalancheScenario
                        ? "Çığ " + displayedCountdown + " saniye içinde hareket edecek. Dağ evinin içindeki güvenli alanda kal."
                        : tornadoScenario
                        ? "Hortum " + displayedCountdown + " saniye içinde yaklaşacak. Eşyaları güvene alıp penceresiz odaya geç."
                        : stormScenario
                        ? "Fırtına " + displayedCountdown + " saniye içinde başlayacak. Sağlam binanın iç odasına sığınmaya hazır ol."
                        : wildfireScenario
                        ? "Tahliye tatbikatı " + displayedCountdown + " saniye içinde başlayacak."
                        : landslideScenario
                        ? "Hazırlık tamamlandı. Heyelan senaryosu " + displayedCountdown + " saniye içinde başlayacak."
                        : "Hazırlık tamamlandı. Sel suyu yaklaşık " + displayedCountdown
                            + " saniye içinde yükselmeye başlayacak.");
                }
            }
            if (preparationCountdownRemaining <= 0f)
            {
                StartEarthquake();
                return;
            }
            if (Time.frameCount % 10 == 0)
                RefreshHud();
            return;
        }

        if (IsTrapped)
        {
            ReadTrappedAnswer();
            return;
        }

        if (landslideScenario)
        {
            UpdateLandslide();
            return;
        }

        if (avalancheScenario)
        {
            UpdateAvalanche();
            return;
        }

        if (wildfireScenario)
        {
            UpdateWildfire();
            return;
        }

        if (stormScenario)
        {
            UpdateStorm();
            return;
        }

        if (tornadoScenario)
        {
            UpdateTornado();
            return;
        }

        if (floodScenario)
        {
            UpdateFlood();
            return;
        }

        if (IsShaking)
        {
            quakeTimer += Time.deltaTime;
            player.SetShake(0.014f + Mathf.Sin(quakeTimer * 2.1f) * 0.003f);
            if (quakeTimer >= QuakeDuration)
                EndEarthquake();
            else if (Time.frameCount % 10 == 0)
                RefreshHud();
        }
        else if (IsPostQuake && player != null)
        {
            Vector3 position = player.transform.position;
            if (position.x < -8.4f && position.z > -4.2f && position.z < -0.4f)
            {
                if (!gasValveClosed || !windowsOpened)
                {
                    if (!exitHintShown)
                    {
                        exitHintShown = true;
                        string missing = !gasValveClosed && !windowsOpened
                            ? "gaz vanasını kapatıp pencereyi aç"
                            : (!gasValveClosed ? "gaz vanasını kapat" : "pencereyi aç");
                        bootstrap.ShowNotice("Tatbikatta gaz kokusu var. Önce " + missing + "; elektrik düğmelerine dokunmadan çık.");
                    }
                }
                else if (!exitDoorOpened)
                {
                    if (!exitHintShown)
                    {
                        exitHintShown = true;
                        bootstrap.ShowNotice("Kapı kapalı. Giriş kapısına dönüp " + PrototypeKeyBindings.GetInteractOrMouseAction() + " aç.");
                    }
                }
                else if (position.x < -10.0f)
                {
                    FinishScenario();
                }
            }
        }
    }

    private void UpdateAvalanchePreparation()
    {
        if (player == null || preparationCountdownStarted)
            return;

        if (avalanchePreparationIndex < avalancheEvidenceTasks.Count)
        {
            UpdateAvalancheEvidenceInspection();
            return;
        }

        if (avalanchePreparationIndex == 2 && IsPlayerInAvalancheShelter())
        {
            avalanchePreparationIndex = AvalanchePreparationStageCount;
            Score += 80;
            PrototypeAudio.PlayTaskComplete();
            bootstrap.ShowNotice("Doğrudan dağ evine girip kapalı güvenli alana ulaştın. Yamaçlardan uzak dur. +80 puan.");
            StartPreparationCountdown();
            RefreshHud();
        }
    }

    private void UpdateAvalancheEvidenceInspection()
    {
        if (avalanchePreparationIndex >= avalancheEvidenceTasks.Count)
            return;

        PrototypeInteractable evidence = avalancheEvidenceTasks[avalanchePreparationIndex];
        Keyboard keyboard = Keyboard.current;
        Key interactKey = PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.Interact);
        bool holdingInspect = (keyboard != null && interactKey != Key.None && keyboard[interactKey].isPressed)
            || (Mouse.current != null && Mouse.current.leftButton.isPressed);
        bool inRange = evidence != null && IsPlayerNearAvalanchePoint(evidence.transform.position,
            AvalancheEvidenceDiscoveryRadius);
        bool aimedAtEvidence = holdingInspect && inRange && IsAimingAtAvalancheEvidence(evidence);
        if (!aimedAtEvidence)
        {
            avalancheEvidenceHoldTask = null;
            avalancheEvidenceHoldTimer = 0f;
            return;
        }

        if (avalancheEvidenceHoldTask != evidence)
        {
            avalancheEvidenceHoldTask = evidence;
            avalancheEvidenceHoldTimer = 0f;
        }
        avalancheEvidenceHoldTimer += Time.deltaTime;
        if (Time.frameCount % 8 == 0)
            RefreshHud();
        if (avalancheEvidenceHoldTimer < AvalancheEvidenceHoldDuration)
            return;

        int inspectedIndex = avalanchePreparationIndex;
        evidence.CompleteAction();
        avalanchePreparationIndex++;
        for (int i = 0; i < avalancheEvidenceTasks.Count; i++)
            avalancheEvidenceTasks[i]?.SetGuidance(CurrentPhase == Phase.Preparation
                && i == avalanchePreparationIndex);
        avalancheEvidenceHoldTask = null;
        avalancheEvidenceHoldTimer = 0f;
        Score += 70;
        PrototypeAudio.PlayTaskComplete();
        bootstrap.ShowNotice(inspectedIndex == 0
            ? "İncelediğin taze kar çatlağı, kar tabakalarının zayıf bağlandığına işaret edebilir. Yamaca çıkmadan uzaklaş ve güvenli rotayı kullan. +70 puan."
            : "Rüzgârın yığdığı kabarık kar tabakası dengesiz yük oluşturabilir. Yamaçtan uzak kalıp doğrudan dağ evine yönel. +70 puan.");
        RefreshHud();
    }

    private bool IsAimingAtAvalancheEvidence(PrototypeInteractable expected)
    {
        Camera view = Camera.main;
        if (view == null || expected == null)
            return false;

        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, 6f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);
        float nearestDistance = float.PositiveInfinity;
        Collider nearestCollider = null;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider collider = hits[i].collider;
            if (collider == null || player != null
                && (collider.transform == player.transform || collider.transform.IsChildOf(player.transform)))
                continue;
            if (hits[i].distance < nearestDistance)
            {
                nearestDistance = hits[i].distance;
                nearestCollider = collider;
            }
        }

        return nearestCollider != null
            && nearestCollider.GetComponentInParent<PrototypeInteractable>() == expected;
    }

    private bool IsPlayerNearAvalanchePoint(Vector3 point, float radius)
    {
        if (player == null)
            return false;

        Vector3 offset = player.transform.position - point;
        offset.y = 0f;
        return offset.sqrMagnitude <= radius * radius;
    }

    private void UpdateLandslide()
    {
        if (CurrentPhase != Phase.Landslide)
            return;

        landslideTimer += Time.deltaTime;
        bootstrap.UpdateLandslideVisual(landslideTimer);
        if (player != null)
        {
            Vector3 movement = player.transform.position - landslideStartPosition;
            movement.y = 0f;
            if (!landslideWrongDirectionWarned && movement.z > 1.35f && Mathf.Abs(movement.x) < 1.2f)
            {
                landslideWrongDirectionWarned = true;
                Score = Mathf.Max(0, Score - 50);
                PrototypeAudio.PlayAnswerWrong();
                bootstrap.ShowNotice("Yanlış yön: yokuş aşağı/vadi boyunca kaçmak akış hattına sokabilir. Hareket yönüne dik biçimde sağa veya sola kaç! -50 puan.");
            }
            if (IsPlayerInLandslideSafeZone() && !landslideEvacuated)
            {
                landslideEvacuated = true;
                Score += 150;
                PrototypeAudio.PlayTaskComplete();
                bootstrap.ShowNotice("Akış hattının dışındaki güvenli çayıra ulaştın. Şimdi burada kal ve heyelanın durmasını bekle. +150 puan.");
            }
        }

        if (landslideTimer >= LandslideRunDuration)
        {
            if (!landslideEvacuated || !IsPlayerInLandslideSafeZone())
            {
                FailLandslideScenario();
                return;
            }

            CurrentPhase = Phase.Aftershock;
            landslidePreparationTasks.ForEach(task => task.SetGuidance(false));
            bootstrap.ShowNotice("Kayma durdu. Güvenli alandan ayrılma. Acil çağrı cihazını kullanıp 112'ye konum ve olası mahsur kişileri bildir.");
            RefreshHud();
            return;
        }

        if (Time.frameCount % 10 == 0)
            RefreshHud();
    }

    private void UpdateAvalanche()
    {
        if (CurrentPhase != Phase.Avalanche)
            return;

        avalancheTimer += Time.deltaTime;
        bootstrap.UpdateAvalancheVisual(avalancheTimer, AvalancheRunDuration);
        bool insideShelter = IsPlayerInAvalancheShelter();
        if (player != null)
            player.SetShake(insideShelter ? 0f : 0.004f + Mathf.Sin(avalancheTimer * 2.7f) * 0.002f);

        if (insideShelter)
        {
            if (!avalancheShelterAwarded)
            {
                avalancheShelterAwarded = true;
                Score += 180;
                PrototypeAudio.PlayTaskComplete();
                bootstrap.ShowNotice("Dağ evinin içine ulaştın. Pencerelerden ve dış duvarlardan uzakta kal; çığ geçene kadar çıkma. +180 puan.");
            }
            avalancheOutsideWarningShown = false;
        }
        else if (!avalancheOutsideWarningShown && avalancheTimer > 2f)
        {
            avalancheOutsideWarningShown = true;
            Score = Mathf.Max(0, Score - 25);
            bootstrap.ShowNotice("Dışarıda kalma. Kar kütlesi yaklaşıyor; dağ evinin içine gir ve pencerelerden uzaklaş. -25 puan.");
        }

        if (avalancheTimer >= AvalancheRunDuration)
        {
            if (!insideShelter)
            {
                FailAvalancheScenario("Çığ geçene kadar dağ evinin içinde kalınamadı.");
                return;
            }

            player?.SetShake(0f);
            CurrentPhase = Phase.Aftershock;
            bootstrap.EndAvalancheVisual();
            avalancheAfterTask?.SetGuidance(true);
            bootstrap.ShowNotice("Çığ akışı durdu. Dışarı çıkma ve kar birikintilerine yaklaşma. Dağ evindeki telefondan 112'yi ara; konumu ve olası kişileri bildir.");
            RefreshHud();
            return;
        }

        if (Time.frameCount % 8 == 0)
            RefreshHud();
    }

    private bool IsPlayerInAvalancheShelter()
    {
        if (player == null)
            return false;
        Vector3 offset = player.transform.position - avalancheSafeCenter;
        // Match the cabin's actual interior footprint and include the doorway threshold.
        // The previous 2.75 x 1.75 check treated most of the cabin, especially the entry,
        // as outdoors even though the player had already crossed into the house.
        return Mathf.Abs(offset.x) <= 3.65f && Mathf.Abs(offset.z) <= 3.15f
            && player.transform.position.y >= avalancheSafeCenter.y - 0.3f
            && player.transform.position.y <= avalancheSafeCenter.y + 2.3f;
    }

    private void FailAvalancheScenario(string reason)
    {
        if (CurrentPhase == Phase.Completed)
            return;
        CurrentPhase = Phase.Completed;
        player?.SetShake(0f);
        bootstrap.EndAvalancheVisual();
        GameManager.Instance?.ShowResults();
        ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.SelectedProvince : null;
        bootstrap.ShowResults(Score,
            (province != null ? province.name + " çığ tatbikatı başarısız oldu. " : "Çığ tatbikatı başarısız oldu. ")
                + reason + " Tehlikeli yamaçtan uzaklaşıp kapalı güvenli alana daha erken geçerek tekrar dene.",
            "ÇIĞ SIRASINDA GÜVENLİ ALANA ULAŞILAMADI");
    }

    private bool IsPlayerInLandslideSafeZone()
    {
        if (player == null)
            return false;
        Vector3 offset = player.transform.position - landslideSafeCenter;
        return offset.x * offset.x + offset.z * offset.z <= 3.3f * 3.3f
            && player.transform.position.y >= landslideSafeCenter.y - 0.35f;
    }

    public void RegisterLandslideImpact(float impactSpeed, Rigidbody debris)
    {
        if (!IsLandslideActive || IsPlayerInLandslideSafeZone())
            return;

        float mass = debris != null ? debris.mass : 0f;
        if (mass >= 50f || impactSpeed >= 7.5f)
        {
            FailLandslideScenario("Üzerine ağır bir kaya veya toprak kütlesi geldi. Heyelan akış alanında kalmak ölümcül olabilir.");
            return;
        }

        Score = Mathf.Max(0, Score - 75);
        PrototypeAudio.PlayAnswerWrong();
        bootstrap.ShowNotice("Küçük taş çarpması: akış hattında oyalanma, yönüne dik biçimde güvenli alana kaç. -75 puan.");
        RefreshHud();
    }

    private void FailLandslideScenario(string reason = null)
    {
        if (CurrentPhase == Phase.Completed)
            return;
        CurrentPhase = Phase.Completed;
        GameManager.Instance?.ShowResults();
        ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.SelectedProvince : null;
        string provinceName = province != null ? province.name : "Seçili il";
        bootstrap.ShowResults(Score,
            provinceName + " heyelan tatbikatı başarısız oldu. "
                + (string.IsNullOrEmpty(reason)
                    ? "Akış hattı kapanmadan güvenli yan alana ulaşılamadı."
                    : reason)
                + " Tatbikatı yeniden dene.",
            "HEYELAN ALANINDA KALDIN");
    }

    private void UpdateFlood()
    {
        if (CurrentPhase != Phase.Flooding && CurrentPhase != Phase.Aftershock)
            return;

        floodTimer += Time.deltaTime;
        if (floodWater != null)
        {
            float plateauEnd = FloodRiseDuration + FloodRecessionDelay;
            float y;
            if (floodTimer <= FloodRiseDuration)
                y = Mathf.Lerp(floodWaterStartY, floodWaterEndY, Mathf.Clamp01(floodTimer / FloodRiseDuration));
            else if (floodTimer <= plateauEnd)
                y = floodWaterEndY;
            else
                y = Mathf.Lerp(floodWaterEndY, floodWaterStartY,
                    Mathf.Clamp01((floodTimer - plateauEnd) / FloodRecessionDuration));
            Vector3 position = floodWater.position;
            position.y = y;
            floodWater.position = position;
        }

        if (IsPlayerInFloodWater && !floodWaterContactNotified)
        {
            floodWaterContactNotified = true;
            Score = Mathf.Max(0, Score - 25);
            bootstrap.ShowNotice("Sel suyuna girdin. Akıntı hareketini yavaşlatıyor. Suya karşı yüzmeye çalışma; merdivenlerden üst kata çık. -25 puan.");
            RefreshHud();
        }

        if (!floodAllClearAnnounced
            && floodTimer >= FloodRiseDuration + FloodRecessionDelay + FloodRecessionDuration)
        {
            floodAllClearAnnounced = true;
            if (!floodAllClearNoticeShown)
            {
                floodAllClearNoticeShown = true;
                bootstrap.ShowNotice("Sel suyu çekildi. Bu, yolların ve binaların güvenli olduğu anlamına gelmez; üst katta kalıp resmî duyuruyu takip et.");
            }
        }

        bool playerOnUpperFloor = IsPlayerInFloodSafeZone;
        if (playerOnUpperFloor && !floodEvacuated)
        {
            bool earnedEvacuationPoints = !floodEvacuationScoreAwarded;
            floodEvacuated = true;
            if (earnedEvacuationPoints)
            {
                floodEvacuationScoreAwarded = true;
                Score += 100;
            }
            bootstrap.ShowNotice("Üst kata çıktın. Sel tamamen çekilene ve resmî uyarı gelene kadar burada kal."
                + (earnedEvacuationPoints ? " +100 puan." : string.Empty));
            RefreshHud();
        }
        else if (!playerOnUpperFloor && floodEvacuated && !floodAllClearAnnounced)
        {
            floodEvacuated = false;
            bootstrap.ShowNotice("Sel tamamen çekilmedi. Üst kattaki herhangi bir bölüme dön ve orada kal.");
            RefreshHud();
        }

        // Use the character's body position, not the camera: the view can remain above
        // the rendered water plane while the player is still standing in the flooded room.
        if (floodTimer >= FloodRiseDuration && IsPlayerInFloodWater)
        {
            if (!floodDrowningStarted)
            {
                floodDrowningStarted = true;
                floodDrowningTimer = 0f;
                bootstrap.ShowNotice("Su en yüksek seviyede! Hâlâ suyun içindesin. 5 saniye içinde güvenli alana çık.");
                RefreshHud();
            }

            floodDrowningTimer += Time.deltaTime;
            if (floodDrowningTimer >= FloodDrowningDuration)
            {
                FailFloodScenario();
                return;
            }
        }
        else
        {
            floodDrowningStarted = false;
            floodDrowningTimer = 0f;
        }

        if (CurrentPhase == Phase.Flooding && floodTimer >= FloodRiseDuration)
        {
            CurrentPhase = Phase.Aftershock;
            bootstrap.ShowNotice(floodEvacuated
                ? "Su seviyesi sabitlendi. Güvenli alanda kal ve resmî uyarıları izle."
                : "Su yükseldi. Akıntıya girme; güvenli üst kata çıkmak için merdivenleri kullan.");
            RefreshHud();
        }
        else if (Time.frameCount % 10 == 0)
            RefreshHud();
    }

    private bool IsInFloodSafeZone(Vector3 position)
    {
        // The whole upper floor is the refuge; there is no small painted safe-zone target.
        return position.y >= floodSafeCenter.y - 0.2f;
    }

    private void FailFloodScenario()
    {
        if (CurrentPhase == Phase.Completed)
            return;

        CurrentPhase = Phase.Completed;
        string provinceName = ProvinceManager.Instance != null
            && ProvinceManager.Instance.SelectedProvince != null
            ? ProvinceManager.Instance.SelectedProvince.name
            : "Seçili il";
        GameManager.Instance?.ShowResults();
        bootstrap.ShowResults(Score,
            provinceName + " sel tatbikatı başarısız oldu. Su en yüksek seviyedeyken güvenli alana çıkılamadığı için boğulma yaşandı. İli tamamlamak için tatbikatı yeniden dene.",
            "SELDE BOĞULDUN");
    }
    private void EndEarthquake()
    {
        bool wasHoldingTable = player.IsHoldingTable;
        player.SetShake(0f);
        player.EndTableHoldSafely();
        bootstrap.SetHoldZoneVisible(false);

        float collapseChance = safeActionComplete ? 0f : CollapseChance;
        collapseOccurred = Random.value < collapseChance;
        if (collapseOccurred)
        {
            PrototypeAudio.PlayCollapse();
            CurrentPhase = Phase.Blackout;
            bootstrap.SetPlayerControls(false);
            bootstrap.ShowBlackout();
            StartCoroutine(BeginTrappedScenario());
            return;
        }

        CurrentPhase = Phase.Aftershock;
        if (!safeActionComplete)
            bootstrap.ShowNotice("Sarsıntı bitti. Güvenli bölgede çöküp masaya 5 saniye tutunma koşulunu tamamlayamadın. Puanından kesinti yapılmadı.");
        else if (wasHoldingTable)
            bootstrap.ShowNotice("Sarsıntı durdu. Masadan uzaklaşana kadar çömel; çevreni kontrol et, gaz kokusu varsa vanayı güvenliyse kapat, kapı ve pencereleri aç ve elektrik düğmelerine dokunmadan çık.");
        else
            bootstrap.ShowNotice("Sarsıntı durdu. Önce çevreni kontrol et; gaz kokusu varsa vanayı güvenliyse kapat, kapı ve pencereleri aç ve elektrik düğmelerine dokunmadan çık.");

        RefreshHud();
    }

    private IEnumerator BeginTrappedScenario()
    {
        yield return new WaitForSecondsRealtime(BlackoutDuration);
        CurrentPhase = Phase.Trapped;
        trappedQuestionIndex = 0;
        trappedCorrectAnswerCount = 0;
        bootstrap.ShowTrappedQuestion(1, TrappedQuestions[0], TrappedChoices[0], string.Empty);
        RefreshHud();
    }

    private void ReadTrappedAnswer()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            SelectTrappedAnswer(0);
        else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            SelectTrappedAnswer(1);
        else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            SelectTrappedAnswer(2);
    }

    public void SelectTrappedAnswer(int choiceIndex)
    {
        if (!IsTrapped || choiceIndex < 0 || choiceIndex >= 3)
            return;

        if (choiceIndex >= TrappedChoices[trappedQuestionIndex].Length)
            return;

        bool answerCorrect = choiceIndex == TrappedCorrectChoices[trappedQuestionIndex];
        string feedback;
        if (!answerCorrect)
        {
            Score = Mathf.Max(0, Score - 25);
            PrototypeAudio.PlayAnswerWrong();
            feedback = "Yanlış seçim: -25 puan. " + TrappedWrongFeedback[trappedQuestionIndex];
        }
        else
        {
            PrototypeAudio.PlayAnswerCorrect();
            Score += TrappedQuestionPoints;
            trappedCorrectAnswerCount++;
            feedback = TrappedCorrectFeedback[trappedQuestionIndex] + "  +" + TrappedQuestionPoints + " puan.";
        }
        trappedQuestionIndex++;
        if (trappedQuestionIndex >= TrappedQuestions.Length)
        {
            bootstrap.SetTrappedFeedback(feedback);
            FinishScenario();
            return;
        }

        bootstrap.ShowTrappedQuestion(trappedQuestionIndex + 1,
            TrappedQuestions[trappedQuestionIndex], TrappedChoices[trappedQuestionIndex],
            feedback);
        RefreshHud();
    }
    private void FinishScenario()
    {
        if (CurrentPhase == Phase.Completed)
            return;

        CurrentPhase = Phase.Completed;
        PrototypeAudio.PlayTaskComplete();
        if (!collapseOccurred && !landslideScenario && !avalancheScenario)
            Score += 100;
        ProvinceInfo province = ProvinceManager.Instance != null ? ProvinceManager.Instance.SelectedProvince : null;
        int plateCode = province != null ? province.plateCode : 6;
        string disasterKey = "TurkiyeAfet." + ProvinceManager.GetDisasterSaveName(
            avalancheScenario ? GameManager.DisasterType.Avalanche
                : tornadoScenario ? GameManager.DisasterType.Tornado
                : stormScenario ? GameManager.DisasterType.Storm
                : wildfireScenario ? GameManager.DisasterType.Wildfire
                : landslideScenario ? GameManager.DisasterType.Landslide
                : floodScenario ? GameManager.DisasterType.Flood : GameManager.DisasterType.Earthquake);
        string completedKey = ProvinceManager.ProgressKey(disasterKey + ".Completed", plateCode);
        string lastScoreKey = ProvinceManager.ProgressKey(disasterKey + ".LastScore", plateCode);
        string bestScoreKey = ProvinceManager.ProgressKey(disasterKey + ".BestScore", plateCode);
        PlayerPrefs.SetInt(completedKey, 1);
        PlayerPrefs.SetInt(disasterKey + ".Completed", 1);
        PlayerPrefs.SetInt(lastScoreKey, Score);
        PlayerPrefs.SetInt(bestScoreKey, Mathf.Max(Score, PlayerPrefs.GetInt(bestScoreKey, 0)));
        PlayerPrefs.SetInt("TurkiyeAfet.LastProvince", plateCode);
        PlayerPrefs.SetInt("TurkiyeAfet.LastCompletedProvince", plateCode);
        if (!floodScenario && !landslideScenario && !avalancheScenario && !wildfireScenario && !stormScenario && !tornadoScenario && plateCode == 6)
        {
            // Keep the save keys from the first Ankara-only prototype readable.
            PlayerPrefs.SetInt("TurkiyeAfet.Deprem.LastScore", Score);
            PlayerPrefs.SetInt("TurkiyeAfet.Deprem.BestScore", Mathf.Max(Score, PlayerPrefs.GetInt("TurkiyeAfet.Deprem.BestScore", 0)));
        }
        PlayerPrefs.Save();

        GameManager.Instance?.ShowResults();
        string review;
        if (avalancheScenario)
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "")
                + "Çığ öncesi bulgu inceleme ve eve giriş adımlarını " + avalanchePreparationIndex + "/" + AvalanchePreparationStageCount + " aşamada tamamladın. "
                + (avalancheShelterAwarded ? "Çığ sırasında dağ evinin içinde korundun. " : "Dağ evinin içine zamanında ulaşamadın. ")
                + "112'ye konumu ve olası kişileri güvenli noktadan bildirip ekiplerin talimatını bekledin; çığ alanına girmedin.";
        }
        else if (tornadoScenario)
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "")
                + "Hortum öncesi " + tornadoPreparationIndex + "/" + tornadoPreparationTasks.Count + " hazırlık adımı tamamlandı. "
                + (tornadoShelterAwarded ? "Hortum sırasında pencerelerden uzak arka iç bölümde kaldın. " : "Güvenli iç bölüme sığınamadın. ")
                + "Hortum sonrası tehlikeleri kontrol edip yardım çağrısını ve güvenli yardım adımlarını tamamladın.";
        }
        else if (stormScenario)
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "")
                + "Fırtına öncesi: " + stormPreparationIndex + "/" + stormPreparationTasks.Count + " hazırlık adımı. "
                + (stormShelterAwarded ? "Fırtına sırasında sağlam yapının iç bölümünde korundun. " : "Sığınağa zamanında ulaşamadın. ")
                + (stormAfterTasks.Count > 0 && stormAfterTasks[0].IsComplete
                    ? "Fırtına sonrası kopmuş hattı 112'ye bildirip hattan uzak kaldın. "
                    : "Fırtına sonrası kopmuş hatlara yaklaşma; güvenli yerden 112'ye bildir.");
        }
        else if (wildfireScenario)
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "") +
                "Dumanı fark edip 112'ye bildirdin. " +
                (wildfireEvacuated ? "Açık alandaki güvenli toplanma alanına ulaşıp bekledin. " : "Güvenli alana ulaşamadın. ") +
                "Yangın hattına yaklaşmadın; tahliye ve ekip talimatlarını izledin.";
        }
        else if (landslideScenario)
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "") +
                "Heyelan öncesi: " + landslidePreparationIndex + "/" + landslidePreparationTasks.Count + " hazırlık adımı. " +
                (landslideEvacuated ? "Akış hattından yana doğru uzaklaşıp güvenli alana ulaştın. " : "Güvenli alana ulaşamadın. ") +
                "112 bildirimi: " + landslideCallCorrectAnswers + "/2 doğru seçim. " +
                "Heyelan sonrası alana geri girme; güvenli yerde kalıp resmî ekipleri bekle.";
        }
        else if (floodScenario)
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "") +
                "Sel öncesi: " + floodPreparationTasks.Count + " hazırlık adımı. " +
                (floodEvacuated ? "Sel sırasında üst kattaki güvenli alana çıktın. " : "Yüksek alana zamanında ulaşamadın. ") +
                "Sel sonrası: resmî uyarıları takip et, su basmış alanlara ve elektrik hatlarına yaklaşma.";
        }
        else
        {
            review = (province != null ? province.name + "  •  PLAKA " + province.PlateLabel + ". " : "") +
                "Hazırlık: " + preparationTasks.FindAll(t => t.IsComplete).Count + "/4 görev. " +
                (bagTaskSkipped ? "Afet çantası bonusu atlandı. " : "") +
                "Deprem anı: " + (safeActionComplete ? "5 saniye çök-kapan-tutun tamamlandı. " : "5 saniyelik güvenli tutunma tamamlanmadı. ");
            if (collapseOccurred)
            {
                review += "Enkaz altında: " + trappedCorrectAnswerCount + "/" + TrappedQuestions.Length + " doğru güvenlik adımı. " +
                    "Sakin kal, tozu azalt, tehlikeli hareketlerden kaçın, enerjini koru ve kurtarma ekiplerine kontrollü biçimde ses ver.";
            }
            else
            {
                review += "Deprem sonrası: " + (gasValveClosed ? "gaz vanası kapatıldı, " : "gaz vanası kapatılmadı; ") +
                    (windowsOpened ? "pencere açıldı, " : "pencere açılmadı; ") +
                    "toplanma alanına ulaşıldı. Hasarlı binaya geri dönme; resmî uyarıları izle.";
            }
        }
        bootstrap.ShowResults(Score, review);
        RefreshHud();
    }

    private void RefreshHud()
    {
        if (bootstrap == null)
            return;

        if (avalancheScenario)
        {
            PrototypeInteractable target = CurrentPreparationTarget;
            for (int i = 0; i < avalancheEvidenceTasks.Count; i++)
                avalancheEvidenceTasks[i]?.SetGuidance(CurrentPhase == Phase.Preparation
                    && i == avalanchePreparationIndex);
            if (target != null && CurrentPhase == Phase.Aftershock)
                target.SetGuidance(true);

            string phase = CurrentPhase switch
            {
                Phase.Preparation => "Çığ öncesi uyarı ve hazırlık",
                Phase.Avalanche => "Çığ anı  •  " + Mathf.CeilToInt(Mathf.Max(0f, AvalancheRunDuration - avalancheTimer)) + " sn",
                Phase.Aftershock => "Çığ sonrası güvenlik",
                _ => "Tatbikat tamamlandı"
            };
            string avalancheTasks = CurrentPhase switch
            {
                Phase.Preparation => "Çığ öncesi hazırlık\n"
                    + AppendAvalancheTasks(),
                Phase.Avalanche => "Çığ anı\n"
                    + (IsPlayerInAvalancheShelter()
                        ? "✓ Dağ evinin içinde kal; pencerelerden ve dış duvarlardan uzak dur."
                        : "○ Dağ evinin içine gir; pencerelerden ve dış duvarlardan uzak dur."),
                Phase.Aftershock => "Çığ sonrası\n"
                    + "○ İçerideki telefondan 112'ye konum ve olası kişileri bildir. Dışarı çıkma; kar birikintilerine ve yamaç altına yaklaşma.",
                _ => "✓ Çığ tatbikatı tamamlandı. Resmî ekiplerin talimatlarını bekle."
            };
            string shelterTask = IsPlayerInAvalancheShelter()
                ? "✓ Dağ evinin içinde kal"
                : "○ Dağ evinin içine geç";
            string afterTask = CurrentPhase == Phase.Aftershock
                ? "○ Güvenli yerden 112'yi ara; çığ bölgesine girme"
                : CurrentPhase == Phase.Completed
                    ? "✓ Güvenli mesafeden bildirim yap ve ekipleri bekle"
                    : "○ Çığ durana kadar kapalı alanda kal";
            bootstrap.RefreshHud(phase, avalancheTasks, shelterTask, "", "", afterTask, Score, 0f);
            return;
        }

        if (tornadoScenario)
        {
            PrototypeInteractable prepTarget = CurrentPhase == Phase.Preparation ? CurrentPreparationTarget : null;
            PrototypeInteractable afterTarget = CurrentPhase == Phase.Aftershock ? CurrentPreparationTarget : null;
            // Keep task targets in their authored colors (chair blue, table wood, hazard sign yellow).
            // The universal guidance tint replaced every material on multi-part props with turquoise.
            if (prepTarget != null) prepTarget.SetGuidance(false);
            if (afterTarget != null) afterTarget.SetGuidance(false);
            for (int i = 0; i < tornadoEmergencySupplies.Count; i++)
                tornadoEmergencySupplies[i]?.SetGuidance(false);
            for (int i = 0; i < tornadoGardenItems.Count; i++)
                tornadoGardenItems[i]?.SetGuidance(false);
            string phase = CurrentPhase switch
            {
                Phase.Preparation => "HORTUM ÖNCESİ HAZIRLIK",
                Phase.Tornado => tornadoDepartureStarted
                    ? "HORTUM UZAKLAŞIYOR  •  " + Mathf.CeilToInt(Mathf.Max(0f, TornadoDepartureDuration - tornadoDepartureTimer)) + " sn"
                    : "HORTUM ANI  •  " + Mathf.CeilToInt(Mathf.Max(0f, TornadoDuration - tornadoTimer)) + " sn",
                Phase.Aftershock => "HORTUM SONRASI GÜVENLİK KONTROLÜ",
                _ => "TATBİKAT TAMAMLANDI"
            };
            string tornadoTasksUi = CurrentPhase switch
            {
                Phase.Preparation => "HORTUM ÖNCESİ HAZIRLIK\nİlk yardım setini ve acil çantayı hazır alana taşı; bahçe sandalyesi ve masasını içeri al.\n"
                    + AppendTornadoTaskLines(tornadoPreparationTasks, tornadoPreparationIndex),
                Phase.Tornado => "HORTUM UYARISI – GÜVENLİ ALANA GEÇİN!\nPencerelerden uzak arka iç bölüme sığın, başını ve boynunu koru. Hortum geçip resmî güvenli uyarısı gelene kadar içeride kal."
                    + (tornadoSheltered ? "\n✓ Güvenli odadasın; dışarı çıkma." : "\n○ Güvenli odaya geç ve içeride kal."),
                Phase.Aftershock => "HORTUM SONRASI\nKopmuş elektrik hattına, hasarlı yapılara ve devrilen ağaçlara yaklaşma. Tehlikeleri uzaktan kontrol et; güvenli noktadan 112'yi ara ve yardım bekleyen kişiyi ekiplerin yönlendirmesiyle destekle.\n"
                    + AppendTornadoTaskLines(tornadoAfterTasks,
                        tornadoHazardObserved && tornadoAfterIndex == 0 ? 1 : tornadoAfterIndex,
                        tornadoHazardObserved && tornadoAfterIndex == 0 ? 0 : -1),
                _ => "Hortum tatbikatı tamamlandı."
            };
            if (heldBagItem != null)
                tornadoTasksUi += "\n\nTAŞINIYOR: " + heldBagItem.TargetDisplayName;
            if (CurrentPhase == Phase.Preparation && tornadoPreparationIndex == 2)
            {
                bool inside = IsPlayerInTornadoShelter();
                bool doorClosed = tornadoSafeRoomDoor == null || !tornadoSafeRoomDoor.IsTornadoDoorOpen;
                if (!inside)
                    tornadoTasksUi += "\n\nGüvenli odaya yürü.";
                else if (!doorClosed)
                    tornadoTasksUi += "\n\nKapıyı kapat ve içeride kal.";
                else
                    tornadoTasksUi += "\n\nKapı kapalı; içeride kal: "
                        + Mathf.CeilToInt(Mathf.Max(0f, TornadoSafeRoomPreparationRequired - tornadoSafeRoomPreparationHold)) + " sn";
            }
            bootstrap.RefreshHud(phase, tornadoTasksUi,
                tornadoSheltered ? "✓ Pencerelerden uzak iç bölümde kal" : "○ Pencerelerden uzak arka iç bölüme sığın",
                "", "", CurrentPhase == Phase.Aftershock ? "○ Tehlikeleri bildir ve güvenli şekilde yardım et" : "○ Resmî güvenli uyarısını bekle",
                Score, 0f);
            return;
        }

        if (stormScenario)
        {
            PrototypeInteractable target = CurrentPreparationTarget;
            if (target != null) target.SetGuidance(
                CurrentPhase == Phase.Preparation || CurrentPhase == Phase.Aftershock);
            string phase = CurrentPhase switch
            {
                Phase.Preparation => "FIRTINA ÖNCESİ HAZIRLIK",
                Phase.Storm => "FIRTINA ANI  •  " + Mathf.CeilToInt(Mathf.Max(0f, StormDuration - stormTimer)) + " sn",
                Phase.Aftershock => "FIRTINA SONRASI",
                _ => "TATBİKAT TAMAMLANDI"
            };
            string stormTasks;
            if (CurrentPhase == Phase.Preparation)
            {
                stormTasks = "FIRTINA ÖNCESİ HAZIRLIK\nDışarıdaki hafif eşyaları güvene al ve panjurları kapat.\n";
                AppendStormTasks(ref stormTasks, stormPreparationTasks, stormPreparationIndex, false);
            }
            else if (CurrentPhase == Phase.Storm)
            {
                stormTasks = "ŞİDDETLİ RÜZGÂR VE YAĞIŞ\nAğaçlardan, pencerelerden ve elektrik direklerinden uzak dur. Sağlam binanın iç odasına gir; camlardan uzak kal ve fırtına dinene kadar çıkma."
                    + (stormSheltered ? "\n✓ İç odada güvendesin; kapıyı kapat ve fırtına geçene kadar burada kal." : "\n○ Kapıdan gir, kapıyı kapat ve iç odaya sığın.");
            }
            else if (CurrentPhase == Phase.Aftershock)
            {
                stormTasks = "FIRTINA SONRASI\nKopmuş kabloya ve devrilmiş ağaçlara yaklaşma. İçerideki acil telefondan 112'ye konum ve tehlikeyi bildir.\n";
                AppendStormTasks(ref stormTasks, stormAfterTasks, 0, true);
            }
            else
                stormTasks = "Fırtına tatbikatı tamamlandı.";

            bootstrap.RefreshHud(phase, stormTasks,
                stormSheltered || CurrentPhase == Phase.Aftershock ? "✓ Sağlam yapının iç odasında kal" : "○ Pencerelerden uzak iç odaya sığın",
                "", "", CurrentPhase == Phase.Aftershock ? "○ 112'ye kopmuş hattı bildir; dışarı çıkma" : "○ Fırtına ve hatlardan uzak dur",
                Score, 0f);
            return;
        }

        if (wildfireScenario)
        {
            PrototypeInteractable target = CurrentPreparationTarget;
            if (target != null) target.SetGuidance(CurrentPhase == Phase.Preparation);
            string phase = CurrentPhase switch
            {
                Phase.Preparation => "ORMAN YANGINI / İLK İHBAR",
                Phase.Wildfire => "ORMAN YANGINI ANI  •  " + Mathf.CeilToInt(Mathf.Max(0f, WildfireRunDuration - wildfireTimer)) + " sn",
                _ => "TAHLİYE TAMAMLANDI"
            };
            string wildfireTasks = CurrentPhase == Phase.Preparation
                ? "DUMANI UZAKTAN FARK ET\nYangına yaklaşmadan anons cihazından 112'ye konumu bildir.\n"
                    + (target != null ? "<color=#5ED7C4>▶ AKTİF HEDEF: " + target.ActionName + "</color>" : "✓ İhbar tamamlandı")
                : "ALEVLERDEN UZAKLAŞ\nAçık patikayı takip ederek yeşil fenerli toplanma alanına koş.\nYangına müdahale etme; güvenli alana gelince orada kal.\n"
                    + (wildfireEvacuated ? "✓ Güvenli alana ulaştın — " + Mathf.Max(0f, WildfireSafeHoldDuration - wildfireSafeHoldTimer).ToString("0.0") + " sn bekle"
                        : "○ Tahliye alanına: yeşil feneri izle");
            bootstrap.RefreshHud(phase, wildfireTasks,
                wildfireEvacuated ? "✓ Güvenli toplanma alanında kal" : "○ Açık alandaki güvenli bölgeye tahliye ol",
                "", "", "○ Alev bölgesine geri dönme; ekipleri bekle", Score, 0f);
            return;
        }

        if (landslideScenario)
        {
            string landslideTasks = "";
            string phase;
            if (CurrentPhase == Phase.Preparation)
            {
                phase = "HEYELAN ÖNCESİ HAZIRLIK";
                landslideTasks = "Çevreyi tara; çatlak, eğilmiş ağaç ve yeni su çıkışını yakından incele.\n";
                AppendLandslideTasks(ref landslideTasks, landslidePreparationTasks, landslidePreparationIndex);
            }
            else if (CurrentPhase == Phase.Landslide)
            {
                phase = "HEYELAN ANI  •  " + LandslideSecondsRemaining + " sn";
                landslideTasks = "▶ AKIŞ YÖNÜNE DİK KAÇ — sağa veya sola.\nYokuş aşağı/vadi boyunca koşma; akış hattından uzaklaş ve güvenli çayıra ulaş."
                    + (landslideEvacuated && IsPlayerInLandslideSafeZone()
                        ? "\n✓ Güvenli alana ulaştın; burada kal."
                        : landslideEvacuated ? "\nGüvenli çayırdan çıktın; hemen geri dön." : "");
            }
            else if (CurrentPhase == Phase.Aftershock)
            {
                phase = "HEYELAN SONRASI";
                landslideTasks = "GÜVENLİ ALANDAN AYRILMA\nAcil çağrı cihazına yaklaş; " + PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + " ile 112'yi ara ve konum/mahsur kişi bilgisini ver.";
            }
            else
            {
                phase = "TATBİKAT TAMAMLANDI";
                landslideTasks = "Heyelan tatbikatı tamamlandı.";
            }

            string safeTask = CurrentPhase == Phase.Preparation
                ? (landslidePreparationTasks.Count > 0 && landslidePreparationIndex >= landslidePreparationTasks.Count
                    ? "✓ Heyelan belirtilerini doğru tespit et"
                    : "○ Heyelan belirtilerini doğru tespit et")
                : landslideEvacuated && IsPlayerInLandslideSafeZone() ? "✓ Akış hattının dışındaki güvenli çayırda kal"
                : "○ Akış hattından yana kaçıp güvenli çayıra ulaş";
            string responseTask = CurrentPhase == Phase.Aftershock
                ? "○ Acil cihazdan 112'yi ara; konum ve olası mahsurları bildir"
                : CurrentPhase == Phase.Completed ? "✓ 112'ye doğru bilgi ver; alana geri dönme" : "";
            bool showLandslideDirectionArrow = !landslideEvacuated
                && (CurrentPhase == Phase.Landslide
                    || (CurrentPhase == Phase.Preparation && preparationCountdownStarted));
            bootstrap.SetLandslideDirectionArrow(showLandslideDirectionArrow, landslideSafeCenter);
            bootstrap.RefreshHud(phase, landslideTasks, safeTask, "", "", responseTask, Score, 0f);
            return;
        }

        if (floodScenario)
        {
            string floodTasks = "";
            if (CurrentPhase == Phase.Preparation)
            {
                floodTasks = "SEL ÖNCESİ HAZIRLIK\nAktif nesneye yaklaş; " + PrototypeKeyBindings.GetInteractOrMouseAction() + " etkileş.\n";
                AppendFloodTasks(ref floodTasks, floodPreparationTasks, floodPreparationIndex);
            }
            else if (CurrentPhase == Phase.Flooding)
            {
                floodTasks = floodEvacuated
                    ? "SEL ANI\nÜst kattasın. Sel tamamen çekilene ve resmî uyarı gelene kadar burada kal; aşağı inme."
                    : "SEL ANI\nYeşil çizgiyi takip edip merdivenlerden üst kata çık. Üst katın herhangi bir bölümü güvenli bekleme alanıdır.";
            }
            else if (CurrentPhase == Phase.Aftershock)
            {
                floodTasks = floodEvacuated
                    ? "SEL SONRASI\nÜst katta kal; su tamamen çekilene ve resmî duyuru gelene kadar aşağı inme.\n"
                    : "SEL SONRASI  •  ÖNCE ÜST KATA ÇIK\n";
                if (!floodEvacuated)
                    floodTasks += "Merdivenlerden üst kata çık; üst katın herhangi bir bölümünde bekle.\n";
                if (floodDrowningStarted)
                    floodTasks += "BOĞULMA TEHLİKESİ: " + FloodDrowningSecondsRemaining + " sn içinde suyun üstüne çık!\n";
                AppendFloodTasks(ref floodTasks, floodAfterTasks, floodAfterIndex);
            }

            string phase = floodDrowningStarted
                ? "SEL ANI  •  BOĞULMA TEHLİKESİ  •  " + FloodDrowningSecondsRemaining + " sn"
                : CurrentPhase switch
            {
                Phase.Preparation => "SEL / TAŞKIN ÖNCESİ HAZIRLIK",
                Phase.Flooding => "SEL ANI  •  SU YÜKSELİYOR",
                Phase.Aftershock => "SEL SONRASI",
                _ => "TATBİKAT TAMAMLANDI"
            };
            bootstrap.RefreshHud(phase, floodTasks,
                floodEvacuated ? "✓ Üst katta kal; sel çekilene kadar aşağı inme" : "○ Üst kata çık ve su çekilene kadar kal",
                "", "", CurrentPhase == Phase.Completed ? "✓ Resmî uyarıları izle" : "○ Su çekilene kadar geri dönme",
                Score, 0f);
            return;
        }

        string tasks = "";
        for (int i = 0; i < preparationTasks.Count; i++)
        {
            PrototypeInteractable task = preparationTasks[i];
            bool active = task == CurrentPreparationTarget;
            task.SetGuidance(active);
            bool skipped = task.Action == PrototypeAction.PrepareDisasterBag && bagTaskSkipped;
            if (active)
                tasks += "<color=#5ED7C4>▶ AKTİF HEDEF: " + task.ActionName + "</color>\n";
            tasks += (task.IsComplete ? "✓ " : skipped ? "↷ " : "○ ") + task.ActionName;
            if (skipped)
                tasks += "  (atlandı)";
            if (task.Action == PrototypeAction.PrepareDisasterBag)
                tasks += "  " + baggedItemCount + "/" + RequiredBagItemCount;
            if (i < preparationTasks.Count - 1)
                tasks += "\n";
        }
        string shelter = safeActionComplete ? "✓ Güvenli bölgede çök-kapan-tutun" : "○ Güvenli bölgede çök-kapan-tutun";
        string valve = gasValveClosed ? "✓ Gaz vanasını kapat" : "○ Gaz kokusu: güvenliyse vanayı kapat";
        string windows = windowsOpened ? "✓ Pencereyi aç" : "○ Kapı ve pencereleri aç";
        string exit = CurrentPhase == Phase.Completed
            ? "✓ Kapıdan çıkıp toplanma alanına ulaştın"
            : (exitDoorOpened ? "✓ Kapıyı aç, toplanma alanına ilerle" : "○ Deprem bitince kapıyı aç, toplanma alanına ilerle");
        string phaseText = CurrentPhase switch
        {
            Phase.Preparation => "DEPREM ÖNCESİ HAZIRLIK",
            Phase.Shaking => "DEPREM ANI  •  " + Mathf.CeilToInt(Mathf.Max(0f, QuakeDuration - quakeTimer)) + " sn",
            Phase.Blackout => "ENKAZ OLUŞTU",
            Phase.Trapped => "ENKAZ ALTINDA  •  ADIM " + Mathf.Min(TrappedQuestions.Length, trappedQuestionIndex + 1) + "/" + TrappedQuestions.Length,
            Phase.Aftershock => "DEPREM SONRASI",
            _ => "TATBİKAT TAMAMLANDI"
        };
        bootstrap.RefreshHud(phaseText, tasks, shelter, valve, windows, exit, Score, HoldProgress);
    }

    private string AppendAvalancheTasks()
    {
        string text = string.Empty;
        for (int i = 0; i < avalancheEvidenceTasks.Count; i++)
        {
            PrototypeInteractable task = avalancheEvidenceTasks[i];
            if (task == null)
                continue;

            bool active = CurrentPhase == Phase.Preparation && i == avalanchePreparationIndex;
            string label = string.IsNullOrWhiteSpace(task.ActionName)
                ? task.TargetDisplayName
                : task.ActionName;

            // The serialized task name may contain the default key from preview generation.
            // Rebuild only its interaction phrase from the player's current key binding.
            int aimPhraseStart = label.IndexOf("nişan alıp ", System.StringComparison.Ordinal);
            int holdPhraseStart = label.IndexOf(" 2,2 sn basılı tut", System.StringComparison.Ordinal);
            if (aimPhraseStart >= 0 && holdPhraseStart > aimPhraseStart)
            {
                int phraseStart = aimPhraseStart + "nişan alıp ".Length;
                label = label.Substring(0, phraseStart)
                    + PrototypeKeyBindings.GetInteractOrMouseAccusative()
                    + label.Substring(holdPhraseStart);
            }

            if (text.Length > 0)
                text += "\n";

            text += active
                ? "<color=#5ED7C4>▶ Aktif: " + label + "</color>"
                : (task.IsComplete ? "✓ " : "○ ") + label;
        }

        int shelterStage = avalancheEvidenceTasks.Count;
        bool shelterActive = CurrentPhase == Phase.Preparation
            && avalanchePreparationIndex == shelterStage;
        bool shelterComplete = avalanchePreparationIndex > shelterStage;
        if (text.Length > 0)
            text += "\n";
        text += shelterActive
            ? "<color=#5ED7C4>▶ Aktif: Dağ evine gir; kapalı alana geç</color>"
            : (shelterComplete ? "✓ " : "○ ") + "Dağ evine gir; kapalı alana geç";

        if (avalancheEvidenceHoldTimer > 0f)
        {
            text += "\n<color=#FFD166>İpucu inceleniyor: "
                + Mathf.RoundToInt(Mathf.Clamp01(avalancheEvidenceHoldTimer / AvalancheEvidenceHoldDuration) * 100f)
                + "% — " + PrototypeKeyBindings.GetInteractOrMouseAccusative() + " bırakmadan nişanı sabit tut</color>";
        }

        return text;
    }

    private static string AppendTornadoTaskLines(List<PrototypeInteractable> tasks, int activeIndex, int observedIndex = -1)
    {
        string result = string.Empty;
        for (int i = 0; i < tasks.Count; i++)
        {
            PrototypeInteractable task = tasks[i];
            if (task == null) continue;
            bool active = i == activeIndex;
            task.SetGuidance(false);
            if (result.Length > 0) result += "\n";
            result += active ? "<color=#5ED7C4>▶ AKTİF: " + task.ActionName + "</color>"
                : (task.IsComplete ? "✓ " : i == observedIndex ? "◉ " : "○ ") + task.ActionName;
        }
        return result;
    }

    private void AppendLandslideTasks(ref string text, List<PrototypeInteractable> tasks, int activeIndex)
    {
        for (int i = 0; i < tasks.Count; i++)
        {
            PrototypeInteractable task = tasks[i];
            if (task == null)
                continue;
            bool active = i == activeIndex && CurrentPhase == Phase.Preparation;
            task.SetGuidance(active);
            if (i > 0)
                text += "\n";
            text += active
                ? "<color=#5ED7C4>▶ " + task.ActionName + "</color>"
                : (task.IsComplete ? "✓ " : "○ ") + task.ActionName;
        }
        for (int i = 0; i < landslideAfterTasks.Count; i++)
        {
            PrototypeInteractable task = landslideAfterTasks[i];
            if (task != null)
                task.SetGuidance(CurrentPhase == Phase.Aftershock && i == 0);
        }
        if (tasks.Count == 0)
            text = "Hazırlık görevleri yüklenemedi.";
    }

    private void AppendFloodTasks(ref string text, List<PrototypeInteractable> tasks, int activeIndex)
    {
        for (int i = 0; i < tasks.Count; i++)
        {
            PrototypeInteractable task = tasks[i];
            if (task == null)
                continue;
            if (i == activeIndex)
            {
                string activeAction = task.Action == PrototypeAction.WaitForFloodAllClear && !floodAllClearAnnounced
                    ? "Su seviyesi düşene kadar bekle"
                    : task.ActionName;
                text += "<color=#5ED7C4>▶ " + task.TargetDisplayName + "</color>\n   " + activeAction;
            }
            else
                text += (task.IsComplete ? "✓ " : "○ ") + task.ActionName;
            if (i < tasks.Count - 1)
                text += "\n";
        }
    }

    private void AppendStormTasks(ref string text, List<PrototypeInteractable> tasks, int activeIndex, bool aftershock)
    {
        for (int i = 0; i < tasks.Count; i++)
        {
            PrototypeInteractable task = tasks[i];
            if (task == null)
                continue;
            bool active = aftershock ? i == 0 && CurrentPhase == Phase.Aftershock
                : i == activeIndex && CurrentPhase == Phase.Preparation;
            task.SetGuidance(active);
            text += active
                ? "<color=#5ED7C4>▶ AKTİF HEDEF: " + task.ActionName + "</color>"
                : (task.IsComplete ? "✓ " : "○ ") + task.ActionName;
            if (i < tasks.Count - 1)
                text += "\n";
        }
    }
}



