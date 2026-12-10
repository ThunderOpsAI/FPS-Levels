using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Match;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaRuntimeBootstrap : MonoBehaviour
    {
        [SerializeField] private float botMoveSpeed = 2.2f;
        [SerializeField] private float arenaHalfSize = 18f;

        private readonly List<BotRuntime> _bots = new List<BotRuntime>();
        private readonly List<Vector3> _alphaSpawns = new List<Vector3>();
        private readonly List<Vector3> _bravoSpawns = new List<Vector3>();
        private readonly List<Vector3> _capturePoints = new List<Vector3>();
        private readonly List<Vector3> _storyCheckpoints = new List<Vector3>();
        private readonly List<Renderer> _storyCheckpointRenderers = new List<Renderer>();
        private OperatorRegistry _operators;
        private GameMode _mode;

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
            SetupArenaLighting();

            CreatePrimitiveCube("Arena_Floor", Vector3.zero, new Vector3(arenaHalfSize * 2f, 0.2f, arenaHalfSize * 2f), 0x1a2028);

            CreatePrimitiveCube("Arena_Wall_North", new Vector3(0f, 1.5f, arenaHalfSize), new Vector3(arenaHalfSize * 2f, 3f, 0.4f), 0x303a46);
            CreatePrimitiveCube("Arena_Wall_South", new Vector3(0f, 1.5f, -arenaHalfSize), new Vector3(arenaHalfSize * 2f, 3f, 0.4f), 0x303a46);
            CreatePrimitiveCube("Arena_Wall_West", new Vector3(-arenaHalfSize, 1.5f, 0f), new Vector3(0.4f, 3f, arenaHalfSize * 2f), 0x303a46);
            CreatePrimitiveCube("Arena_Wall_East", new Vector3(arenaHalfSize, 1.5f, 0f), new Vector3(0.4f, 3f, arenaHalfSize * 2f), 0x303a46);

            Vector3[] coverPositions =
            {
                new Vector3(-9f, 0.8f, -5f), new Vector3(9f, 0.8f, 5f),
                new Vector3(-5f, 0.8f, 9f), new Vector3(5f, 0.8f, -9f),
                new Vector3(0f, 0.8f, 0f)
            };

            for (int i = 0; i < coverPositions.Length; i++)
            {
                CreatePrimitiveCube("Arena_Cover_" + i, coverPositions[i], new Vector3(4f, 1.6f, 1.2f), 0x46515f);
            }

            for (int i = 0; i < 4; i++)
            {
                _alphaSpawns.Add(new Vector3(-14f + i * 1.5f, 1f, -14f));
                _bravoSpawns.Add(new Vector3(14f - i * 1.5f, 1f, 14f));
            }

            if (_mode == GameMode.Domination)
            {
                _capturePoints.Add(new Vector3(-10f, 0.5f, 0f));
                _capturePoints.Add(new Vector3(0f, 0.5f, 0f));
                _capturePoints.Add(new Vector3(10f, 0.5f, 0f));

                for (int i = 0; i < _capturePoints.Count; i++)
                {
                    CreateCapturePoint("CapturePoint_" + (char)('A' + i), _capturePoints[i]);
                }
            }
            else if (_mode == GameMode.Story)
            {
                _storyCheckpoints.Add(new Vector3(-3f, 0.5f, -6f));
                _storyCheckpoints.Add(new Vector3(3f, 0.5f, 2f));
                _storyCheckpoints.Add(new Vector3(0f, 0.5f, 12f));

                for (int i = 0; i < _storyCheckpoints.Count; i++)
                {
                    _storyCheckpointRenderers.Add(
                        CreateObjectiveBeacon("StoryCheckpoint_" + (i + 1), _storyCheckpoints[i], new Color(0.18f, 0.85f, 0.98f)));
                }
            }
        }

        public void MarkStoryCheckpointReached(int index)
        {
            if (index >= 0 && index < _storyCheckpointRenderers.Count && _storyCheckpointRenderers[index] != null)
            {
                _storyCheckpointRenderers[index].sharedMaterial = CreateColorMaterial(new Color(0.22f, 0.92f, 0.42f));
            }
        }

        private void SpawnParticipants()
        {
            DemoteExistingSceneCameras();

            if (_mode == GameMode.Story)
            {
                Vector3[] ambushPositions =
                {
                    new Vector3(-5f, 1f, -3f),
                    new Vector3(6f, 1f, -4f),
                    new Vector3(-7f, 1f, 4f),
                    new Vector3(7f, 1f, 5f),
                    new Vector3(-4f, 1f, 12f),
                    new Vector3(4f, 1f, 12f)
                };

                for (int i = 0; i < ambushPositions.Length; i++)
                {
                    _bots.Add(new BotRuntime(CreateBot("BOT_" + (i + 1), ambushPositions[i], TeamId.Bravo), TeamId.Bravo));
                }
            }
            else
            {
                for (int i = 0; i < 7; i++)
                {
                    TeamId team = i < 3 ? TeamId.Alpha : TeamId.Bravo;
                    List<Vector3> spawns = team == TeamId.Alpha ? _alphaSpawns : _bravoSpawns;
                    Vector3 position = spawns[i % spawns.Count];
                    position.z += team == TeamId.Alpha ? 1.5f : -1.5f;

                    _bots.Add(new BotRuntime(CreateBot("BOT_" + (i + 1), position, team), team));
                }
            }

            GameObject localPlayer = new GameObject("Local_Player", typeof(CharacterController), typeof(ArenaFirstPersonController));
            localPlayer.transform.position = _alphaSpawns[0];
            string selectedOperator = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, "op_vanguard");
            OperatorCharacterInstance localAvatar = OperatorViewLoader.SpawnOperator(
                _operators,
                selectedOperator,
                TeamAffiliation.Alpha,
                worldPosition: _alphaSpawns[0]);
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

        private GameObject CreateBot(string name, Vector3 position, TeamId team)
        {
            TeamAffiliation affiliation = team == TeamId.Alpha ? TeamAffiliation.Alpha : TeamAffiliation.Bravo;
            string operatorId = team == TeamId.Bravo ? "op_mercenary" : "op_aegis";
            OperatorCharacterInstance character = OperatorViewLoader.SpawnOperator(
                _operators,
                operatorId,
                affiliation,
                worldPosition: position);
            GameObject bot = character.gameObject;
            bot.name = name;
            bot.transform.localScale = Vector3.one;
            CapsuleCollider hitbox = bot.AddComponent<CapsuleCollider>();
            hitbox.height = 1.8f;
            hitbox.radius = 0.34f;
            hitbox.center = new Vector3(0f, 0.9f, 0f);
            bot.AddComponent<BotCombatant>().Initialize(team, position);
            return bot;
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
            foreach (BotRuntime bot in _bots)
            {
                Vector3 target;

                if (_mode == GameMode.Domination && _capturePoints.Count > 0)
                {
                    int index = Mathf.Abs(bot.Instance.GetInstanceID()) % _capturePoints.Count;
                    target = _capturePoints[index];
                }
                else if (_mode == GameMode.Story && _storyCheckpoints.Count > 0)
                {
                    int index = Mathf.Abs(bot.Instance.GetInstanceID()) % _storyCheckpoints.Count;
                    target = _storyCheckpoints[index];
                }
                else
                {
                    target = bot.Team == TeamId.Alpha
                        ? _bravoSpawns[Random.Range(0, _bravoSpawns.Count)]
                        : _alphaSpawns[Random.Range(0, _alphaSpawns.Count)];
                }

                Vector3 direction = target - bot.Instance.transform.position;
                direction.y = 0f;
                bool moving = direction.sqrMagnitude > 0.5f;
                if (moving)
                {
                    bot.Instance.transform.position += direction.normalized * botMoveSpeed * Time.deltaTime;
                    bot.Instance.transform.rotation = Quaternion.Slerp(
                        bot.Instance.transform.rotation,
                        Quaternion.LookRotation(direction.normalized),
                        6f * Time.deltaTime);
                }
                if (bot.Animator != null)
                {
                    bot.Animator.SetFloat("Speed", moving ? botMoveSpeed : 0f);
                }
            }
        }

        private static void DemoteExistingSceneCameras()
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera cam in cameras)
            {
                cam.depth = -10f;
                if (cam.TryGetComponent(out AudioListener listener))
                {
                    listener.enabled = false;
                }
            }
        }

        private Renderer CreateObjectiveBeacon(string name, Vector3 position, Color color)
        {
            GameObject point = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            point.name = name;
            point.transform.position = position;
            point.transform.localScale = new Vector3(2.4f, 0.10f, 2.4f);
            if (point.TryGetComponent(out Collider col))
            {
                col.enabled = false;
            }
            Renderer renderer = point.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateColorMaterial(color);
            return renderer;
        }

        private void CreateCapturePoint(string name, Vector3 position)
        {
            GameObject point = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            point.name = name;
            point.transform.position = position;
            point.transform.localScale = new Vector3(2f, 0.08f, 2f);
            point.GetComponent<Renderer>().sharedMaterial = CreateColorMaterial(new Color(0.95f, 0.75f, 0.18f));
        }

        private void CreatePrimitiveCube(string name, Vector3 position, Vector3 scale, int hex)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = CreateColorMaterial(ColorFromHex(hex));
        }

        private static Material CreateColorMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader);
            material.color = color;
            material.name = "ArenaRuntime_" + ColorUtility.ToHtmlStringRGB(color);
            return material;
        }

        private static Color ColorFromHex(int hex)
        {
            return new Color(((hex >> 16) & 0xff) / 255f, ((hex >> 8) & 0xff) / 255f, (hex & 0xff) / 255f);
        }

        private void SetupArenaLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.44f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 92f;
            RenderSettings.fogColor = new Color(0.25f, 0.31f, 0.38f);

            var lightGo = new GameObject("Arena_DirectionalLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.78f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Hard;
            lightGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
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
