using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Match;
using FPS.Core.Story;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaRuntimeBootstrap : MonoBehaviour
    {
        private static readonly string[] BotWeaponIds =
        {
            "wpn_ar9_pulse",
            "wpn_vectork_smg",
            "wpn_breacher12_shotgun"
        };

        [SerializeField] private float botMoveSpeed = 3.2f;
        [SerializeField] private float arenaHalfSize = 36f;

        private readonly List<BotRuntime> _bots = new List<BotRuntime>();
        private readonly List<BotNavState> _botNav = new List<BotNavState>();
        private readonly List<Vector3> _alphaSpawns = new List<Vector3>();
        private readonly List<Vector3> _bravoSpawns = new List<Vector3>();
        private readonly List<Vector3> _capturePoints = new List<Vector3>();
        private readonly List<Vector3> _storyCheckpoints = new List<Vector3>();
        private readonly List<Renderer> _storyCheckpointRenderers = new List<Renderer>();
        private readonly List<Vector3> _storyAmbushPositions = new List<Vector3>();
        private readonly List<Vector3> _patrolWaypoints = new List<Vector3>();
        private OperatorRegistry _operators;
        private GameMode _mode;
        private Material _reachedCheckpointMaterial;

        public IReadOnlyList<BotRuntime> Bots => _bots;
        public IReadOnlyList<Vector3> AlphaSpawns => _alphaSpawns;
        public IReadOnlyList<Vector3> BravoSpawns => _bravoSpawns;
        public IReadOnlyList<Vector3> CapturePoints => _capturePoints;
        public IReadOnlyList<Vector3> StoryCheckpoints => _storyCheckpoints;
        public GameMode Mode => _mode;

        private void Start()
        {
            int savedMode = PlayerPrefs.GetInt(StudioBootstrap.SelectedGameModePrefKey, (int)GameMode.TeamDeathmatch);
            _mode = (GameMode)Mathf.Clamp(savedMode, (int)GameMode.TeamDeathmatch, (int)GameMode.Story);
            _operators = OperatorCatalogLoader.LoadOrDefault();

            BuildArenaLayout();
            SpawnParticipants();
        }

        private void Update()
        {
            UpdateBots();
        }

        private void BuildArenaLayout()
        {
            int storyMissionIndex = PlayerPrefs.GetInt(StudioBootstrap.SelectedStoryMissionIndexPrefKey, 0);
            float effectiveHalfSize = (_mode == GameMode.Story && storyMissionIndex == 0)
                ? LevelOneLayoutBlueprint.HalfSizeMeters
                : arenaHalfSize;
            ArenaLevelBuilder.BuildOutput built = ArenaLevelBuilder.Build(effectiveHalfSize, _mode, storyMissionIndex);
            _alphaSpawns.AddRange(built.AlphaSpawns);
            _bravoSpawns.AddRange(built.BravoSpawns);
            _capturePoints.AddRange(built.CapturePoints);
            _storyCheckpoints.AddRange(built.StoryCheckpoints);
            _storyCheckpointRenderers.AddRange(built.StoryCheckpointRenderers);
            _storyAmbushPositions.AddRange(built.StoryAmbushPositions);
            _patrolWaypoints.AddRange(built.PatrolWaypoints);
        }

        public void MarkStoryCheckpointReached(int index)
        {
            if (index >= 0 && index < _storyCheckpointRenderers.Count && _storyCheckpointRenderers[index] != null)
            {
                if (_reachedCheckpointMaterial == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                    _reachedCheckpointMaterial = new Material(shader) { name = "Arena_CheckpointReached" };
                    _reachedCheckpointMaterial.color = new Color(0.22f, 0.92f, 0.42f);
                }

                _storyCheckpointRenderers[index].sharedMaterial = _reachedCheckpointMaterial;
            }

            if (_mode == GameMode.Story)
            {
                Level1Sector sector = index switch
                {
                    0 => Level1Sector.CargoYard,
                    1 => Level1Sector.CargoYard,
                    2 => Level1Sector.ReactorConduit,
                    3 => Level1Sector.ReactorConduit,
                    _ => Level1Sector.ExtractionOverlook
                };

                Light dirLight = UnityEngine.Object.FindFirstObjectByType<Light>();
                TacticalArenaLightingHelper.ApplyLevel1SectorLighting(sector, dirLight);
            }
        }

        private void SpawnParticipants()
        {
            DemoteExistingSceneCameras();

            if (_mode == GameMode.Story)
            {
                for (int i = 0; i < _storyAmbushPositions.Count; i++)
                {
                    AddBot("BOT_" + (i + 1), _storyAmbushPositions[i], TeamId.Bravo, i);
                }
            }
            else
            {
                for (int i = 0; i < 7; i++)
                {
                    TeamId team = i < 3 ? TeamId.Alpha : TeamId.Bravo;
                    List<Vector3> spawns = team == TeamId.Alpha ? _alphaSpawns : _bravoSpawns;
                    Vector3 position = spawns[i % spawns.Count];
                    position.z += team == TeamId.Alpha ? 2.5f : -2.5f;

                    AddBot("BOT_" + (i + 1), position, team, i);
                }
            }

            Vector3 playerSpawn = _alphaSpawns.Count > 0 ? _alphaSpawns[0] : new Vector3(-24f, 0.5f, -24f);
            GameObject localPlayer = new GameObject(
                "Local_Player",
                typeof(CharacterController),
                typeof(ArenaFirstPersonController),
                typeof(ArenaTraversalController));
            localPlayer.transform.position = playerSpawn;

            string selectedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, "op_vanguard");
            OperatorCharacterInstance localAvatar = OperatorViewLoader.SpawnOperator(
                _operators,
                selectedOperator,
                TeamAffiliation.Alpha,
                worldPosition: playerSpawn);
            localAvatar.transform.SetParent(localPlayer.transform, worldPositionStays: false);
            localAvatar.transform.localPosition = Vector3.zero;
            localAvatar.transform.localRotation = Quaternion.identity;
            SetLayerRecursively(localAvatar.gameObject, 8);
            ArenaFirstPersonController controller = localPlayer.GetComponent<ArenaFirstPersonController>();
            if (controller.ViewCamera != null)
            {
                controller.ViewCamera.cullingMask &= ~(1 << 8);
            }
        }

        private void AddBot(string name, Vector3 position, TeamId team, int botIndex)
        {
            GameObject botObj = CreateBot(name, position, team, botIndex);
            var runtime = new BotRuntime(botObj, team);
            _bots.Add(runtime);
            _botNav.Add(new BotNavState
            {
                Combatant = botObj.GetComponent<BotCombatant>(),
                WaypointIndex = botIndex % Mathf.Max(1, _patrolWaypoints.Count),
                RetargetAt = Time.time + Random.Range(1.5f, 4.0f)
            });
        }

        private GameObject CreateBot(string name, Vector3 position, TeamId team, int botIndex)
        {
            Vector3 groundedPosition = GroundBotPosition(position);
            TeamAffiliation affiliation = team == TeamId.Alpha ? TeamAffiliation.Alpha : TeamAffiliation.Bravo;
            // All bots use the saved op_vanguard prefab (OperatorViewLoader resolves op_vanguard directly or via fallback).
            string operatorId = team == TeamId.Bravo ? "op_mercenary" : "op_aegis";
            OperatorCharacterInstance character = OperatorViewLoader.SpawnOperator(
                _operators,
                operatorId,
                affiliation,
                worldPosition: groundedPosition);
            GameObject bot = character.gameObject;
            bot.name = name;

            float scaleY = Mathf.Max(0.01f, Mathf.Abs(bot.transform.localScale.y));
            float scaleXZ = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(bot.transform.localScale.x), Mathf.Abs(bot.transform.localScale.z)));
            CapsuleCollider hitbox = bot.AddComponent<CapsuleCollider>();
            hitbox.height = 1.8f / scaleY;
            hitbox.radius = 0.34f / scaleXZ;
            hitbox.center = new Vector3(0f, 0.9f / scaleY, 0f);

            BotCombatant combatant = bot.AddComponent<BotCombatant>();
            combatant.Initialize(team, groundedPosition);

            Transform muzzle = AttachBotWeapon(bot, BotWeaponIds[botIndex % BotWeaponIds.Length]);
            combatant.SetMuzzleTransform(muzzle);
            return bot;
        }

        private static Vector3 GroundBotPosition(Vector3 position)
        {
            Vector3 rayOrigin = position + Vector3.up * 2.5f;
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 8.0f, ~0, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0)
            {
                return position;
            }

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null)
                {
                    continue;
                }

                Transform root = col.transform.root;
                if (root != null && (root.name == "Local_Player" || root.GetComponent<BotCombatant>() != null))
                {
                    continue;
                }

                return new Vector3(position.x, hits[i].point.y, position.z);
            }

            return position;
        }

        private static Transform AttachBotWeapon(GameObject bot, string weaponId)
        {
            GameObject weaponPrefab = Resources.Load<GameObject>("Weapons/" + weaponId);
            if (weaponPrefab == null)
            {
                return null;
            }

            Animator animator = bot.GetComponentInChildren<Animator>();
            Transform rightHand = animator != null && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.RightHand)
                : null;

            GameObject weaponInstance = Instantiate(weaponPrefab);
            weaponInstance.name = "BotWeapon_" + weaponId;

            if (rightHand != null)
            {
                Vector3 parentScale = rightHand.lossyScale;
                float invX = 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.x));
                float invY = 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.y));
                float invZ = 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.z));

                weaponInstance.transform.SetParent(rightHand, worldPositionStays: false);
                weaponInstance.transform.localPosition = new Vector3(0.02f * invX, 0.04f * invY, 0.08f * invZ);
                weaponInstance.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                weaponInstance.transform.localScale = new Vector3(invX, invY, invZ);

                var leftGrip = new GameObject("LeftHandGrip");
                leftGrip.transform.SetParent(weaponInstance.transform, false);
                leftGrip.transform.localPosition = new Vector3(0f, 0.02f, 0.28f);
            }
            else
            {
                weaponInstance.transform.SetParent(bot.transform, worldPositionStays: false);
                weaponInstance.transform.localPosition = new Vector3(0.26f, 1.25f, 0.35f);
                weaponInstance.transform.localRotation = Quaternion.identity;
                weaponInstance.transform.localScale = Vector3.one;
            }
            Collider[] colliders = weaponInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            return FindChildRecursive(weaponInstance.transform, "Muzzle");
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }
            if (root.name == targetName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private void UpdateBots()
        {
            for (int i = 0; i < _bots.Count; i++)
            {
                BotRuntime bot = _bots[i];
                if (bot.Instance == null)
                {
                    continue;
                }

                BotNavState nav = i < _botNav.Count ? _botNav[i] : null;
                if (nav != null && nav.Combatant != null && !nav.Combatant.IsAlive)
                {
                    if (bot.Animator != null)
                    {
                        bot.Animator.SetFloat("Speed", 0f);
                    }
                    continue;
                }

                Vector3 target = ResolveBotTarget(bot, nav, i);
                Vector3 toTarget = target - bot.Instance.transform.position;
                toTarget.y = 0f;

                bool arrived = toTarget.sqrMagnitude <= 4.0f;
                if (arrived && nav != null && _patrolWaypoints.Count > 0)
                {
                    nav.WaypointIndex = (nav.WaypointIndex + 1) % _patrolWaypoints.Count;
                    nav.RetargetAt = Time.time + 5.0f;
                    target = _patrolWaypoints[nav.WaypointIndex];
                    toTarget = target - bot.Instance.transform.position;
                    toTarget.y = 0f;
                }

                bool moving = toTarget.sqrMagnitude > 0.5f;
                if (moving)
                {
                    Vector3 desiredDir = toTarget.normalized;
                    Vector3 steerDir = SteerAroundObstacles(bot.Instance.transform.position, desiredDir, nav);
                    Vector3 nextPos = bot.Instance.transform.position + steerDir * (botMoveSpeed * Time.deltaTime);

                    float clamped = arenaHalfSize - 1.5f;
                    nextPos.x = Mathf.Clamp(nextPos.x, -clamped, clamped);
                    nextPos.z = Mathf.Clamp(nextPos.z, -clamped, clamped);

                    if (Physics.Raycast(nextPos + Vector3.up * 1.4f, Vector3.down, out RaycastHit groundHit, 4.0f))
                    {
                        if (Mathf.Abs(groundHit.point.y - bot.Instance.transform.position.y) <= 1.25f)
                        {
                            nextPos.y = groundHit.point.y;
                        }
                    }

                    bot.Instance.transform.position = nextPos;
                    bot.Instance.transform.rotation = Quaternion.Slerp(
                        bot.Instance.transform.rotation,
                        Quaternion.LookRotation(steerDir),
                        6f * Time.deltaTime);
                }

                if (bot.Animator != null)
                {
                    bot.Animator.SetFloat("Speed", moving ? botMoveSpeed : 0f);
                }
            }
        }

        private Vector3 ResolveBotTarget(BotRuntime bot, BotNavState nav, int botIndex)
        {
            if (_mode == GameMode.Domination && _capturePoints.Count > 0)
            {
                return _capturePoints[botIndex % _capturePoints.Count];
            }

            if (_mode == GameMode.Story && _storyCheckpoints.Count > 0)
            {
                return _storyCheckpoints[botIndex % _storyCheckpoints.Count];
            }

            if (_patrolWaypoints.Count > 0 && nav != null)
            {
                if (Time.time >= nav.RetargetAt)
                {
                    nav.WaypointIndex = (nav.WaypointIndex + Random.Range(1, 4)) % _patrolWaypoints.Count;
                    nav.RetargetAt = Time.time + Random.Range(4.0f, 7.5f);
                }

                return _patrolWaypoints[nav.WaypointIndex];
            }

            return bot.Team == TeamId.Alpha
                ? (_bravoSpawns.Count > 0 ? _bravoSpawns[0] : Vector3.zero)
                : (_alphaSpawns.Count > 0 ? _alphaSpawns[0] : Vector3.zero);
        }

        private Vector3 SteerAroundObstacles(Vector3 position, Vector3 desiredDir, BotNavState nav)
        {
            Vector3 probeOrigin = position + Vector3.up * 1.0f;
            if (!Physics.SphereCast(probeOrigin, 0.35f, desiredDir, out RaycastHit hit, 2.2f))
            {
                return desiredDir;
            }

            // Do not steer away from sliding doors (they open automatically) or players/bots.
            if (hit.collider.GetComponentInParent<ArenaDoor>() != null || hit.collider.GetComponentInParent<BotCombatant>() != null)
            {
                return desiredDir;
            }

            Vector3 rightSide = Quaternion.Euler(0f, 55f, 0f) * desiredDir;
            if (!Physics.Raycast(probeOrigin, rightSide, 2.2f))
            {
                return rightSide;
            }

            Vector3 leftSide = Quaternion.Euler(0f, -55f, 0f) * desiredDir;
            if (!Physics.Raycast(probeOrigin, leftSide, 2.2f))
            {
                return leftSide;
            }

            if (nav != null && _patrolWaypoints.Count > 0)
            {
                nav.WaypointIndex = (nav.WaypointIndex + 1) % _patrolWaypoints.Count;
                nav.RetargetAt = Time.time + 3.0f;
            }

            return Quaternion.Euler(0f, 110f, 0f) * desiredDir;
        }

        private static void DemoteExistingSceneCameras()
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera cam in cameras)
            {
                cam.depth = -10f;
                cam.enabled = false;
                if (cam.TryGetComponent(out AudioListener listener))
                {
                    listener.enabled = false;
                }
            }
        }

        private sealed class BotNavState
        {
            public BotCombatant Combatant;
            public int WaypointIndex;
            public float RetargetAt;
        }

        public readonly struct BotRuntime
        {
            public GameObject Instance { get; }
            public TeamId Team { get; }
            public Animator Animator { get; }

            public BotRuntime(GameObject instance, TeamId team)
            {
                Instance = instance;
                Team = team;
                Animator = instance != null ? instance.GetComponentInChildren<Animator>() : null;
            }
        }
    }
}
