using System.Collections;
using UnityEngine;

public enum PrototypeAction
{
    SecureFurniture,
    LowerHeavyItem,
    ClearExit,
    ShutGasValve,
    OpenWindows,
    PrepareDisasterBag,
    CollectBagItem,
    OpenExitDoor,
    CutFloodPower,
    RaiseFloodValuables,
    RaiseFloodElectronics,
    CallForFloodHelp,
    WaitForFloodAllClear,
    InspectLandslideWarnings,
    ReviewLandslideRoute,
    CallForLandslideHelp,
    ReportWildfire,
    CallForWildfireHelp,
    SecureStormLooseItems,
    CloseStormShutters,
    ToggleStormDoor,
    ToggleTornadoDoor,
    CallForStormHelp,
    TornadoPreparation,
    InspectTornadoHazard,
    CallForTornadoHelp,
    AssistTornadoResident,
    InspectAvalancheWarnings,
    ReviewAvalancheRoute,
    CallForAvalancheHelp,
    ToggleAvalancheDoor
}

public sealed class PrototypeInteractable : MonoBehaviour
{
    [SerializeField] private PrototypeAction action;
    [SerializeField] private string actionName = "Etkileşim";
    [SerializeField] private Transform objectToMove;
    [SerializeField] private Vector3 completedPosition;
    [SerializeField] private bool moveObjectOnComplete;
    [SerializeField] private GameObject closedBagLid;
    [SerializeField] private GameObject openBagInterior;
    private Collider bagMainCollider;
    private bool disableBagMainColliderWhenOpen;
    [SerializeField] private Transform exitDoorPanel;
    [SerializeField] private Transform floodSwitchLever;
    [SerializeField] private Renderer floodSwitchIndicator;
    [SerializeField] private Transform floodPhoneHandset;
    private Transform stormDoorPivot;
    private Collider stormDoorCollider;
    private bool stormDoorOpen;
    private Transform tornadoDoorPivot;
    private Collider tornadoDoorCollider;
    private bool tornadoDoorOpen;
    private Transform[] avalancheDoorPivots;
    private Collider[] avalancheDoorColliders;
    private bool avalancheDoorOpen;
    private Transform[] stormShutterSlats;
    private Vector3[] stormShutterClosedPositions;

    private Renderer[] renderers;
    private Color[] originalColors;
    private bool[] originalColorAvailable;
    private GameObject guidanceMarker;
    private bool guidanceActive;
    private bool preserveAuthoredColors;
    private bool visualMetricsCached;
    private bool carryTransformCached;
    private Transform originalCarryParent;
    private Vector3 originalCarryLocalPosition;
    private Vector3 originalCarryLocalScale;
    private Quaternion originalCarryLocalRotation;
    private Vector3 originalVisualBoundsSize;
    private Vector3 originalVisualCenterOffset;
    private Vector3 heldGripAxis = Vector3.right;
    private Vector3 heldGripDirection = Vector3.up;
    private Vector3 heldGripFaceAxis = Vector3.back;

    private Vector3 floodPhoneRestPosition;
    private Quaternion floodPhoneRestRotation;
    private float floodPhoneRaiseVerticalDirection = 1f;
    private float floodPhoneRaiseRotationDegrees = -26f;
    private Coroutine floodPhoneMotion;

    public PrototypeAction Action => action;
    public string ActionName => actionName;
    public Vector3 HeldGripAxis => heldGripAxis;
    public Vector3 HeldGripDirection => heldGripDirection;
    public Vector3 HeldGripFaceAxis => heldGripFaceAxis;

    public string TargetDisplayName => action == PrototypeAction.CollectBagItem ? actionName : gameObject.name;
    public bool IsComplete { get; private set; }
    public bool IsStormDoorOpen => stormDoorOpen;
    public bool IsTornadoDoorOpen => tornadoDoorOpen;
    public bool IsAvalancheDoorOpen => avalancheDoorOpen;
    public Transform BagContentsRoot => openBagInterior != null ? openBagInterior.transform : transform;

    public void Configure(PrototypeAction newAction, string newActionName)
    {
        action = newAction;
        actionName = newActionName;
    }

    public void SetActionName(string newActionName)
    {
        if (!string.IsNullOrWhiteSpace(newActionName))
            actionName = newActionName;
    }

