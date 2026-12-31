using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;
using FPS.Core.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using VanguardBreach.View.Feel;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Handles advanced arena traversal: Grappling Hook, Jetpack, Jump Pads,
    /// Zipline riding, Blast Door interaction, and Phase Blink (Quantum Warp).
    /// </summary>
    public sealed class ArenaTraversalController : MonoBehaviour
    {
        [Header("Grapple")]
        [SerializeField] private float grappleMaxRange = TraversalGadgetEnvelope.GrappleMaxRangeMeters;
        [SerializeField] private float grapplePullSpeed = 25f;
        [SerializeField] private float grappleCooldown = 3.0f;

        [Header("Jetpack")]
        [SerializeField] private float maxJetFuel = 100f;
        [SerializeField] private float jetBurnPerSec = 55f;
        [SerializeField] private float jetRechargePerSec = 38f;
        [SerializeField] private float jetThrustAccel = 30f;
        [SerializeField] private float jetMaxUpSpeed = 9.5f;

        [Header("Phase Blink")]
        [SerializeField] private float blinkDistance = TraversalGadgetEnvelope.PhaseBlinkDistanceMeters;
        [SerializeField] private int blinkMaxCharges = 2;
        [SerializeField] private float blinkRechargeSec = 4.5f;

        private readonly HashSet<TraversalGadgetType> _unlockedGadgets = new HashSet<TraversalGadgetType>();
        private bool _isStoryMode = true;

        public void InitializeLoadout(string operatorId, bool isStoryMode)
        {
            _isStoryMode = isStoryMode;
            _unlockedGadgets.Clear();
            TraversalGadgetType signature = OperatorRegistry.GetSignatureGadget(operatorId);
            if (signature != TraversalGadgetType.None)
            {
                _unlockedGadgets.Add(signature);
            }
        }

        public bool HasGadget(TraversalGadgetType gadget)
        {
            return _unlockedGadgets.Contains(gadget);
        }

        public bool TryUnlockStoryGadget(TraversalGadgetType gadget)
        {
            if (!_isStoryMode || gadget == TraversalGadgetType.None)
            {
                return false;
            }

            return _unlockedGadgets.Add(gadget);
        }

        private CharacterController _cc;
        private ArenaFirstPersonController _fps;
        private ArenaTouchControls _touch;

        // Grapple state
        private bool _isGrappling;
        private Vector3 _grapplePoint;
        private float _grappleCooldownRemaining;
        private LineRenderer _grappleLine;
        private Material _grappleMat;

        // Jetpack state
        private float _jetFuel;
        private float _jetRechargeDelayTimer;
        private bool _isJetting;

        // Phase Blink state
        private int _blinkCharges;
        private float _blinkRechargeTimer;
        private float _fovKick;
        private LineRenderer _blinkTrail;
        private Material _blinkMat;
        private float _blinkTrailTimer;

        // Zipline state
        private ArenaZipline _activeZipline;
        private bool _zipStartToEnd;
        private float _zipProgress;
        private float _zipTotalLength;

        // Nearby prompt state
        private string _interactPrompt = string.Empty;

        // Ladder / Mantle / Vault / Hazard state
        private ArenaLadder _activeLadder;
        private float _ladderRungAccum;
        private bool _inHazardZone;
        private float _hazardTickTimer;
        private TraversalJuiceFeedback _traversalJuice;
        private Level1SectorHudController _sectorHud;
        private ArenaMatchRuntime _matchRuntime;

        public bool IsOverridingMovement => _isGrappling || _activeZipline != null || _activeLadder != null;
        public bool IsJetting => _isJetting;
        public float GrappleCooldownRemaining => _grappleCooldownRemaining;
        public float GrappleMaxCooldown => Mathf.Max(0.01f, grappleCooldown);
        public int BlinkCharges => _blinkCharges;
        public int BlinkMaxCharges => blinkMaxCharges;
        public float BlinkRechargeRemaining => _blinkCharges < blinkMaxCharges ? Mathf.Max(0f, blinkRechargeSec - _blinkRechargeTimer) : 0f;
        public float BlinkRechargeDuration => Mathf.Max(0.01f, blinkRechargeSec);
        public float JetFuel => _jetFuel;
        public float MaxJetFuel => Mathf.Max(0.01f, maxJetFuel);

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _fps = GetComponent<ArenaFirstPersonController>();
            _touch = GetComponent<ArenaTouchControls>();
            _jetFuel = maxJetFuel;
            _blinkCharges = blinkMaxCharges;
            _traversalJuice = UnityEngine.Object.FindFirstObjectByType<TraversalJuiceFeedback>();
            BindSectorHud(UnityEngine.Object.FindFirstObjectByType<Level1SectorHudController>());
            _matchRuntime = UnityEngine.Object.FindFirstObjectByType<ArenaMatchRuntime>();
        }

        private void OnDestroy()
        {
            if (_sectorHud != null)
            {
                _sectorHud.OnPromptTapped -= HandlePromptBannerTapped;
            }
            if (_grappleLine != null)
            {
                Destroy(_grappleLine.gameObject);
            }
            if (_blinkTrail != null)
            {
                Destroy(_blinkTrail.gameObject);
            }
            if (_grappleMat != null)
            {
                Destroy(_grappleMat);
            }
            if (_blinkMat != null)
            {
                Destroy(_blinkMat);
            }
        }

        private void Update()
        {
            if (_fps == null || _cc == null)
            {
                return;
            }

            TickCooldowns();
            UpdateJumpPads();
            UpdateHazardZones();
            UpdateBlinkTrailAndFov();

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            bool grapplePressed = (kb != null && kb.cKey.wasPressedThisFrame)
                || (mouse != null && mouse.rightButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
                || (_touch != null && _touch.TryConsumeGrapple());

            bool blinkPressed = (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame))
                || (_touch != null && _touch.TryConsumeBlink());

            bool interactPressed = (kb != null && kb.fKey.wasPressedThisFrame)
                || (_touch != null && _touch.TryConsumeInteract());

            bool jumpPressed = (kb != null && kb.spaceKey.wasPressedThisFrame)
                || (_touch != null && _touch.TryConsumeJump());

            bool jetHeld = (kb != null && kb.spaceKey.isPressed)
                || (_touch != null && _touch.IsJetpackHeld);

            UpdateInteractPrompt();

            if (interactPressed)
            {
                HandleInteract();
            }

            if (blinkPressed)
            {
                TryPhaseBlink(kb);
            }

            if (grapplePressed)
            {
                if (_isGrappling)
                {
                    ReleaseGrapple(applyVaultBoost: true);
                }
                else
                {
                    TryStartGrapple();
                }
            }

            if (_activeLadder != null)
            {
                TickLadder(kb, jumpPressed);
                return;
            }

            if (_activeZipline != null)
            {
                TickZipline(jumpPressed);
                return;
            }

            if (_isGrappling)
            {
                TickGrapple(jumpPressed);
                return;
            }

            if (jumpPressed && TryMantleOrVault())
            {
                return;
            }

            TickJetpack(jetHeld);
        }

        private void TickCooldowns()
        {
            if (_grappleCooldownRemaining > 0f)
            {
                _grappleCooldownRemaining = Mathf.Max(0f, _grappleCooldownRemaining - Time.deltaTime);
            }

            if (_blinkCharges < blinkMaxCharges)
            {
                _blinkRechargeTimer += Time.deltaTime;
                if (_blinkRechargeTimer >= blinkRechargeSec)
                {
                    _blinkRechargeTimer = 0f;
                    _blinkCharges++;
                }
            }
            else
            {
                _blinkRechargeTimer = 0f;
            }
        }

        private void UpdateJumpPads()
        {
            if (_activeZipline != null)
            {
                return;
            }

            if (ArenaJumpPad.TryConsumeLaunch(transform.position, out Vector3 launchVelocity))
            {
                _isGrappling = false;
                if (_grappleLine != null)
                {
                    _grappleLine.enabled = false;
                }

                _fps.SetExternalVelocity(launchVelocity);
                _fovKick = 10f;
                EnsureOptionalHudAndFeel();
                _traversalJuice?.TriggerJumpPadLaunch(1.0f, 6.0f, false);
                _matchRuntime?.RecordTraversalObstacle(LevelObstacleType.JumpPad);
            }
        }

        private void UpdateHazardZones()
        {
            EnsureOptionalHudAndFeel();
            bool inside = ArenaHazardZone.IsInsideAny(transform.position, out float dps);
            if (inside)
            {
                if (!_inHazardZone)
                {
                    _inHazardZone = true;
                    _hazardTickTimer = 0f;
                    _traversalJuice?.SetHazardZoneActive(true, 1.0f);
                    _matchRuntime?.RecordHazardZoneHit(dps * 0.5f);
                }

                _hazardTickTimer += Time.deltaTime;
                if (_hazardTickTimer >= 0.75f)
                {
                    _hazardTickTimer = 0f;
                    _traversalJuice?.TriggerHazardPulse(1.0f, false);
                    _matchRuntime?.RecordHazardZoneHit(dps * 0.5f);
                }
            }
            else if (_inHazardZone)
            {
                _inHazardZone = false;
                _traversalJuice?.SetHazardZoneActive(false, 0f);
            }
        }

        private void EnsureOptionalHudAndFeel()
        {
            if (_traversalJuice == null)
            {
                _traversalJuice = UnityEngine.Object.FindFirstObjectByType<TraversalJuiceFeedback>();
            }
            if (_sectorHud == null)
            {
                BindSectorHud(UnityEngine.Object.FindFirstObjectByType<Level1SectorHudController>());
            }
            if (_matchRuntime == null)
            {
                _matchRuntime = UnityEngine.Object.FindFirstObjectByType<ArenaMatchRuntime>();
            }
        }

        private void BindSectorHud(Level1SectorHudController hud)
        {
            if (_sectorHud == hud)
            {
                return;
            }

            if (_sectorHud != null)
            {
                _sectorHud.OnPromptTapped -= HandlePromptBannerTapped;
            }

            _sectorHud = hud;
            if (_sectorHud != null)
            {
                _sectorHud.OnPromptTapped += HandlePromptBannerTapped;
            }
        }

        private void HandlePromptBannerTapped()
        {
            ArenaTouchControls.NotifyInteractFromUi();
            HandleInteract();
        }

        private void UpdateBlinkTrailAndFov()
        {
            if (_blinkTrailTimer > 0f)
            {
                _blinkTrailTimer -= Time.deltaTime;
                if (_blinkTrailTimer <= 0f && _blinkTrail != null)
                {
                    _blinkTrail.enabled = false;
                }
            }

            if (_fovKick > 0f)
            {
                _fovKick = Mathf.Lerp(_fovKick, 0f, 10f * Time.deltaTime);
                if (_fovKick < 0.1f)
                {
                    _fovKick = 0f;
                }
            }

            if (_fps.ViewCamera != null)
            {
                _fps.ViewCamera.fieldOfView = 72f + _fovKick;
            }
        }

        private void UpdateInteractPrompt()
        {
            EnsureOptionalHudAndFeel();

            if (_inHazardZone)
            {
                _interactPrompt = Level1SectorHudController.PromptHazardZone;
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: true);
                return;
            }

            if (_activeLadder != null)
            {
                _interactPrompt = "[W/S] CLIMB  //  [SPACE] DISMOUNT";
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            if (_activeZipline != null)
            {
                _interactPrompt = "[SPACE] DISMOUNT ZIPLINE";
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            bool useTapHint = ArenaTouchControls.IsTouchMobileActive;
            string interactTag = useTapHint ? "[TAP]" : "[F]";

            ArenaLadder ladder = ArenaLadder.FindNearest(transform.position + Vector3.up * 0.9f, 2.5f);
            if (ladder != null)
            {
                _interactPrompt = useTapHint ? "[TAP] CLIMB LADDER" : Level1SectorHudController.PromptClimbLadder;
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            if (ArenaMantleLedge.FindNearest(transform.position) != null)
            {
                _interactPrompt = Level1SectorHudController.PromptMantle;
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            if (ArenaVaultBarricade.FindNearest(transform.position) != null)
            {
                _interactPrompt = Level1SectorHudController.PromptVault;
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            Vector3 eyePos = _fps.ViewCamera != null ? _fps.ViewCamera.transform.position : transform.position + Vector3.up * 1.4f;
            if (ArenaZipline.FindNearestEntry(eyePos, 3.6f, out _, out _, out _))
            {
                _interactPrompt = $"{interactTag} RIDE ZIPLINE";
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            ArenaDoor door = ArenaDoor.FindNearest(transform.position, 5.2f);
            if (door != null)
            {
                if (door.IsSealed)
                {
                    _interactPrompt = "BLAST DOOR SEALED";
                }
                else if (door.CanBeSealed)
                {
                    _interactPrompt = $"{interactTag} SEAL BLAST DOOR";
                }
                else
                {
                    _interactPrompt = door.IsOpen ? $"{interactTag} CLOSE BLAST DOOR" : $"{interactTag} OPEN BLAST DOOR";
                }
                _sectorHud?.ShowTraversalPrompt(_interactPrompt, isHazardWarning: false);
                return;
            }

            _interactPrompt = string.Empty;
            _sectorHud?.HideTraversalPrompt();
        }

        private void HandleInteract()
        {
            if (_activeLadder != null)
            {
                _activeLadder = null;
                return;
            }

            if (_activeZipline != null)
            {
                DismountZipline(withJumpBoost: false);
                return;
            }

            ArenaLadder ladder = ArenaLadder.FindNearest(transform.position + Vector3.up * 0.9f, 2.5f);
            if (ladder != null)
            {
                _activeLadder = ladder;
                _ladderRungAccum = 0f;
                _isGrappling = false;
                if (_grappleLine != null)
                {
                    _grappleLine.enabled = false;
                }
                _fps.SetExternalVelocity(Vector3.zero);
                return;
            }

            Vector3 eyePos = _fps.ViewCamera != null ? _fps.ViewCamera.transform.position : transform.position + Vector3.up * 1.4f;
            if (ArenaZipline.FindNearestEntry(eyePos, 3.6f, out ArenaZipline zip, out bool startToEnd, out float progress))
            {
                _isGrappling = false;
                if (_grappleLine != null)
                {
                    _grappleLine.enabled = false;
                }

                _activeZipline = zip;
                _zipStartToEnd = startToEnd;
                _zipProgress = progress;
                _zipTotalLength = Mathf.Max(1f, Vector3.Distance(zip.StartPoint, zip.EndPoint));
                _fps.SetExternalVelocity(Vector3.zero);
                return;
            }

            ArenaDoor door = ArenaDoor.FindNearest(transform.position, 5.2f);
            if (door != null)
            {
                door.ToggleManual();
            }
        }

        private void TickZipline(bool jumpPressed)
        {
            if (jumpPressed)
            {
                DismountZipline(withJumpBoost: true);
                return;
            }

            _zipProgress += (_activeZipline.RideSpeed / _zipTotalLength) * Time.deltaTime;
            Vector3 from = _zipStartToEnd ? _activeZipline.StartPoint : _activeZipline.EndPoint;
            Vector3 to = _zipStartToEnd ? _activeZipline.EndPoint : _activeZipline.StartPoint;
            Vector3 cablePos = Vector3.Lerp(from, to, Mathf.Clamp01(_zipProgress));

            // Keep player body slightly beneath the overhead cable
            Vector3 desiredPlayerPos = cablePos - Vector3.up * 1.75f;
            _cc.Move(desiredPlayerPos - transform.position);

            if (_zipProgress >= 1f)
            {
                DismountZipline(withJumpBoost: true);
            }
        }

        private void DismountZipline(bool withJumpBoost)
        {
            if (_activeZipline == null)
            {
                return;
            }

            Vector3 from = _zipStartToEnd ? _activeZipline.StartPoint : _activeZipline.EndPoint;
            Vector3 to = _zipStartToEnd ? _activeZipline.EndPoint : _activeZipline.StartPoint;
            Vector3 dir = (to - from).normalized;

            _activeZipline = null;
            if (withJumpBoost)
            {
                _fps.SetExternalVelocity(dir * 9.5f + Vector3.up * 6.5f);
            }
        }

        private void TryStartGrapple()
        {
            if (_grappleCooldownRemaining > 0f || _fps.ViewCamera == null)
            {
                return;
            }

            Transform cam = _fps.ViewCamera.transform;
            bool found = ArenaGrappleAnchor.TryFindBestAnchor(cam.position, cam.forward, grappleMaxRange, 14f, out Vector3 target);
            if (!found && Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, grappleMaxRange))
            {
                if (hit.distance > 3f)
                {
                    target = hit.point;
                    found = true;
                }
            }

            if (!found)
            {
                return;
            }

            _activeZipline = null;
            _isGrappling = true;
            _grapplePoint = target;
            _grappleCooldownRemaining = grappleCooldown;
            EnsureGrappleLine();
            _grappleLine.enabled = true;
        }

        private void TickGrapple(bool jumpPressed)
        {
            if (jumpPressed)
            {
                ReleaseGrapple(applyVaultBoost: true);
                return;
            }

            Vector3 toTarget = _grapplePoint - (transform.position + Vector3.up * 1.1f);
            float dist = toTarget.magnitude;
            if (dist <= 2.4f)
            {
                ReleaseGrapple(applyVaultBoost: true);
                return;
            }

            Vector3 pullDir = toTarget.normalized;
            _cc.Move(pullDir * (grapplePullSpeed * Time.deltaTime));

            if (_grappleLine != null)
            {
                Vector3 handStart = _fps.ViewCamera != null
                    ? _fps.ViewCamera.transform.position + _fps.ViewCamera.transform.right * 0.25f - Vector3.up * 0.15f
                    : transform.position + Vector3.up * 1.3f;
                _grappleLine.SetPosition(0, handStart);
                _grappleLine.SetPosition(1, _grapplePoint);
            }
        }

        private void ReleaseGrapple(bool applyVaultBoost)
        {
            Vector3 exitDir = (_grapplePoint - transform.position).normalized;
            _isGrappling = false;
            if (_grappleLine != null)
            {
                _grappleLine.enabled = false;
            }

            if (applyVaultBoost)
            {
                _fps.SetExternalVelocity(exitDir * 7.5f + Vector3.up * 6.5f);
            }
        }

        private void TickJetpack(bool jetHeld)
        {
            if (_cc.isGrounded)
            {
                _isJetting = false;
                if (_jetRechargeDelayTimer > 0f)
                {
                    _jetRechargeDelayTimer -= Time.deltaTime;
                }
                else
                {
                    _jetFuel = Mathf.Min(maxJetFuel, _jetFuel + jetRechargePerSec * Time.deltaTime);
                }
                return;
            }

            if (jetHeld && _jetFuel > 1f)
            {
                _isJetting = true;
                _jetFuel = Mathf.Max(0f, _jetFuel - jetBurnPerSec * Time.deltaTime);
                _jetRechargeDelayTimer = 0.55f;
                _fps.AddVerticalThrust(jetThrustAccel * Time.deltaTime, jetMaxUpSpeed);
            }
            else
            {
                _isJetting = false;
            }
        }

        private void TryPhaseBlink(Keyboard kb)
        {
            if (_blinkCharges <= 0 || _fps.ViewCamera == null)
            {
                return;
            }

            _activeZipline = null;
            if (_isGrappling)
            {
                ReleaseGrapple(applyVaultBoost: false);
            }

            _blinkCharges--;

            Vector3 moveDir = Vector3.zero;
            if (kb != null)
            {
                float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
                {
                    moveDir = (transform.right * h + transform.forward * v).normalized;
                }
            }

            if (moveDir.sqrMagnitude < 0.01f)
            {
                moveDir = _fps.ViewCamera.transform.forward;
            }

            Vector3 startPos = transform.position + Vector3.up * 1.1f;
            const int subSteps = 8;
            Vector3 stepMove = moveDir * (blinkDistance / subSteps);
            for (int i = 0; i < subSteps; i++)
            {
                _cc.Move(stepMove);
            }

            // Slight vertical cushion so blinking across gaps holds height
            _fps.SetExternalVelocity(moveDir * 5.5f + Vector3.up * 2.2f);
            _fovKick = 14f;

            EnsureBlinkTrail();
            _blinkTrail.SetPosition(0, startPos);
            _blinkTrail.SetPosition(1, transform.position + Vector3.up * 1.1f);
            _blinkTrail.enabled = true;
            _blinkTrailTimer = 0.28f;
        }

        private void TickLadder(Keyboard kb, bool jumpPressed)
        {
            if (_activeLadder == null)
            {
                return;
            }

            if (jumpPressed)
            {
                Vector3 pushOff = _activeLadder.ClimbNormal * 5.2f + Vector3.up * 6.0f;
                _activeLadder = null;
                _fps.SetExternalVelocity(pushOff);
                return;
            }

            float verticalInput = 0f;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) verticalInput += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) verticalInput -= 1f;
            }

            float climbSpeed = 5.4f;
            Vector3 move = Vector3.up * (verticalInput * climbSpeed * Time.deltaTime);
            _cc.Move(move);

            if (Mathf.Abs(verticalInput) > 0.1f)
            {
                _ladderRungAccum += Mathf.Abs(move.y);
                if (_ladderRungAccum >= 0.65f)
                {
                    _ladderRungAccum = 0f;
                    EnsureOptionalHudAndFeel();
                    _traversalJuice?.TriggerClimbRungTick(1.0f, false);
                }
            }

            if (transform.position.y >= _activeLadder.TopPosition.y - 0.15f)
            {
                Vector3 topVault = transform.forward * 4.5f + Vector3.up * 4.5f;
                _activeLadder = null;
                _fps.SetExternalVelocity(topVault);
                EnsureOptionalHudAndFeel();
                _traversalJuice?.TriggerMantleVault(isVault: false, strength: 1.0f, dispatchAudio: false);
                _matchRuntime?.RecordTraversalObstacle(LevelObstacleType.LadderClimb);
            }
            else if (transform.position.y <= _activeLadder.BottomPosition.y - 0.35f && verticalInput < 0f)
            {
                _activeLadder = null;
            }
        }

        private bool TryMantleOrVault()
        {
            ArenaMantleLedge ledge = ArenaMantleLedge.FindNearest(transform.position);
            if (ledge != null)
            {
                Vector3 toTop = ledge.TopLandingPosition - transform.position;
                Vector3 horiz = new Vector3(toTop.x, 0f, toTop.z).normalized;
                _fps.SetExternalVelocity(horiz * 5.8f + Vector3.up * 8.2f);
                _fovKick = 6f;
                EnsureOptionalHudAndFeel();
                _traversalJuice?.TriggerMantleVault(isVault: false, strength: 1.0f, dispatchAudio: false);
                _matchRuntime?.RecordTraversalObstacle(LevelObstacleType.MantleLedge);
                return true;
            }

            ArenaVaultBarricade vault = ArenaVaultBarricade.FindNearest(transform.position);
            if (vault != null)
            {
                Vector3 forward = transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
                _fps.SetExternalVelocity(forward.normalized * 7.2f + Vector3.up * (vault.VaultHeight * 4.2f));
                _fovKick = 5f;
                EnsureOptionalHudAndFeel();
                _traversalJuice?.TriggerMantleVault(isVault: true, strength: 1.1f, dispatchAudio: false);
                _matchRuntime?.RecordTraversalObstacle(LevelObstacleType.VaultBarricade);
                return true;
            }

            return false;
        }

        private void EnsureGrappleLine()
        {
            if (_grappleLine != null)
            {
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            _grappleMat = new Material(shader) { name = "Mat_GrappleCable" };
            _grappleMat.color = new Color(0.20f, 0.92f, 1.0f, 1f);

            var go = new GameObject("GrappleCable_Line");
            _grappleLine = go.AddComponent<LineRenderer>();
            _grappleLine.positionCount = 2;
            _grappleLine.startWidth = 0.045f;
            _grappleLine.endWidth = 0.03f;
            _grappleLine.useWorldSpace = true;
            _grappleLine.sharedMaterial = _grappleMat;
            _grappleLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _grappleLine.receiveShadows = false;
            _grappleLine.enabled = false;
        }

        private void EnsureBlinkTrail()
        {
            if (_blinkTrail != null)
            {
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            _blinkMat = new Material(shader) { name = "Mat_PhaseBlinkTrail" };
            _blinkMat.color = new Color(0.55f, 0.38f, 1.0f, 1f);

            var go = new GameObject("PhaseBlink_Trail");
            _blinkTrail = go.AddComponent<LineRenderer>();
            _blinkTrail.positionCount = 2;
            _blinkTrail.startWidth = 0.22f;
            _blinkTrail.endWidth = 0.06f;
            _blinkTrail.useWorldSpace = true;
            _blinkTrail.sharedMaterial = _blinkMat;
            _blinkTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _blinkTrail.receiveShadows = false;
            _blinkTrail.enabled = false;
        }
    }
}
