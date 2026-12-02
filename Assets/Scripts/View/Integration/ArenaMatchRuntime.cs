using FPS.Core.Match;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VanguardBreach.View.Integration
{
    public sealed class ArenaMatchRuntime : MonoBehaviour
    {
        [SerializeField] private float matchDurationSec = 300f;
        [SerializeField] private int scoreLimit = 40;

        private TdmMatchEngine _tdm;
        private FreeForAllMatchEngine _ffa;
        private DominationMatchEngine _domination;
        private GameMode _mode;
        private float _remaining;
        private float _localHealth = 100f;
        private float _respawnTimer;
        private string _localOperatorId = "op_vanguard";
        private string _localWeaponId = "wpn_ar9_pulse";
        private TMP_Text _hudText;
        private TMP_Text _healthText;

        public GameMode Mode => _mode;

        private void Start()
        {
            int savedMode = PlayerPrefs.GetInt(StudioBootstrap.SelectedGameModePrefKey, (int)GameMode.TeamDeathmatch);
            _mode = (GameMode)Mathf.Clamp(savedMode, (int)GameMode.TeamDeathmatch, (int)GameMode.Domination);
            GameModeConfig config = GameModeConfig.ForMode(_mode);
            matchDurationSec = config.MatchDurationSec;
            scoreLimit = config.ScoreLimit;
            _remaining = matchDurationSec;
            _localOperatorId = PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, _localOperatorId);
            _localWeaponId = PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, _localWeaponId);

            switch (_mode)
            {
                case GameMode.FreeForAll:
                    _ffa = new FreeForAllMatchEngine();
                    for (int i = 0; i < FreeForAllMatchEngine.TotalSlots; i++)
                    {
                        _ffa.AssignSlot(i, i == 0 ? "local_player" : "bot_" + i, i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_vanguard", i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    break;
                case GameMode.Domination:
                    _domination = new DominationMatchEngine();
                    break;
                default:
                    _tdm = new TdmMatchEngine("match_offline_tdm", "arena_foundry", 8);
                    for (int i = 0; i < TdmMatchEngine.TotalSlots; i++)
                    {
                        TeamId team = i < TdmMatchEngine.SlotsPerTeam ? TeamId.Alpha : TeamId.Bravo;
                        _tdm.AssignSlot(i, team, i == 0 ? CombatantType.Human : CombatantType.Bot,
                            i == 0 ? "local_player" : "bot_" + i,
                            i == 0 ? "PlayerOne" : "BOT-" + i,
                            i == 0 ? _localOperatorId : "op_aegis",
                            i == 0 ? _localWeaponId : "wpn_ar9_pulse");
                    }
                    _tdm.StartMatch(scoreLimit, matchDurationSec);
                    break;
            }

            CreateHud();
        }

        private void Update()
        {
            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);

            if (_tdm != null)
            {
                _tdm.Tick(Time.deltaTime);
            }

            if (_domination != null)
            {
                var arena = Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
                if (arena != null)
                {
                    ApplyDominationPointOwnership(arena);
                }
                _domination.Tick(Time.deltaTime);
            }

            if (_respawnTimer > 0f)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    RespawnLocalPlayer();
                }
            }

            UpdateHud();
        }

        private void ApplyDominationPointOwnership(ArenaRuntimeBootstrap arena)
        {
            GameObject local = GameObject.Find("Local_Player");
            if (local == null)
            {
                return;
            }

            for (int i = 0; i < arena.CapturePoints.Count; i++)
            {
                float localDistance = Vector3.Distance(local.transform.position, arena.CapturePoints[i]);
                int bravoNearby = 0;

                foreach (ArenaRuntimeBootstrap.BotRuntime bot in arena.Bots)
                {
                    if (bot.Team == TeamId.Bravo && Vector3.Distance(bot.Instance.transform.position, arena.CapturePoints[i]) < 4f)
                    {
                        bravoNearby++;
                    }
                }

                if (localDistance < 4f && bravoNearby == 0)
                {
                    _domination.SetCaptureOwner(i, TeamId.Alpha);
                }
                else if (bravoNearby > 0 && localDistance >= 4f)
                {
                    _domination.SetCaptureOwner(i, TeamId.Bravo);
                }
            }
        }

        public void ApplyLocalDamage(float damage)
        {
            if (_localHealth <= 0f)
            {
                return;
            }

            _localHealth = Mathf.Max(0f, _localHealth - damage);
            if (_localHealth <= 0f)
            {
                _respawnTimer = 3f;
                GameObject local = GameObject.Find("Local_Player");
                if (local != null)
                {
                    local.SetActive(false);
                }
            }
        }

        public void RecordElimination(int killerSlot, string victimName)
        {
            if (_tdm != null)
            {
                int victimSlot = FindVictimSlot(victimName);
                if (victimSlot >= 0)
                {
                    _tdm.RecordElimination(killerSlot >= 0 ? killerSlot : 0, victimSlot, "wpn_ar9_pulse", false, false);
                }
            }
            else if (_ffa != null)
            {
                int victimSlot = -1;
                string numeric = victimName.Replace("BOT_", string.Empty);
                if (int.TryParse(numeric, out int botNumber))
                {
                    victimSlot = Mathf.Clamp(botNumber, 1, 7);
                }

                if (victimSlot >= 0)
                {
                    _ffa.RecordElimination(0, victimSlot);
                }
            }
        }

        private int FindVictimSlot(string victimName)
        {
            if (victimName.StartsWith("BOT_"))
            {
                string number = victimName.Substring(4);
                if (int.TryParse(number, out int n))
                {
                    return Mathf.Clamp(n + 3, 4, 7);
                }
            }
            return -1;
        }

        private void RespawnLocalPlayer()
        {
            _localHealth = 100f;
            GameObject local = GameObject.Find("Local_Player");
            if (local != null)
            {
                var arena = Object.FindFirstObjectByType<ArenaRuntimeBootstrap>();
                local.transform.position = arena != null && arena.AlphaSpawns.Count > 0
                    ? arena.AlphaSpawns[Random.Range(0, arena.AlphaSpawns.Count)]
                    : Vector3.zero;
                local.SetActive(true);
            }
        }

        private void CreateHud()
        {
            var canvasGo = new GameObject("ArenaMatchCanvas", typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            _hudText = CreateText(canvasGo.transform, "ModeScoreText", new Vector2(0f, 0f), new Vector2(600f, 60f), TextAlignmentOptions.Top);
            _healthText = CreateText(canvasGo.transform, "HealthText", new Vector2(-420f, -420f), new Vector2(280f, 80f), TextAlignmentOptions.BottomLeft);
        }

        private TMP_Text CreateText(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, TextAlignmentOptions alignment)
        {
            var textGo = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(parent, false);
            RectTransform rect = textGo.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            TMP_Text text = textGo.GetComponent<TextMeshProUGUI>();
            text.fontSize = 32f;
            text.color = Color.white;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private void UpdateHud()
        {
            int seconds = Mathf.CeilToInt(_remaining);

            if (_tdm != null)
            {
                _hudText.text = _mode + "  |  ALPHA " + _tdm.AlphaScore + "  " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "  " + _tdm.BravoScore + " BRAVO";
            }
            else if (_ffa != null)
            {
                int leaderKills = 0;
                foreach (MatchSlotState slot in _ffa.Slots)
                {
                    leaderKills = Mathf.Max(leaderKills, slot.Kills);
                }
                _hudText.text = _mode + "  |  " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "  |  LEAD " + leaderKills;
            }
            else if (_domination != null)
            {
                _hudText.text = _mode + "  |  ALPHA " + _domination.AlphaScore + "  " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "  " + _domination.BravoScore + " BRAVO";
            }

            _healthText.text = "HP " + Mathf.CeilToInt(_localHealth).ToString("000");
        }
    }
}