    public void ConfigureHeldGrip(Vector3 localGripAxis, Vector3 palmDirection, Vector3 localFaceAxis)
    {
        // Eksenler model uzayında tanımlanır; hedef yön avuç çerçevesindedir.
        heldGripAxis = localGripAxis.sqrMagnitude > 0.0001f
            ? localGripAxis.normalized
            : Vector3.right;
        heldGripDirection = palmDirection.sqrMagnitude > 0.0001f
            ? palmDirection.normalized
            : Vector3.up;
        heldGripFaceAxis = localFaceAxis.sqrMagnitude > 0.0001f ? localFaceAxis.normalized : Vector3.back;
    }

    public void ConfigureMove(Transform target, Vector3 destination)
    {
        objectToMove = target;
        completedPosition = destination;
        moveObjectOnComplete = true;
    }

    public void ConfigureExitDoor(Transform panel)
    {
        exitDoorPanel = panel;
    }

    public void ConfigureStormDoor(Transform pivot, Collider doorCollider, bool initiallyOpen)
    {
        stormDoorPivot = pivot;
        stormDoorCollider = doorCollider;
        stormDoorOpen = initiallyOpen;
        actionName = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + (stormDoorOpen ? " ile kapıyı kapat" : " ile kapıyı aç");
        ApplyStormDoorState();
    }

    public void ConfigureTornadoDoor(Transform pivot, Collider doorCollider, bool initiallyOpen)
    {
        tornadoDoorPivot = pivot;
        tornadoDoorCollider = doorCollider;
        tornadoDoorOpen = initiallyOpen;
        UpdateTornadoDoorActionName();
        ApplyTornadoDoorState();
    }

    public bool ToggleTornadoDoor()
    {
        if (tornadoDoorPivot == null)
            return tornadoDoorOpen;
        tornadoDoorOpen = !tornadoDoorOpen;
        UpdateTornadoDoorActionName();
        ApplyTornadoDoorState();
        return tornadoDoorOpen;
    }

    public void ConfigureAvalancheDoor(Transform[] pivots, Collider[] doorColliders, bool initiallyOpen)
    {
        action = PrototypeAction.ToggleAvalancheDoor;
        avalancheDoorPivots = pivots;
        avalancheDoorColliders = doorColliders;
        avalancheDoorOpen = initiallyOpen;
        UpdateAvalancheDoorActionName();
        ApplyAvalancheDoorState();
    }

    public bool ToggleAvalancheDoor()
    {
        if (avalancheDoorPivots == null || avalancheDoorPivots.Length == 0)
            return avalancheDoorOpen;
        avalancheDoorOpen = !avalancheDoorOpen;
        UpdateAvalancheDoorActionName();
        ApplyAvalancheDoorState();
        return avalancheDoorOpen;
    }

    private void UpdateAvalancheDoorActionName()
    {
        actionName = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + (avalancheDoorOpen ? " ile kapıyı kapat" : " ile kapıyı aç");
    }

    private void ApplyAvalancheDoorState()
    {
        if (avalancheDoorPivots != null)
        {
            for (int i = 0; i < avalancheDoorPivots.Length; i++)
            {
                if (avalancheDoorPivots[i] == null)
                    continue;
                float openAngle = i == 0 ? 90f : -90f;
                avalancheDoorPivots[i].localRotation = Quaternion.Euler(0f, avalancheDoorOpen ? openAngle : 0f, 0f);
            }
        }

        if (avalancheDoorColliders != null)
        {
            for (int i = 0; i < avalancheDoorColliders.Length; i++)
            {
                if (avalancheDoorColliders[i] != null)
                    avalancheDoorColliders[i].enabled = true;
            }
        }
    }

    private void UpdateTornadoDoorActionName()
    {
        actionName = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + (tornadoDoorOpen ? " ile kapıyı kapat" : " ile kapıyı aç");
    }

    private void ApplyTornadoDoorState()
    {
        if (tornadoDoorPivot != null)
            tornadoDoorPivot.localRotation = Quaternion.Euler(0f, tornadoDoorOpen ? 90f : 0f, 0f);
        if (tornadoDoorCollider != null)
            tornadoDoorCollider.enabled = true;
    }

    public void ConfigureStormShutter(Transform[] slats, Vector3[] closedLocalPositions)
    {
        stormShutterSlats = slats;
        stormShutterClosedPositions = closedLocalPositions;
    }

