using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PrototypePlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 4.3f;
    [SerializeField] private float runSpeed = 6.2f;
    [SerializeField] private float crouchSpeed = 1.8f;
    [SerializeField] private float lookSensitivity = 0.12f;
    public void SetLookSensitivity(float value)
    {
        lookSensitivity = Mathf.Clamp(value, 0.02f, 0.30f);
        PlayerPrefs.SetFloat("TurkiyeAfet.LookSensitivity", lookSensitivity);
        PlayerPrefs.Save();
    }

    public float GetLookSensitivity()
    {
        return lookSensitivity;
    }
    [SerializeField] private float interactionDistance = 2.7f;
    [SerializeField] private float cameraDistance = 3.7f;
    [SerializeField] private float cameraFollowSharpness = 12f;
    [SerializeField] private float cameraCollisionRadius = 0.22f;
    [SerializeField] private float firstPersonEyeHeight = 1.58f;
    [SerializeField] private float firstPersonCollisionRadius = 0.14f;

    private CharacterController character;
    private Camera playerCamera;
    private PrototypeScenario scenario;
    private Animator characterAnimator;
    private Transform characterVisual;
    private Renderer[] characterRenderers;
    private Transform firstPersonItemAnchor;
    private Transform firstPersonLargeCarryAnchor;
    private GameObject firstPersonHandVisual;
    private Transform firstPersonWristBone;
    private Transform firstPersonIndexRoot;
    private Transform firstPersonMiddleRoot;
    private Transform firstPersonRingRoot;
    private Transform firstPersonPinkyRoot;
    private Transform[] firstPersonFingerBones;
    private Quaternion[] firstPersonFingerRestRotations;
    private bool phoneGripPoseActive;
    private Transform rightHandBone;
    private Transform rightLowerArmBone;
    private PrototypeInteractable heldBagItem;
    private bool heldItemInLowerRightSlot;
    private bool heldGardenChairLocalCarryRotationCached;
    private Quaternion heldGardenChairLocalCarryRotation;
    private float cameraYaw;
    private float cameraPitch = 12f;
    private float cameraHeight;
    private float cameraHeightVelocity;
    private float cameraDistanceCurrent;
    private float verticalVelocity;
    private float shakeStrength;
    private float shakeTime;
    private float cameraShakeOffset;
    private bool controlsEnabled;
    private bool crouched;
    private bool holdingTable;
    private Vector3 holdPosition;
    private Vector3 tablePosition;
    public Vector3 TablePosition => tablePosition;
    private string activeAnimation;
    private const float StandingHeight = 1.76f;
    private const float CrouchedHeight = 0.82f;
    private const float HoldingHeight = 0.68f;

    public bool IsCrouched => crouched;
    public bool IsHoldingTable => holdingTable;
    public bool HasTableProtectionAnimation
    {
        get
        {
            if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
                return false;

            AnimationClip[] clips = characterAnimator.runtimeAnimatorController.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null)
                    continue;

                string name = clips[i].name;
                if (name.IndexOf("protect", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("cover", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("guard", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("hold", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }


    public bool IsHoldPoseAligned
    {
        get
        {
            Vector3 offset = transform.position - holdPosition;
            offset.y = 0f;

            Vector3 toTable = tablePosition - transform.position;
            toTable.y = 0f;

            float distance = offset.magnitude;
            float angle = toTable.sqrMagnitude > 0.001f
                ? Vector3.Angle(transform.forward, toTable)
                : 999f;

            bool aligned = holdingTable
                && distance <= 0.35f
                && toTable.sqrMagnitude > 0.001f
                && angle <= 180f;

            if (holdingTable && !aligned)
            {

            }

            return aligned;
        }
    }

    public Vector3 CameraPosition => playerCamera != null ? playerCamera.transform.position : transform.position;

    public bool TryGetFloodUpperFloorDropPoint(float minimumFloorHeight, out Vector3 point)
    {
        point = Vector3.zero;
        if (playerCamera == null)
            return false;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, 30f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        bool foundHit = false;
        float nearestDistance = float.MaxValue;
        RaycastHit nearestHit = default;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider hitCollider = hits[i].collider;
            if (hitCollider == null || hitCollider.transform == transform
                || hitCollider.transform.IsChildOf(transform)
                || hits[i].distance >= nearestDistance)
                continue;

            foundHit = true;
            nearestDistance = hits[i].distance;
            nearestHit = hits[i];
        }

        if (!foundHit
            || !nearestHit.collider.name.StartsWith("Sel Evi Üst Kat Döşemesi", System.StringComparison.OrdinalIgnoreCase)
            || nearestHit.normal.y < 0.65f
            || nearestHit.point.y < minimumFloorHeight)
            return false;

        point = nearestHit.point;
        return true;
    }

    public void HoldBagItem(PrototypeInteractable item, bool useLowerRightSlot = false)
    {
        if (item == null)
            return;

        item.CacheCarryTransform();
        item.CacheOriginalVisualSize();
        item.SetHeld(true);
        heldBagItem = item;
        SetPhoneGripPose(string.Equals(item.ActionName, "Cep telefonu", System.StringComparison.OrdinalIgnoreCase));
        heldItemInLowerRightSlot = useLowerRightSlot;
        heldGardenChairLocalCarryRotationCached = false;
        if (item.ActionName.IndexOf("Bahçe sandalyesi", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            Quaternion chairGrip = GetGripAxisCorrection(item.HeldGripAxis, item.HeldGripDirection, item.HeldGripFaceAxis);
            heldGardenChairLocalCarryRotation = chairGrip * Quaternion.Euler(0f, 0f, 25f);
            heldGardenChairLocalCarryRotationCached = true;
        }
        UpdateHeldItemPresentation(true);
    }

    public void ReleaseBagItem(PrototypeInteractable item)
    {
        if (item == null)
            return;
        ReleaseBagItem(item, item.transform.position, item.transform.rotation);
    }

    public void ReleaseBagItem(PrototypeInteractable item, Vector3 worldPosition, Quaternion worldRotation)
    {
        if (heldBagItem != item)
            return;

        heldBagItem = null;
        heldItemInLowerRightSlot = false;
        heldGardenChairLocalCarryRotationCached = false;
        SetPhoneGripPose(false);
        item.RestoreFromCarry(worldPosition, worldRotation);
        if (firstPersonHandVisual != null)
            firstPersonHandVisual.SetActive(false);
    }

    public void Initialize(PrototypeScenario activeScenario, Vector3 spawnPosition, float yaw)
    {
        scenario = activeScenario;
        lookSensitivity = PlayerPrefs.GetFloat("TurkiyeAfet.LookSensitivity", 0.12f);
        character = GetComponent<CharacterController>();
        transform.SetPositionAndRotation(spawnPosition, Quaternion.Euler(0f, yaw, 0f));
        character.height = StandingHeight;
        character.center = new Vector3(0f, StandingHeight * 0.5f, 0f);
        character.radius = 0.32f;
        character.slopeLimit = 45f;
        character.stepOffset = 0.32f;

        cameraYaw = yaw;
        cameraHeight = 1.22f;
        cameraDistanceCurrent = cameraDistance;
        GameObject cameraRig = new GameObject("Oyuncu Kamera Rig'i");
        GameObject cameraObject = new GameObject("Oyuncu Kamerası");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(cameraRig.transform, false);
        playerCamera = cameraObject.AddComponent<Camera>();
        playerCamera.fieldOfView = 70f;
        playerCamera.nearClipPlane = 0.05f;
        playerCamera.farClipPlane = 120f;
        playerCamera.allowHDR = true;
        cameraObject.AddComponent<AudioListener>();
        playerCamera.transform.SetPositionAndRotation(
            transform.position + Vector3.up * firstPersonEyeHeight,
            Quaternion.Euler(cameraPitch, cameraYaw, 0f));

        LoadCharacter();
        CacheRightHandBone();
        SetupFirstPersonItemAnchor();
    }

    private void LoadCharacter()
    {
        GameObject characterPrefab = Resources.Load<GameObject>("PlayerCharacter/Models/CivilianMale_FootRig");
        if (characterPrefab == null)
        {
            return;
        }

        GameObject instance = Instantiate(characterPrefab, transform, false);
        instance.name = "Oyuncu Karakteri";
        characterVisual = instance.transform;
        characterVisual.localPosition = Vector3.zero;
        characterVisual.localRotation = Quaternion.identity;

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        characterRenderers = renderers;
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            float scale = bounds.size.y > 0.01f ? 1.75f / bounds.size.y : 1f;
            characterVisual.localScale = Vector3.one * scale;
            characterVisual.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
        }
        else
        {
        }

        characterAnimator = instance.GetComponentInChildren<Animator>(true);
        if (characterAnimator == null)
            characterAnimator = instance.AddComponent<Animator>();

        RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>(
            "PlayerCharacter/PlayerCharacterController");
        if (controller != null)
            characterAnimator.runtimeAnimatorController = controller;

        if (characterAnimator.avatar == null || !characterAnimator.avatar.isValid || !characterAnimator.avatar.isHuman)
        {
            Avatar[] avatars = Resources.LoadAll<Avatar>("PlayerCharacter/Models/CivilianMale_FootRig");
            for (int i = 0; i < avatars.Length; i++)
            {
                if (avatars[i] != null && avatars[i].isValid && avatars[i].isHuman)
                {
                    characterAnimator.avatar = avatars[i];
                    break;
                }
            }
        }

        characterAnimator.applyRootMotion = false;
        characterAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        TableHoldIK tableHoldIK = characterAnimator.gameObject.GetComponent<TableHoldIK>();

        if (tableHoldIK == null)
            tableHoldIK = characterAnimator.gameObject.AddComponent<TableHoldIK>();

        tableHoldIK.player = this;
        activeAnimation = null;
        SetAnimation("Idle");
    }

    public void SetControlsEnabled(bool enabled)
    {
        controlsEnabled = enabled;
        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
    }

    public void SetShake(float strength)
    {
        shakeStrength = strength;
    }

    public void ApplyStormWind(Vector3 displacement)
    {
        if (character != null && character.enabled && controlsEnabled)
            character.Move(displacement);
    }

    public bool IsInSafeZone(Vector3 center, float radius)
    {
        Vector3 offset = transform.position - center;
        offset.y = 0f;
        return offset.sqrMagnitude <= radius * radius;
    }

    public bool IsFacing(Vector3 point, float minimumDot)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return true;
        return Vector3.Dot(transform.forward, direction.normalized) >= minimumDot;
    }


    public void BeginTableHold(Vector3 alignPosition, Vector3 safeTable)
    {
        crouched = true;
        holdingTable = true;
        holdPosition = alignPosition;
        tablePosition = safeTable;

        SetCharacterControllerHeight(HoldingHeight);

        // Karakteri tutunma hedefine hizala.
        CharacterController controller = GetComponent<CharacterController>();
        if (controller != null)
            controller.enabled = false;

        transform.position = alignPosition;

        if (controller != null)
            controller.enabled = true;

        // Masaya bak.
        Vector3 toTable = safeTable - transform.position;
        toTable.y = 0f;

        if (toTable.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(toTable);

        if (characterAnimator != null)
            SetAnimation("Crouch");
    }

    public void EndTableHold()
    {
        holdingTable = false;
    }

    public void EndTableHoldSafely()
    {
        bool wasHoldingTable = holdingTable;
        holdingTable = false;
        crouched = wasHoldingTable;
        SetCharacterControllerHeight(wasHoldingTable ? CrouchedHeight : StandingHeight);
        verticalVelocity = -2f;
    }

    public void SetCrouched(bool value)
    {
        if (holdingTable)
            EndTableHold();
        crouched = value;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            PrototypeAudio.PlayUiSelect();
            PrototypeBootstrap.Instance?.TogglePause();
            return;
        }

        if (playerCamera == null)
            return;

        if (controlsEnabled)
        {
            ReadLook();
            ReadActions();
            ReadMovement();
            UpdateInteractionPrompt();
            UpdateTargetGuidance();
        }
        else
        {
            PrototypeAudio.SetMovement(false, false, false);
        }
    }

    private void LateUpdate()
    {
        if (playerCamera == null)
            return;

        shakeTime += Time.deltaTime;
        cameraShakeOffset = Mathf.Sin(shakeTime * 39f) * shakeStrength;
        shakeStrength = Mathf.MoveTowards(shakeStrength, 0f, Time.deltaTime * 0.045f);

        bool thirdPerson = crouched || holdingTable;
        // FPV'de kameranın içinden görünen tüm model render'larını kapat;
        // çömelme/tutunma kamerasında aynı render'ları tekrar aç.
        SetCharacterVisibility(thirdPerson);

        float desiredHeight = holdingTable ? 0.72f : 0.98f;
        cameraHeight = Mathf.SmoothDamp(cameraHeight, desiredHeight, ref cameraHeightVelocity,
            1f / Mathf.Max(1f, cameraFollowSharpness));

        Quaternion desiredRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        Vector3 cameraPosition;
        if (thirdPerson)
        {
            Vector3 target = transform.position + Vector3.up * cameraHeight;
            Vector3 backward = -(desiredRotation * Vector3.forward);
            float desiredDistance = cameraDistance;
            if (Physics.SphereCast(target, cameraCollisionRadius, backward, out RaycastHit hit,
                cameraDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                desiredDistance = Mathf.Clamp(hit.distance - 0.12f, 0.48f, cameraDistance);
            }

            if (cameraDistanceCurrent <= 0f)
                cameraDistanceCurrent = desiredDistance;
            else if (desiredDistance < cameraDistanceCurrent)
                cameraDistanceCurrent = desiredDistance;
            else
                cameraDistanceCurrent = Mathf.MoveTowards(cameraDistanceCurrent, desiredDistance, Time.deltaTime * 3f);

            cameraPosition = target + backward * cameraDistanceCurrent
                + Vector3.right * cameraShakeOffset
                + Vector3.up * (Mathf.Sin(shakeTime * 51f) * shakeStrength * 0.3f);
        }
        else
        {
            Vector3 eye = transform.position + Vector3.up * firstPersonEyeHeight;
            Vector3 forward = desiredRotation * Vector3.forward;
            Vector3 collisionOrigin = transform.position + Vector3.up * 0.95f;
            Vector3 toEye = eye - collisionOrigin;
            float eyeDistance = toEye.magnitude;
            cameraPosition = eye + forward * 0.04f
                + Vector3.right * cameraShakeOffset
                + Vector3.up * (Mathf.Sin(shakeTime * 51f) * shakeStrength * 0.3f);
            if (eyeDistance > 0.01f && Physics.SphereCast(collisionOrigin, firstPersonCollisionRadius,
                toEye / eyeDistance, out RaycastHit hit, eyeDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                cameraPosition = collisionOrigin + (toEye / eyeDistance) * Mathf.Max(0.08f, hit.distance - 0.04f);
            }
        }

        playerCamera.transform.position = cameraPosition;
        playerCamera.transform.rotation = desiredRotation;
        UpdateHeldItemPresentation(false);
    }

    private void CacheRightHandBone()
    {
        rightHandBone = characterAnimator != null && characterAnimator.avatar != null
            && characterAnimator.avatar.isHuman
            ? characterAnimator.GetBoneTransform(HumanBodyBones.RightHand)
            : null;
        rightLowerArmBone = characterAnimator != null && characterAnimator.avatar != null
            && characterAnimator.avatar.isHuman
            ? characterAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm)
            : null;
    }

    private void SetupFirstPersonItemAnchor()
    {
        if (playerCamera == null)
            return;

        GameObject itemAnchor = new GameObject("Birinci Şahıs Eşya Yuvası");
        firstPersonItemAnchor = itemAnchor.transform;
        firstPersonItemAnchor.SetParent(playerCamera.transform, false);
        firstPersonItemAnchor.localPosition = new Vector3(0.72f, -0.42f, 0.69f);

        GameObject largeCarryAnchor = new GameObject("Birinci Şahıs Büyük Eşya Görünümü");
        firstPersonLargeCarryAnchor = largeCarryAnchor.transform;
        firstPersonLargeCarryAnchor.SetParent(playerCamera.transform, false);
        firstPersonLargeCarryAnchor.localPosition = new Vector3(0.55f, -0.39f, 0.90f);
        firstPersonLargeCarryAnchor.localRotation = Quaternion.identity;

        GameObject armPrefab = Resources.Load<GameObject>("WRADRightArm");
        if (armPrefab == null)
        {
            return;
        }

        firstPersonHandVisual = Instantiate(armPrefab, playerCamera.transform, false);
        firstPersonHandVisual.name = "WRAD Tek Parça Sağ El ve Ön Kol";
        firstPersonHandVisual.transform.localPosition = Vector3.zero;
        firstPersonHandVisual.transform.localRotation = Quaternion.identity;
        firstPersonHandVisual.transform.localScale = Vector3.one * 0.12f;
        ApplyFirstPersonSkinTexture(firstPersonHandVisual);

        firstPersonWristBone = FindHandBone(firstPersonHandVisual.transform, "wrist.r");
        Transform forearmBone = FindHandBone(firstPersonHandVisual.transform, "forearm.r");
        firstPersonIndexRoot = FindHandBone(firstPersonHandVisual.transform, "finger_index1.r");
        firstPersonMiddleRoot = FindHandBone(firstPersonHandVisual.transform, "finger_middle1.r");
        firstPersonRingRoot = FindHandBone(firstPersonHandVisual.transform, "finger_ring1.r");
        firstPersonPinkyRoot = FindHandBone(firstPersonHandVisual.transform, "finger_pinky1.r");
        if (firstPersonWristBone == null || forearmBone == null || firstPersonIndexRoot == null
            || firstPersonMiddleRoot == null || firstPersonRingRoot == null || firstPersonPinkyRoot == null)
        {
            firstPersonHandVisual.SetActive(false);
            return;
        }

        PoseFirstPersonHandGrip(firstPersonHandVisual.transform);
        CacheFirstPersonFingerRestPose();

        Vector3 wristRoot = firstPersonHandVisual.transform.InverseTransformPoint(firstPersonWristBone.position);
        Vector3 elbowRoot = firstPersonHandVisual.transform.InverseTransformPoint(forearmBone.position);
        Vector3 armAxis = (elbowRoot - wristRoot).normalized;
        Vector3 wristTarget = new Vector3(0.72f, -0.52f, 0.84f);
        Vector3 elbowTarget = new Vector3(1.15f, -0.94f, 0.68f);
        Vector3 targetArmAxis = (elbowTarget - wristTarget).normalized;
        Quaternion alignArm = Quaternion.FromToRotation(armAxis, targetArmAxis);

        Vector3 indexLocal = firstPersonHandVisual.transform.InverseTransformPoint(firstPersonIndexRoot.position);
        Vector3 middleLocal = firstPersonHandVisual.transform.InverseTransformPoint(firstPersonMiddleRoot.position);
        Vector3 pinkyLocal = firstPersonHandVisual.transform.InverseTransformPoint(firstPersonPinkyRoot.position);
        Vector3 palmNormal = Vector3.Cross(middleLocal - wristRoot, indexLocal - pinkyLocal).normalized;
        Vector3 alignedPalmNormal = alignArm * palmNormal;
        Vector3 cameraFacingNormal = Vector3.ProjectOnPlane(-Vector3.forward, targetArmAxis).normalized;
        float palmTwist = Vector3.SignedAngle(alignedPalmNormal, cameraFacingNormal, targetArmAxis);
        firstPersonHandVisual.transform.localRotation = Quaternion.AngleAxis(palmTwist, targetArmAxis) * alignArm;

        Vector3 wristBefore = playerCamera.transform.InverseTransformPoint(firstPersonWristBone.position);
        firstPersonHandVisual.transform.localPosition += wristTarget - wristBefore;

        RefreshFirstPersonGripAnchor();
        firstPersonHandVisual.SetActive(false);
    }

    private void RefreshFirstPersonGripAnchor(float itemDepthOffset = 0f, float palmAdvance = 0f)
    {
        if (firstPersonItemAnchor == null || playerCamera == null || firstPersonWristBone == null
            || firstPersonIndexRoot == null || firstPersonMiddleRoot == null
            || firstPersonRingRoot == null || firstPersonPinkyRoot == null)
            return;

        Vector3 knuckleCenter = (firstPersonIndexRoot.position + firstPersonMiddleRoot.position
            + firstPersonRingRoot.position + firstPersonPinkyRoot.position) * 0.25f;
        Vector3 wristToKnuckles = knuckleCenter - firstPersonWristBone.position;
        Vector3 fingerAxis = wristToKnuckles.normalized;
        Vector3 acrossPalm = Vector3.ProjectOnPlane(
            firstPersonIndexRoot.position - firstPersonPinkyRoot.position, fingerAxis).normalized;
        Vector3 palmNormal = Vector3.Cross(acrossPalm, fingerAxis).normalized;
        Vector3 palmCenter = Vector3.Lerp(firstPersonWristBone.position, knuckleCenter, 0.68f)
            + fingerAxis * wristToKnuckles.magnitude * palmAdvance;
        Vector3 towardViewer = (playerCamera.transform.position - palmCenter).normalized;
        if (Vector3.Dot(palmNormal, towardViewer) < 0f)
            palmNormal = -palmNormal;

        // The palm frame comes from wrist/knuckle geometry. Local +Y follows the fingers,
        // and local -Z faces out through the palm toward the held object and camera.
        Quaternion palmFrame = Quaternion.LookRotation(-palmNormal, fingerAxis);
        firstPersonItemAnchor.position = palmCenter + palmNormal * (0.006f + itemDepthOffset);
        firstPersonItemAnchor.rotation = palmFrame;
    }

    private void ApplyFirstPersonSkinTexture(GameObject handRoot)
    {
        Texture2D skinTexture = Resources.Load<Texture2D>("WRADArmTanBase");
        if (skinTexture == null)
        {
            return;
        }

        SkinnedMeshRenderer[] renderers = handRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
        {
            Material[] materials = renderers[rendererIndex].materials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                Material material = materials[materialIndex];
                if (material == null)
                    continue;
                material.mainTexture = skinTexture;
                if (material.HasProperty("_BaseMap"))
                    material.SetTexture("_BaseMap", skinTexture);
                if (material.HasProperty("_MainTex"))
                    material.SetTexture("_MainTex", skinTexture);
                Color warmSkinTint = new Color(1.08f, 1.04f, 0.96f, 1f);
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", warmSkinTint);
                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", warmSkinTint);
            }
            renderers[rendererIndex].SetPropertyBlock(null);
            renderers[rendererIndex].materials = materials;
        }
    }

    private Transform FindHandBone(Transform handRoot, string boneName)
    {
        Transform[] bones = handRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i].name == boneName)
                return bones[i];
        }
        return null;
    }
    private void PoseFirstPersonHandGrip(Transform handRoot)
    {
        // Varlığın iskeletindeki dört parmak ve başparmak, avuç içine kapanır.
        ApplyFingerCurl(handRoot, "finger_index", 18f, 30f, 16f);
        ApplyFingerCurl(handRoot, "finger_middle", 20f, 34f, 18f);
        ApplyFingerCurl(handRoot, "finger_ring", 22f, 36f, 20f);
        ApplyFingerCurl(handRoot, "finger_pinky", 24f, 38f, 22f);
        ApplyFingerCurl(handRoot, "finger_thumb", 18f, 26f, 14f);
    }

    private void CacheFirstPersonFingerRestPose()
    {
        if (firstPersonHandVisual == null)
            return;

        Transform[] allBones = firstPersonHandVisual.GetComponentsInChildren<Transform>(true);
        int fingerCount = 0;
        for (int i = 0; i < allBones.Length; i++)
            if (allBones[i].name.StartsWith("finger_", System.StringComparison.Ordinal))
                fingerCount++;

        firstPersonFingerBones = new Transform[fingerCount];
        firstPersonFingerRestRotations = new Quaternion[fingerCount];
        int fingerIndex = 0;
        for (int i = 0; i < allBones.Length; i++)
        {
            if (!allBones[i].name.StartsWith("finger_", System.StringComparison.Ordinal))
                continue;

            firstPersonFingerBones[fingerIndex] = allBones[i];
            firstPersonFingerRestRotations[fingerIndex] = allBones[i].localRotation;
            fingerIndex++;
        }
    }

    private void SetPhoneGripPose(bool active)
    {
        if (phoneGripPoseActive == active || firstPersonFingerBones == null
            || firstPersonFingerRestRotations == null)
            return;

        for (int i = 0; i < firstPersonFingerBones.Length; i++)
            if (firstPersonFingerBones[i] != null)
                firstPersonFingerBones[i].localRotation = firstPersonFingerRestRotations[i];

        phoneGripPoseActive = active;
    }

    private void ApplyFingerCurl(Transform handRoot, string fingerName, float first, float second, float third)
    {
        ApplyBoneCurl(handRoot, fingerName + "1.r", first);
        ApplyBoneCurl(handRoot, fingerName + "2.r", second);
        ApplyBoneCurl(handRoot, fingerName + "3.r", third);
    }

    private void ApplyBoneCurl(Transform handRoot, string boneName, float degrees)
    {
        Transform[] bones = handRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i].name != boneName)
                continue;

            bones[i].localRotation *= Quaternion.Euler(degrees, 0f, 0f);
            return;
        }
    }

    private void UpdateHeldItemPresentation(bool forceReparent)
    {
        if (heldBagItem == null || playerCamera == null)
            return;

        bool thirdPerson = crouched || holdingTable;
        if (heldItemInLowerRightSlot)
        {
            bool isFloodCarryItem = heldBagItem.Action == PrototypeAction.RaiseFloodValuables
                || heldBagItem.Action == PrototypeAction.RaiseFloodElectronics;
            if (thirdPerson && rightHandBone != null && !isFloodCarryItem)
            {
                if (heldBagItem.transform.parent != null || forceReparent)
                    heldBagItem.transform.SetParent(null, true);
                if (firstPersonHandVisual != null && firstPersonHandVisual.activeSelf)
                    firstPersonHandVisual.SetActive(false);

                float thirdPersonLargeOriginalSize = heldBagItem.CacheOriginalVisualSize();
                Vector3 towardCamera = (playerCamera.transform.position - rightHandBone.position).normalized;
                Quaternion facingCamera = Quaternion.LookRotation(-towardCamera, Vector3.up);
                bool isGardenTable = heldBagItem.ActionName.IndexOf("Bahçe masası", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool isGardenChair = heldBagItem.ActionName.IndexOf("Bahçe sandalyesi", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool isGardenPlanter = heldBagItem.ActionName.IndexOf("Saksı", System.StringComparison.OrdinalIgnoreCase) >= 0;
                Quaternion grip = GetGripAxisCorrection(heldBagItem.HeldGripAxis,
                    heldBagItem.HeldGripDirection, heldBagItem.HeldGripFaceAxis);
                float thirdPersonDisplaySize = isGardenTable
                    ? 0.72f
                    : 0.42f;
                float worldScale = thirdPersonDisplaySize / thirdPersonLargeOriginalSize;
                Quaternion characterFacing = Quaternion.LookRotation(transform.forward, Vector3.up);
                Quaternion carryRotation;
                if (isGardenChair)
                {
                    if (!heldGardenChairLocalCarryRotationCached)
                    {
                        heldGardenChairLocalCarryRotation = grip * Quaternion.Euler(0f, 0f, 25f);
                        heldGardenChairLocalCarryRotationCached = true;
                    }
                    carryRotation = characterFacing * heldGardenChairLocalCarryRotation;
                }
                else if (isGardenTable)
                    carryRotation = characterFacing * grip;
                else if (isGardenPlanter)
                    carryRotation = facingCamera * Quaternion.Euler(-34f, 0f, 14f) * grip;
                else
                    carryRotation = facingCamera * Quaternion.Euler(-34f, 0f, 0f) * grip;
                heldBagItem.transform.rotation = carryRotation;
                heldBagItem.transform.localScale = Vector3.one * worldScale;

                Vector3 forearmDirection = rightLowerArmBone != null
                    ? rightHandBone.position - rightLowerArmBone.position
                    : transform.forward;
                if (forearmDirection.sqrMagnitude < 0.0001f)
                    forearmDirection = transform.forward;
                forearmDirection.Normalize();
                Vector3 handCenter = isGardenTable
                    ? rightHandBone.position + forearmDirection * 0.10f + transform.forward * 0.16f
                        + transform.right * 0.230f - Vector3.up * 0.09f
                    : isGardenChair
                        ? rightHandBone.position + forearmDirection * 0.015f + transform.forward * 0.03f
                            - transform.right * 0.05f - Vector3.up * 0.10f
                        : rightHandBone.position + forearmDirection * 0.10f
                            + towardCamera * 0.12f + transform.right * 0.06f;
                if (isGardenChair)
                {
                    // El, ters çevrilen sandalyenin bir ayağının ucunu kavrasın.
                    Vector3 chairFootGripPoint = new Vector3(0.22f, 0.01f, 0.20f);
                    heldBagItem.transform.position = handCenter
                        - carryRotation * (chairFootGripPoint * worldScale);
                }
                else
                {
                    Vector3 visualOffset = heldBagItem.transform.rotation
                        * (heldBagItem.OriginalVisualCenterOffset * worldScale);
                    heldBagItem.transform.position = handCenter - visualOffset;
                }
                return;
            }

            Transform largeItemHolder = firstPersonLargeCarryAnchor != null ? firstPersonLargeCarryAnchor : playerCamera.transform;
            if (firstPersonLargeCarryAnchor != null)
            {
                firstPersonLargeCarryAnchor.localPosition = heldBagItem.Action == PrototypeAction.RaiseFloodValuables
                    ? new Vector3(0.95f, -0.48f, 0.90f)
                    : new Vector3(0.55f, -0.39f, 0.90f);
            }
            if (heldBagItem.transform.parent != largeItemHolder || forceReparent)
                heldBagItem.transform.SetParent(largeItemHolder, false);

            float largeOriginalSize = heldBagItem.CacheOriginalVisualSize();
            float largeInheritedScale = Mathf.Max(Mathf.Abs(largeItemHolder.lossyScale.x), Mathf.Abs(largeItemHolder.lossyScale.y),
                Mathf.Abs(largeItemHolder.lossyScale.z), 0.001f);
            float displaySize = heldBagItem.Action == PrototypeAction.RaiseFloodValuables
                ? 0.27f
                : isFloodCarryItem
                    ? 0.54f
                : heldBagItem.ActionName.IndexOf("Bahçe masası", System.StringComparison.OrdinalIgnoreCase) >= 0
                    ? 0.52f
                    : 0.48f;
            float largeLocalScale = displaySize / (largeOriginalSize * largeInheritedScale);
            heldBagItem.transform.localScale = Vector3.one * largeLocalScale;
            bool isFirstPersonGardenChair = heldBagItem.ActionName.IndexOf("Bahçe sandalyesi", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isFirstPersonGardenPlanter = heldBagItem.ActionName.IndexOf("Saksı", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (isFirstPersonGardenChair)
            {
                if (!heldGardenChairLocalCarryRotationCached)
                {
                    Quaternion grip = GetGripAxisCorrection(heldBagItem.HeldGripAxis,
                        heldBagItem.HeldGripDirection, heldBagItem.HeldGripFaceAxis);
                    heldGardenChairLocalCarryRotation = grip * Quaternion.Euler(0f, 0f, 25f);
                    heldGardenChairLocalCarryRotationCached = true;
                }

                // Birinci şahısta açıyı kamera taşıma yuvasına sabitle; WASD ile dönen
                // karakter gövdesi sandalyenin ekrandaki açısını değiştirmesin.
                heldBagItem.transform.localRotation = heldGardenChairLocalCarryRotation;
            }
            else if (isFirstPersonGardenPlanter)
            {
                // Lean the planter opening away from the camera instead of toward
                // the player while the item is carried.
                heldBagItem.transform.localRotation = Quaternion.Euler(18f, -20f, 24f);
            }
            else
            {
                heldBagItem.transform.localRotation = Quaternion.Euler(-38f, -20f, 6f);
            }
            Vector3 visualCenterOffset = heldBagItem.OriginalVisualCenterOffset;
            if (isFirstPersonGardenPlanter)
            {
                visualCenterOffset = heldBagItem.transform.localRotation * visualCenterOffset;
                heldBagItem.transform.localPosition = -visualCenterOffset * largeLocalScale
                    + new Vector3(0f, -0.04f, -0.16f);
            }
            else
            {
                heldBagItem.transform.localPosition = -visualCenterOffset * largeLocalScale;
            }
            if (firstPersonHandVisual != null && firstPersonHandVisual.activeSelf)
                firstPersonHandVisual.SetActive(false);
            return;
        }

        bool useWorldHandPosition = thirdPerson && rightHandBone != null;
        bool showFirstPersonHand = !useWorldHandPosition;
        if (firstPersonHandVisual != null && firstPersonHandVisual.activeSelf != showFirstPersonHand)
            firstPersonHandVisual.SetActive(showFirstPersonHand);

        float originalSize = heldBagItem.CacheOriginalVisualSize();
        if (useWorldHandPosition)
        {
            if (heldBagItem.transform.parent != null || forceReparent)
                heldBagItem.transform.SetParent(null, true);

            // Keep the item at the animated wrist in world units. Hand-bone scale varies
            // between imported rigs, so the item itself stays outside that scaled hierarchy.
            Vector3 towardCamera = (playerCamera.transform.position - rightHandBone.position).normalized;
            Quaternion facingCamera = Quaternion.LookRotation(-towardCamera, Vector3.up);
            float worldScale = GetFirstPersonHeldItemSize(heldBagItem.ActionName) / originalSize;
            Quaternion worldGripCorrection = GetGripAxisCorrection(heldBagItem.HeldGripAxis,
                heldBagItem.HeldGripDirection, heldBagItem.HeldGripFaceAxis);
            heldBagItem.transform.rotation = facingCamera * worldGripCorrection;
            heldBagItem.transform.localScale = Vector3.one * worldScale;
            Vector3 forearmDirection = rightLowerArmBone != null
                ? rightHandBone.position - rightLowerArmBone.position
                : transform.forward;
            if (forearmDirection.sqrMagnitude < 0.0001f)
                forearmDirection = transform.forward;
            forearmDirection.Normalize();
            bool isPlanter = heldBagItem.ActionName.IndexOf("Saksı", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float handAdvance = isPlanter ? 0f : 0.19f;
            float handSurfaceOffset = heldBagItem.ActionName.IndexOf("El feneri", System.StringComparison.OrdinalIgnoreCase) >= 0
                || heldBagItem.ActionName.IndexOf("İlk yardım seti", System.StringComparison.OrdinalIgnoreCase) >= 0
                ? 0.06f
                : 0.035f;
            Vector3 handCenter;
            if (isPlanter)
            {
                Vector3 palmDirection = Vector3.ProjectOnPlane(forearmDirection, Vector3.up);
                if (palmDirection.sqrMagnitude < 0.0001f)
                    palmDirection = transform.forward;
                else
                    palmDirection.Normalize();
                handCenter = rightHandBone.position - transform.right * 0.035f + palmDirection * 0.04f - Vector3.up * 0.09f;
            }
            else
            {
                handCenter = rightHandBone.position
                    + forearmDirection * handAdvance + towardCamera * handSurfaceOffset;
            }
            Vector3 visualCenterOffset = facingCamera * (heldBagItem.OriginalVisualCenterOffset * worldScale);
            heldBagItem.transform.position = handCenter - visualCenterOffset;
            return;
        }

        Transform holder = firstPersonItemAnchor != null ? firstPersonItemAnchor : playerCamera.transform;
        if (forceReparent || heldBagItem.transform.parent != holder)
            heldBagItem.transform.SetParent(holder, false);

        heldBagItem.transform.localRotation = Quaternion.identity;
        Vector3 inherited = holder.lossyScale;
        float inheritedScale = Mathf.Max(Mathf.Abs(inherited.x), Mathf.Abs(inherited.y), Mathf.Abs(inherited.z), 0.001f);
        float desiredSize = GetFirstPersonHeldItemSize(heldBagItem.ActionName);
        float localScale = desiredSize / (originalSize * inheritedScale);
        heldBagItem.transform.localScale = Vector3.one * localScale;

        Quaternion gripCorrection = Quaternion.identity;
        if (firstPersonItemAnchor != null)
        {
            gripCorrection = GetGripAxisCorrection(heldBagItem.HeldGripAxis, heldBagItem.HeldGripDirection,
                heldBagItem.HeldGripFaceAxis);
            Vector3 itemBounds = heldBagItem.OriginalVisualBoundsSize;
            float itemDepth = GetGripFrameDepth(itemBounds, gripCorrection) * localScale * inheritedScale;
            float palmAdvanceRatio = 0f;
            if (heldBagItem.ActionName.IndexOf("Bahçe masası", System.StringComparison.OrdinalIgnoreCase) >= 0
                || heldBagItem.ActionName.IndexOf("Bahçe sandalyesi", System.StringComparison.OrdinalIgnoreCase) >= 0)
                palmAdvanceRatio = 0.24f;
            else if (heldBagItem.ActionName.IndexOf("Saksı", System.StringComparison.OrdinalIgnoreCase) >= 0)
                palmAdvanceRatio = 0f;
            else if (string.Equals(heldBagItem.ActionName, "Acil durum radyosu", System.StringComparison.OrdinalIgnoreCase))
                palmAdvanceRatio = 0.25f;
            else if (string.Equals(heldBagItem.ActionName, "Cep telefonu", System.StringComparison.OrdinalIgnoreCase))
                palmAdvanceRatio = 0.08f;
            else if (string.Equals(heldBagItem.ActionName, "Düdük", System.StringComparison.OrdinalIgnoreCase))
                palmAdvanceRatio = 0.16f;
            bool isPlanter = heldBagItem.ActionName.IndexOf("Saksı", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float palmSurfaceOffset = isPlanter
                ? 0f
                : heldBagItem.ActionName.IndexOf("El feneri", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || heldBagItem.ActionName.IndexOf("İlk yardım seti", System.StringComparison.OrdinalIgnoreCase) >= 0
                    ? 0.035f
                    : 0.006f;
            RefreshFirstPersonGripAnchor(itemDepth * 0.5f + palmSurfaceOffset, palmAdvanceRatio);
            if (string.Equals(heldBagItem.ActionName, "Acil durum radyosu", System.StringComparison.OrdinalIgnoreCase))
                firstPersonItemAnchor.position += playerCamera.transform.right * 0.04f;
            else if (string.Equals(heldBagItem.ActionName, "Cep telefonu", System.StringComparison.OrdinalIgnoreCase))
            {
                firstPersonItemAnchor.position += playerCamera.transform.right * 0.032f;
                firstPersonItemAnchor.position -= playerCamera.transform.up * 0.008f;
                firstPersonItemAnchor.position -= playerCamera.transform.forward * 0.055f;
            }
            firstPersonItemAnchor.localRotation *= gripCorrection;
            if (string.Equals(heldBagItem.ActionName, "Cep telefonu", System.StringComparison.OrdinalIgnoreCase))
                firstPersonItemAnchor.localRotation *= Quaternion.Euler(0f, 0f, -12f);
        }

        // The item is a child of the corrected anchor, so this local offset stays in model axes.
        Vector3 firstPersonVisualCenterOffset = heldBagItem.OriginalVisualCenterOffset;
        heldBagItem.transform.localPosition = -firstPersonVisualCenterOffset * localScale;
    }

    private float GetGripFrameDepth(Vector3 modelBoundsSize, Quaternion gripCorrection)
    {
        Vector3 correctedX = gripCorrection * Vector3.right;
        Vector3 correctedY = gripCorrection * Vector3.up;
        Vector3 correctedZ = gripCorrection * Vector3.forward;
        return Mathf.Abs(correctedX.z) * modelBoundsSize.x
            + Mathf.Abs(correctedY.z) * modelBoundsSize.y
            + Mathf.Abs(correctedZ.z) * modelBoundsSize.z;
    }

    private Quaternion GetGripAxisCorrection(Vector3 localGripAxis, Vector3 targetPalmDirection, Vector3 localFaceAxis)
    {
        // Uzun eksen tek başına yüzün hangi tarafa bakacağını belirlemez; iki ekseni birlikte hizala.
        Vector3 sourceUp = localGripAxis.sqrMagnitude > 0.0001f ? localGripAxis.normalized : Vector3.up;
        Vector3 sourceForward = Vector3.ProjectOnPlane(localFaceAxis, sourceUp).normalized;
        Vector3 targetUp = targetPalmDirection.sqrMagnitude > 0.0001f ? targetPalmDirection.normalized : Vector3.up;
        Vector3 targetForward = Vector3.ProjectOnPlane(Vector3.back, targetUp).normalized;
        if (sourceForward.sqrMagnitude < 0.0001f || targetForward.sqrMagnitude < 0.0001f)
            return Quaternion.FromToRotation(sourceUp, targetUp);

        Quaternion sourceFrame = Quaternion.LookRotation(sourceForward, sourceUp);
        Quaternion targetFrame = Quaternion.LookRotation(targetForward, targetUp);
        return targetFrame * Quaternion.Inverse(sourceFrame);
    }

    private float GetFirstPersonHeldItemSize(string actionName)
    {
        if (actionName.IndexOf("Bahçe masası", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return 0.12f;
        if (actionName.IndexOf("Bahçe sandalyesi", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return 0.14f;
        if (actionName.IndexOf("Saksı", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return 0.12f;
        if (actionName.IndexOf("El feneri", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return 0.11f;
        if (actionName.IndexOf("İlk yardım seti", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return 0.12f;
        if (string.Equals(actionName, "Cep telefonu", System.StringComparison.OrdinalIgnoreCase))
            return 0.12f;
        if (string.Equals(actionName, "Su şişesi", System.StringComparison.OrdinalIgnoreCase))
            return 0.12f;
        if (string.Equals(actionName, "Düdük", System.StringComparison.OrdinalIgnoreCase))
            return 0.13f;
        if (string.Equals(actionName, "İlk yardım çantası", System.StringComparison.OrdinalIgnoreCase))
            return 0.10f;
        if (string.Equals(actionName, "Acil durum radyosu", System.StringComparison.OrdinalIgnoreCase)
            || string.Equals(actionName, "Uzun ömürlü gıda", System.StringComparison.OrdinalIgnoreCase))
            return 0.11f;
        return 0.12f;
    }

    private void ReadLook()
    {
        if (Mouse.current == null)
            return;

        Vector2 delta = Mouse.current.delta.ReadValue();

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        cameraYaw += delta.x * lookSensitivity;
        bool thirdPerson = crouched || holdingTable;
        cameraPitch = Mathf.Clamp(cameraPitch - delta.y * lookSensitivity,
            thirdPerson ? -18f : -75f, thirdPerson ? 68f : 78f);
    }

    private void ReadActions()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.Crouch)].wasPressedThisFrame)
        {
            bool wasHoldingTable = holdingTable;
            if (wasHoldingTable && scenario != null)
                scenario.CancelTableHold("Tutunmayı bıraktın. Sarsıntı sürerken yeniden güvenli konuma geçip " + PrototypeKeyBindings.GetInteractOrMouseAction() + " tutun.");
            bool tryingToStand = crouched;
            if (tryingToStand && !HasStandingClearance())
            {
                PrototypeBootstrap.Instance?.ShowNotice("Üstünde masa veya tavan engeli var. Güvenli boşluk bulana kadar çömel.");
                return;
            }

            crouched = !crouched;
            if (!wasHoldingTable)
                PrototypeAudio.PlayCrouch();
            return;
        }

        bool interactPressed = (keyboard != null && keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.Interact)].wasPressedThisFrame)
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (!interactPressed || scenario == null)
            return;

        if (scenario.IsShaking)
        {
            if (holdingTable)
                scenario.CancelTableHold("Tutunmayı bıraktın. Güvenli pozisyonu 5 saniye korumazsan görev tamamlanmaz.");
            else
                scenario.TryStartTableHold();
            return;
        }

        scenario.TryInteract(FindLookTarget());
    }

    private void ReadMovement()
    {
        if (Keyboard.current == null || character == null)
        {
            PrototypeAudio.SetMovement(false, false, false);
            return;
        }

        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;
        if (keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.MoveForward)].isPressed) input.y += 1f;
        if (keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.MoveBackward)].isPressed) input.y -= 1f;
        if (keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.MoveRight)].isPressed) input.x += 1f;
        if (keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.MoveLeft)].isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 cameraForward = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.forward;
        Vector3 cameraRight = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.right;
        Vector3 moveDirection = cameraForward * input.y + cameraRight * input.x;
        moveDirection.y = 0f;
        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        float targetHeight = holdingTable ? HoldingHeight : crouched ? CrouchedHeight : StandingHeight;
        SetCharacterControllerHeight(Mathf.Lerp(character.height, targetHeight, Time.deltaTime * 12f));


        if (holdingTable)
        {
            Vector3 toHold = holdPosition - transform.position;
            toHold.y = 0f;

            if (toHold.sqrMagnitude > 0.0001f)
                character.Move(Vector3.ClampMagnitude(toHold, 2.2f * Time.deltaTime));

            Vector3 toLeg = tablePosition + new Vector3(-0.94f, 0f, -0.53f)
                - transform.position;
            toLeg.y = 0f;

            if (toLeg.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(toLeg.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, targetRotation, 360f * Time.deltaTime);
            }
        }

        else
        {
            bool running = !crouched && keyboard[PrototypeKeyBindings.GetKey(PrototypeKeyBindings.Action.Run)].isPressed;
            float speed = crouched ? crouchSpeed : running ? runSpeed : walkSpeed;
            bool wadingInFlood = scenario != null && scenario.IsPlayerInFloodWater;
            if (wadingInFlood)
                speed *= 0.38f;
            Vector3 horizontalVelocity = moveDirection * speed;

            if (moveDirection.sqrMagnitude > 0.01f)
                RotatePlayer(moveDirection);
            else
                RotatePlayer(cameraForward);

            if (character.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += Physics.gravity.y * Time.deltaTime;
            character.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

            bool moving = input.sqrMagnitude > 0.01f;
            if (crouched)
            {
                SetAnimation(moving ? "CrouchWalk" : "Crouch");
            }
            else if (running && moving)
            {
                SetAnimation("Run");
            }
            else if (moving)
            {
                SetAnimation("Walk");
            }
            else
            {
                SetAnimation("Idle");
            }

            PrototypeAudio.SetMovement(moving && character.isGrounded, running, crouched);
        }

        if (holdingTable)
        {
            PrototypeAudio.SetMovement(false, false, false);
            SetAnimation("Crouch");
        }

        if (scenario != null && scenario.IsShaking)
            scenario.RegisterHoldInput();
    }

    private void SetCharacterControllerHeight(float height)
    {
        if (character == null)
            return;
        character.height = height;
        character.radius = height <= HoldingHeight + 0.001f ? 0.28f : 0.32f;
        character.center = new Vector3(0f, height * 0.5f, 0f);
    }

    private bool HasStandingClearance()
    {
        if (character == null)
            return true;

        float radius = character.radius * 0.92f;
        Vector3 bottom = transform.position + Vector3.up * radius;
        Vector3 top = transform.position + Vector3.up * (StandingHeight - radius);
        Collider[] blockers = Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < blockers.Length; i++)
        {
            Collider blocker = blockers[i];
            if (blocker != null && blocker != character && !blocker.transform.IsChildOf(transform))
                return false;
        }
        return true;
    }

    private void RotatePlayer(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;
        Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, 720f * Time.deltaTime);
    }

    private void SetAnimation(string state)
    {
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null || activeAnimation == state)
            return;
        activeAnimation = state;
        characterAnimator.CrossFadeInFixedTime(state, 0.18f, 0);
    }

    private void SetCharacterVisibility(bool visible)
    {
        if (characterRenderers == null)
            return;

        for (int i = 0; i < characterRenderers.Length; i++)
        {
            if (characterRenderers[i] != null && characterRenderers[i].enabled != visible)
                characterRenderers[i].enabled = visible;
        }
    }

    private void UpdateInteractionPrompt()
    {
        if (scenario == null || PrototypeBootstrap.Instance == null)
            return;

        if (scenario.IsLandslideActive)
        {
            PrototypeBootstrap.Instance.SetPrompt(scenario.IsLandslideEvacuated
                ? "Güvenli alanda kal; heyelan geçene kadar bekle."
                : "Akış hattına dik yönde ilerle; yeşil güvenli alana koş.");
            return;
        }
        else if (scenario.IsFloodScenario && scenario.HasFloodItemInHand)
        {
            string floodCarryPrompt = scenario.IsPlayerInFloodSafeZone
                ? "Üst katın zeminine nişan al  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Bırak"
                : "Eşyayı bırakmak için merdivenlerden üst kata çık.";
            PrototypeBootstrap.Instance.SetPrompt(floodCarryPrompt);
            return;
        }
        else if (scenario.IsFloodScenario && (scenario.IsFlooding
            || (scenario.CurrentPhase == PrototypeScenario.Phase.Aftershock && !scenario.IsFloodEvacuated)
            || scenario.IsPlayerInFloodWater))
        {
            string floodPrompt = scenario.IsPlayerInFloodWater
                ? "Akıntı hareketini yavaşlatıyor. Suya girme; merdivenlerden üst kata çık."
                : scenario.IsPlayerInFloodSafeZone
                    ? "Üst kattasın. Sel tamamen çekilene ve resmî uyarı gelene kadar aşağı inme."
                    : "Su yükseliyor. Akıntıya girme; merdivenlerden üst kata çık ve orada kal.";
            PrototypeBootstrap.Instance.SetPrompt(floodPrompt);
            return;
        }

        if (scenario.IsShaking)
        {
            PrototypeBootstrap.Instance.SetPrompt(scenario.HoldGuidanceMessage);
            return;
        }

        PrototypeInteractable target = FindLookTarget();
        if (scenario.IsTornadoScenario && target != null)
        {
            string tornadoPrompt = scenario.GetTornadoInteractionPrompt(target);
            if (!string.IsNullOrEmpty(tornadoPrompt))
            {
                PrototypeBootstrap.Instance.SetPrompt(tornadoPrompt);
                return;
            }
        }

        if (target == null || target.IsComplete)
        {
            PrototypeBootstrap.Instance.SetPrompt(string.Empty);
            return;
        }

        if (target.Action == PrototypeAction.PrepareDisasterBag)
        {
            string bagPrompt = !scenario.IsDisasterBagOpen
                ? "Afet çantası  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Aç"
                : scenario.HasItemInHand
                    ? "Afet çantası  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " İçine koy"
                    : "Afet çantası  •  Eşya koy veya tekrar etkileşip bonusu atla";
            PrototypeBootstrap.Instance.SetPrompt(bagPrompt);
            return;
        }

        if (target.Action == PrototypeAction.CollectBagItem)
        {
            string itemPrompt = scenario.HasItemInHand
                ? "Önce elindekini çantaya koy."
                : !scenario.IsDisasterBagOpen
                    ? target.TargetDisplayName + "  •  Önce afet çantasını aç"
                    : target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Al";
            PrototypeBootstrap.Instance.SetPrompt(itemPrompt);
            return;
        }

        if (target.Action == PrototypeAction.OpenExitDoor)
        {
            PrototypeBootstrap.Instance.SetPrompt(scenario.IsPostQuake
                ? target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " Aç"
                : "Kapı deprem bittikten sonra açılabilir.");
            return;
        }

        if (target.Action == PrototypeAction.ToggleStormDoor)
        {
            PrototypeBootstrap.Instance.SetPrompt("Giriş kapısı  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " " + target.ActionName);
            return;
        }

        if (target.Action == PrototypeAction.ShutGasValve || target.Action == PrototypeAction.OpenWindows)
        {
            PrototypeBootstrap.Instance.SetPrompt(scenario.IsPostQuake
                ? target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " " + target.ActionName
                : "Bu görev sarsıntı durduktan sonra açılır.");
            return;
        }

        PrototypeInteractable active = scenario.CurrentPreparationTarget;
        string action = target == active
            ? target.TargetDisplayName + "  •  " + PrototypeKeyBindings.GetInteractBracketLabel() + " " + target.ActionName
            : active != null ? "Önce aktif hedef: " + active.TargetDisplayName + "  •  " + active.ActionName
            : "Bu nesne şu an görev hedefi değil.";
        PrototypeBootstrap.Instance.SetPrompt(action);
    }

    private void UpdateTargetGuidance()
    {
        if (scenario == null || PrototypeBootstrap.Instance == null || playerCamera == null)
            return;

        // Flood objectives are already listed in the upper-left HUD. Avoid a floating black
        // world-space target card obscuring the room and its stair/route cues.
        if (scenario.IsFloodScenario)
        {
            PrototypeBootstrap.Instance.HideTargetGuide();
            return;
        }

        if (scenario.IsLandslideActive)
        {
            PrototypeBootstrap.Instance.HideTargetGuide();
            return;
        }

        Vector3 targetPosition;
        string targetName;
        string action;
        if (scenario.IsLandslideActive)
        {
            targetPosition = scenario.LandslideSafePosition;
            targetName = "Güvenli yan alan";
            action = scenario.IsLandslideEvacuated
                ? "Güvenli alanda kal"
                : "Akış hattına dik yönde yeşil alana koş";
        }
        else if (scenario.IsFloodScenario && (scenario.IsFlooding
            || (scenario.CurrentPhase == PrototypeScenario.Phase.Aftershock && !scenario.IsFloodEvacuated)))
        {
            targetPosition = scenario.FloodSafePosition;
            targetName = "Üst kattaki güvenli alan";
            action = "Su basmadan merdivenlerden çık";
        }
        else if (scenario.IsShaking)
        {
            targetPosition = scenario.HoldZonePosition;
            targetName = "Sağlam masa";
            action = "Yeşil alanın içindeyken " + PrototypeKeyBindings.GetInteractOrMouseAction() + " tutun";
        }
        else
        {
            if (scenario.IsDisasterBagOpen)
            {
                PrototypeBootstrap.Instance.HideTargetGuide();
                return;
            }

            PrototypeInteractable target = scenario.CurrentPreparationTarget;
            if (target == null)
            {
                PrototypeBootstrap.Instance.HideTargetGuide();
                return;
            }

            Collider targetCollider = target.GetComponentInChildren<Collider>();
            targetPosition = targetCollider != null ? targetCollider.bounds.center : target.transform.position;
            targetName = target.TargetDisplayName;
            action = target.ActionName;
        }

        Vector3 direction = targetPosition - playerCamera.transform.position;
        float distance = direction.magnitude;
        bool unobstructed = true;
        if (distance > 0.05f && Physics.Raycast(playerCamera.transform.position, direction / distance,
            out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (scenario.IsShaking)
                unobstructed = hit.distance >= distance - 0.30f;
            else
            {
                PrototypeInteractable hitTask = hit.collider.GetComponentInParent<PrototypeInteractable>();
                unobstructed = hitTask != null && hitTask == scenario.CurrentPreparationTarget;
            }
        }

        PrototypeBootstrap.Instance.UpdateTargetGuide(playerCamera, targetPosition, unobstructed,
            targetName, action, distance);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!controlsEnabled)
            return;

        if (hasFocus)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    private PrototypeInteractable FindLookTarget()
    {
        if (playerCamera == null)
            return null;

        bool thirdPerson = crouched || holdingTable;
        float rayDistance = interactionDistance + (thirdPerson ? cameraDistanceCurrent : 0f);
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, rayDistance, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);

        bool foundValidCollider = false;
        RaycastHit nearestHit = default;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider hitCollider = hits[i].collider;
            if (hitCollider == null || hitCollider.transform == transform
                || hitCollider.transform.IsChildOf(transform)
                || hitCollider.transform == playerCamera.transform
                || hitCollider.transform.IsChildOf(playerCamera.transform))
                continue;
            if (hitCollider.isTrigger && hitCollider.GetComponentInParent<PrototypeInteractable>() == null)
                continue;

            if (!foundValidCollider || hits[i].distance < nearestHit.distance)
            {
                foundValidCollider = true;
                nearestHit = hits[i];
            }
        }

        return foundValidCollider
            ? nearestHit.collider.GetComponentInParent<PrototypeInteractable>()
            : null;
    }
}