    public bool ToggleStormDoor()
    {
        if (stormDoorPivot == null) return false;
        stormDoorOpen = !stormDoorOpen;
        ApplyStormDoorState();
        actionName = PrototypeKeyBindings.GetLabel(PrototypeKeyBindings.Action.Interact) + (stormDoorOpen ? " ile kapıyı kapat" : " ile kapıyı aç");
        return stormDoorOpen;
    }

    private void ApplyStormDoorState()
    {
        if (stormDoorPivot != null)
            stormDoorPivot.localRotation = Quaternion.Euler(0f, stormDoorOpen ? -90f : 0f, 0f);
        if (stormDoorCollider != null)
            // A swung-open door remains a solid object along the jamb, and its broad panel
            // collider also keeps it targetable so the player can close it again.
            stormDoorCollider.enabled = true;
    }

    public void ConfigureFloodSwitchVisual(Transform lever, Renderer indicator)
    {
        floodSwitchLever = lever;
        floodSwitchIndicator = indicator;
    }

    public void ConfigureFloodPhoneVisual(Transform handset)
    {
        floodPhoneHandset = handset;
        floodPhoneRaiseVerticalDirection = 1f;
        floodPhoneRaiseRotationDegrees = -26f;
        if (floodPhoneHandset != null)
        {
            floodPhoneRestPosition = floodPhoneHandset.localPosition;
            floodPhoneRestRotation = floodPhoneHandset.localRotation;
        }
    }

    public void ConfigureStormPhoneVisual(Transform handset)
    {
        ConfigureFloodPhoneVisual(handset);
        // The storm phone's mounting orientation makes the usual lift direction
        // appear reversed, so invert both its vertical travel and tilt.
        floodPhoneRaiseVerticalDirection = -1f;
        floodPhoneRaiseRotationDegrees = 26f;
    }

    public void ConfigureTornadoPhoneVisual(Transform handset)
    {
        ConfigureFloodPhoneVisual(handset);
    }

    public void SetFloodPhoneRaised(bool raised)
    {
        if (floodPhoneHandset == null)
            return;

        if (floodPhoneMotion != null)
            StopCoroutine(floodPhoneMotion);
        floodPhoneMotion = StartCoroutine(AnimateFloodPhoneHandset(raised));
    }

    private IEnumerator AnimateFloodPhoneHandset(bool raised)
    {
        Vector3 startPosition = floodPhoneHandset.localPosition;
        Quaternion startRotation = floodPhoneHandset.localRotation;
        Vector3 targetPosition = raised
            ? floodPhoneRestPosition + new Vector3(0f, 0.18f * floodPhoneRaiseVerticalDirection, 0.04f)
            : floodPhoneRestPosition;
        Quaternion targetRotation = raised
            ? floodPhoneRestRotation * Quaternion.Euler(0f, 0f, floodPhoneRaiseRotationDegrees)
            : floodPhoneRestRotation;
        const float duration = 0.24f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            floodPhoneHandset.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
            floodPhoneHandset.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
            yield return null;
        }
        floodPhoneHandset.localPosition = targetPosition;
        floodPhoneHandset.localRotation = targetRotation;
        floodPhoneMotion = null;
    }

    public void OpenExitDoor()
    {
        if (IsComplete || exitDoorPanel == null)
            return;

        exitDoorPanel.localRotation = Quaternion.Euler(0f, -90f, 0f);
        Collider[] panelColliders = exitDoorPanel.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < panelColliders.Length; i++)
            panelColliders[i].enabled = false;
        IsComplete = true;
    }

    public void ConfigureBagVisual(GameObject closedLid, GameObject openInterior, bool disableRootColliderWhenOpen = false)
    {
        closedBagLid = closedLid;
        openBagInterior = openInterior;
        disableBagMainColliderWhenOpen = disableRootColliderWhenOpen;
        bagMainCollider = GetComponent<Collider>();
        SetBagOpenVisual(false);
    }

    public void SetBagOpenVisual(bool isOpen)
    {
        if (closedBagLid != null)
            closedBagLid.SetActive(!isOpen);
        if (openBagInterior != null)
            openBagInterior.SetActive(isOpen);
        // The closed bag shell otherwise intercepts the camera ray before it can reach
        // supplies stored inside. A visible latch remains clickable while the bag is open.
        if (disableBagMainColliderWhenOpen && bagMainCollider != null)
            bagMainCollider.enabled = !isOpen;
    }

    public void SetHeld(bool held)
    {
        SetGuidance(false);
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                colliders[i].enabled = !held;
        }
    }

    public void CacheCarryTransform()
    {
        if (carryTransformCached)
            return;

        originalCarryParent = transform.parent;
        originalCarryLocalPosition = transform.localPosition;
        originalCarryLocalRotation = transform.localRotation;
        originalCarryLocalScale = transform.localScale;
        carryTransformCached = true;
    }

    public void RestoreFromCarry(Vector3 worldPosition, Quaternion worldRotation)
    {
        CacheCarryTransform();
        transform.SetParent(originalCarryParent, true);
        transform.position = worldPosition;
        transform.rotation = worldRotation;
        transform.localScale = originalCarryLocalScale;
        SetHeld(false);
    }

    public Vector3 OriginalVisualCenterOffset
    {
        get
        {
            CacheOriginalVisualSize();
            return originalVisualCenterOffset;
        }
    }

    public Vector3 OriginalVisualBoundsSize
    {
        get
        {
            CacheOriginalVisualSize();
            return originalVisualBoundsSize;
        }
    }

    public float CacheOriginalVisualSize()
    {
        if (!visualMetricsCached)
        {
            Renderer[] itemRenderers = GetComponentsInChildren<Renderer>(true);
            bool foundRenderer = false;
            Bounds combined = new Bounds(transform.position, Vector3.zero);
            for (int i = 0; i < itemRenderers.Length; i++)
            {
                if (itemRenderers[i] == null)
                    continue;
                if (!foundRenderer)
                {
                    combined = itemRenderers[i].bounds;
                    foundRenderer = true;
                }
                else
                {
                    combined.Encapsulate(itemRenderers[i].bounds);
                }
            }

            originalVisualBoundsSize = foundRenderer ? combined.size : Vector3.one * 0.1f;
            originalVisualCenterOffset = foundRenderer ? combined.center - transform.position : Vector3.zero;
            visualMetricsCached = true;
        }

        return Mathf.Max(originalVisualBoundsSize.x, originalVisualBoundsSize.y, originalVisualBoundsSize.z, 0.01f);
    }

    public void PackBagItem(Transform bag, Vector3 floorSlot, float targetWorldSize)
    {
        if (bag == null)
        {
            gameObject.SetActive(false);
            IsComplete = true;
            return;
        }

        SetHeld(true);
        transform.SetParent(bag, false);
        transform.localRotation = Quaternion.identity;
        Vector3 bagScale = bag.lossyScale;
        float parentScale = Mathf.Max(Mathf.Abs(bagScale.x), Mathf.Abs(bagScale.y), Mathf.Abs(bagScale.z), 0.001f);
        float visualSize = CacheOriginalVisualSize();
        float scaleFactor = targetWorldSize / (visualSize * parentScale);
        transform.localScale = Vector3.one * scaleFactor;

        float verticalScale = scaleFactor * Mathf.Max(Mathf.Abs(bagScale.y), 0.001f);
        float visualHeight = originalVisualBoundsSize.y * verticalScale;
        float visualCenterY = originalVisualCenterOffset.y * verticalScale;
        transform.localPosition = floorSlot + Vector3.up * (visualHeight * 0.5f - visualCenterY);
        IsComplete = true;
    }

    public void SetGuidance(bool active)
    {
        if (preserveAuthoredColors)
        {
            if (guidanceActive && !active)
                RestoreAuthoredColors();

            guidanceActive = active;
            // Only the currently selected avalanche clue shows its world-space ring.
            if (guidanceMarker != null)
                guidanceMarker.SetActive(active && !IsComplete);
            return;
        }
        if (guidanceActive == active || IsComplete)
            return;

        CacheRenderers();
        guidanceActive = active;
        if (guidanceMarker != null)
            guidanceMarker.SetActive(active);
        Color guideColor = new Color(0.30f, 0.92f, 0.78f, 1f);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || !originalColorAvailable[i])
                continue;

            Material material = renderers[i].material;
            if (active)
            {
                SetMaterialColor(material, guideColor);
                if (material.HasProperty("_EmissionColor"))
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", guideColor * 0.22f);
                }
            }
            else
            {
                SetMaterialColor(material, originalColors[i]);
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", Color.black);
            }
        }
    }

    public void PreserveAuthoredColors()
    {
        preserveAuthoredColors = true;
        RestoreAuthoredColors();
    }

    public void SetGuidanceMarker(GameObject marker)
    {
        guidanceMarker = marker;
        if (guidanceMarker != null)
            guidanceMarker.SetActive(guidanceActive && !IsComplete);
    }

    private void RestoreAuthoredColors()
    {
        CacheRenderers();
        guidanceActive = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !originalColorAvailable[i])
                continue;

            Material material = renderer.material;
            SetMaterialColor(material, originalColors[i]);
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", Color.black);
        }
    }

    public void CompleteAction()
    {
        if (IsComplete)
            return;

        SetGuidance(false);
        IsComplete = true;
        if (guidanceMarker != null)
            guidanceMarker.SetActive(false);
        if (action == PrototypeAction.CloseStormShutters && stormShutterSlats != null
            && stormShutterClosedPositions != null && stormShutterSlats.Length == stormShutterClosedPositions.Length)
            StartCoroutine(CloseStormShutterSlats());
        else if (moveObjectOnComplete && objectToMove != null)
            objectToMove.position = completedPosition;

        if (action == PrototypeAction.CutFloodPower && floodSwitchLever != null)
            floodSwitchLever.localRotation = Quaternion.Euler(0f, 0f, 35f);

        if (action == PrototypeAction.CutFloodPower && floodSwitchIndicator != null)
        {
            Material indicatorMaterial = floodSwitchIndicator.material;
            SetMaterialColor(indicatorMaterial, new Color(0.18f, 0.82f, 0.43f));
            if (indicatorMaterial.HasProperty("_EmissionColor"))
            {
                indicatorMaterial.EnableKeyword("_EMISSION");
                indicatorMaterial.SetColor("_EmissionColor", new Color(0.12f, 0.9f, 0.36f) * 0.7f);
            }
        }

        CacheRenderers();
        bool floodAction = action == PrototypeAction.CutFloodPower
            || action == PrototypeAction.RaiseFloodValuables
            || action == PrototypeAction.RaiseFloodElectronics
            || action == PrototypeAction.CallForFloodHelp
            || action == PrototypeAction.CallForWildfireHelp
            || action == PrototypeAction.WaitForFloodAllClear;
        if (!preserveAuthoredColors && action != PrototypeAction.OpenExitDoor
            && action != PrototypeAction.PrepareDisasterBag && !floodAction)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    SetMaterialColor(renderers[i].material, new Color(0.20f, 0.68f, 0.51f));
            }
        }

        if (action == PrototypeAction.SecureFurniture)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.name == "SabitlemeKayışı")
                    child.gameObject.SetActive(true);
            }
        }
    }

    private IEnumerator CloseStormShutterSlats()
    {
        Vector3[] startPositions = new Vector3[stormShutterSlats.Length];
        for (int i = 0; i < stormShutterSlats.Length; i++)
            if (stormShutterSlats[i] != null)
                startPositions[i] = stormShutterSlats[i].localPosition;

        const float duration = 0.65f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            for (int i = 0; i < stormShutterSlats.Length; i++)
                if (stormShutterSlats[i] != null)
                    stormShutterSlats[i].localPosition = Vector3.Lerp(startPositions[i], stormShutterClosedPositions[i], t);
            yield return null;
        }

        for (int i = 0; i < stormShutterSlats.Length; i++)
            if (stormShutterSlats[i] != null)
                stormShutterSlats[i].localPosition = stormShutterClosedPositions[i];
    }

    private void CacheRenderers()
    {
        if (renderers != null)
            return;

        renderers = GetComponentsInChildren<Renderer>(true);
        originalColors = new Color[renderers.Length];
        originalColorAvailable = new bool[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            Material sharedMaterial = renderers[i].sharedMaterial;
            if (!TryGetMaterialColor(sharedMaterial, out originalColors[i]))
                continue;

            // Only instantiate a material when its shader exposes a supported tint
            // property. Wind-tree shaders intentionally have no generic _Color.
            Material material = renderers[i].material;
            originalColorAvailable[i] = TryGetMaterialColor(material, out originalColors[i]);
        }
    }

    private void SetMaterialColor(Material material, Color color)
    {
        if (material == null)
            return;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        else if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        else if (material.HasProperty("_TintColor"))
            material.SetColor("_TintColor", color);
    }

    private static bool TryGetMaterialColor(Material material, out Color color)
    {
        color = Color.white;
        if (material == null)
            return false;

        if (material.HasProperty("_BaseColor"))
            color = material.GetColor("_BaseColor");
        else if (material.HasProperty("_Color"))
            color = material.GetColor("_Color");
        else if (material.HasProperty("_TintColor"))
            color = material.GetColor("_TintColor");
        else
            return false;

        return true;
    }
}

