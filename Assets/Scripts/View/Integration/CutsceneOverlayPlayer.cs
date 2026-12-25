using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Full-screen video & tactical briefing cutscene player backed by StreamingAssets/Videos/.
    /// Compatible with WebGL (autoplay-muted intro + unmute button), Android, and Desktop.
    /// Falls back cleanly to an animated tactical briefing card if a video file is missing or fails to prepare.
    /// </summary>
    public sealed class CutsceneOverlayPlayer : MonoBehaviour
    {
        private const float PrepareTimeoutSec = 12.0f;
        private const float FallbackDurationSec = 5.5f;

        private Action _onComplete;
        private VideoPlayer _videoPlayer;
        private RenderTexture _renderTexture;
        private RawImage _videoSurface;
        private Image _progressFill;
        private Image _fallbackAccentBar;
        private Image _liveDotImage;
        private GameObject _fallbackPanel;
        private GameObject _unmuteButtonGo;
        private GameObject _loadingLabelGo;
        private TMP_Text _skipLabel;

        private bool _isMuted;
        private bool _videoPrepared;
        private bool _fallbackMode;
        private bool _finished;
        private float _elapsed;
        private float _fallbackElapsed;

        public static CutsceneOverlayPlayer Play(
            string videoFileName,
            string title,
            string subtitle,
            bool startMutedForAutoplay,
            Action onComplete)
        {
            if (!Application.isPlaying)
            {
                onComplete?.Invoke();
                return null;
            }

            CutsceneOverlayPlayer existing = FindFirstObjectByType<CutsceneOverlayPlayer>();
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            var go = new GameObject("CutsceneOverlayPlayer");
            var player = go.AddComponent<CutsceneOverlayPlayer>();
            player.Begin(videoFileName, title, subtitle, startMutedForAutoplay, onComplete);
            return player;
        }

        private void Begin(
            string videoFileName,
            string title,
            string subtitle,
            bool startMutedForAutoplay,
            Action onComplete)
        {
            _onComplete = onComplete;
            _isMuted = startMutedForAutoplay || Application.platform == RuntimePlatform.WebGLPlayer;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            BuildUi(title, subtitle, _isMuted);
            StartVideoOrFallback(videoFileName);
        }

        private void BuildUi(string title, string subtitle, bool showUnmute)
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 500;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // Solid black letterbox backdrop
            Image backdrop = CreateImage("Backdrop", transform, Color.black, Vector2.zero, Vector2.one);
            backdrop.raycastTarget = true;

            // Video surface
            var surfaceGo = new GameObject("VideoSurface", typeof(RectTransform), typeof(RawImage));
            surfaceGo.transform.SetParent(transform, false);
            RectTransform surfRt = surfaceGo.GetComponent<RectTransform>();
            surfRt.anchorMin = Vector2.zero;
            surfRt.anchorMax = Vector2.one;
            surfRt.offsetMin = Vector2.zero;
            surfRt.offsetMax = Vector2.zero;
            _videoSurface = surfaceGo.GetComponent<RawImage>();
            _videoSurface.color = Color.black;
            _videoSurface.raycastTarget = false;

            // Fallback animated briefing card (hidden until needed)
            _fallbackPanel = new GameObject("FallbackBriefingPanel", typeof(RectTransform), typeof(Image));
            _fallbackPanel.transform.SetParent(transform, false);
            RectTransform fbRt = _fallbackPanel.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.08f, 0.18f);
            fbRt.anchorMax = new Vector2(0.92f, 0.82f);
            fbRt.offsetMin = Vector2.zero;
            fbRt.offsetMax = Vector2.zero;
            _fallbackPanel.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.10f, 0.96f);

            _fallbackAccentBar = CreateImage("AccentBar", _fallbackPanel.transform, new Color(0.18f, 0.86f, 1f, 0.9f),
                new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.80f));
            CreateText("BriefingEyebrow", _fallbackPanel.transform, "VANGUARD BREACH  //  TACTICAL TRANSMISSION", 22,
                new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.94f), new Color(0.25f, 0.85f, 1f), TextAlignmentOptions.Left);
            CreateText("BriefingTitle", _fallbackPanel.transform, title, 56,
                new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.76f), Color.white, TextAlignmentOptions.Left);
            CreateText("BriefingSubtitle", _fallbackPanel.transform, subtitle, 28,
                new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.46f), new Color(0.76f, 0.85f, 0.92f), TextAlignmentOptions.TopLeft);
            _fallbackPanel.SetActive(false);

            // Subtle cinematic letterbox framing bars
            CreateImage("LetterboxTop", transform, new Color(0f, 0f, 0f, 0.92f),
                new Vector2(0f, 0.90f), new Vector2(1f, 1f));
            CreateImage("LetterboxBottom", transform, new Color(0f, 0f, 0f, 0.92f),
                new Vector2(0f, 0f), new Vector2(1f, 0.10f));
            CreateImage("LetterboxTopRule", transform, new Color(0.18f, 0.80f, 1f, 0.35f),
                new Vector2(0f, 0.898f), new Vector2(1f, 0.90f));
            CreateImage("LetterboxBottomRule", transform, new Color(0.18f, 0.80f, 1f, 0.35f),
                new Vector2(0f, 0.10f), new Vector2(1f, 0.102f));

            // Top-left title banner
            CreateText("HudTitle", transform, title, 26,
                new Vector2(0.03f, 0.93f), new Vector2(0.65f, 0.985f), new Color(0.28f, 0.88f, 1f), TextAlignmentOptions.Left);
            CreateText("HudSubtitle", transform, subtitle, 16,
                new Vector2(0.03f, 0.904f), new Vector2(0.65f, 0.932f), new Color(0.82f, 0.88f, 0.94f), TextAlignmentOptions.Left);

            // Live encrypted telemetry badge (top-right)
            CreateImage("SatLinkBadge", transform, new Color(0.04f, 0.08f, 0.14f, 0.90f),
                new Vector2(0.75f, 0.925f), new Vector2(0.97f, 0.975f));
            _liveDotImage = CreateImage("SatLinkLiveDot", transform, new Color(1f, 0.28f, 0.28f, 1f),
                new Vector2(0.762f, 0.942f), new Vector2(0.771f, 0.958f));
            CreateText("SatLinkLabel", transform, "LIVE SAT-LINK // ENCRYPTED", 14,
                new Vector2(0.778f, 0.925f), new Vector2(0.962f, 0.975f), new Color(0.82f, 0.92f, 1f), TextAlignmentOptions.Left);

            // Loading prompt while WebGL buffers video
            TMP_Text loadingText = CreateText("LoadingLabel", transform, "LOADING TRANSMISSION...", 24,
                new Vector2(0.25f, 0.45f), new Vector2(0.75f, 0.55f), new Color(0.70f, 0.88f, 0.98f), TextAlignmentOptions.Center);
            _loadingLabelGo = loadingText.gameObject;

            // Bottom progress bar
            CreateImage("ProgressBg", transform, new Color(1f, 1f, 1f, 0.16f),
                new Vector2(0.03f, 0.030f), new Vector2(0.67f, 0.045f));
            _progressFill = CreateImage("ProgressFill", transform, new Color(0.20f, 0.88f, 1f, 0.95f),
                new Vector2(0.03f, 0.030f), new Vector2(0.03f, 0.045f));

            // Optional Unmute pill button for WebGL autoplay
            if (showUnmute)
            {
                Button unmuteBtn = CreateButton("Btn_Unmute", transform, "UNMUTE AUDIO",
                    new Vector2(0.695f, 0.022f), new Vector2(0.825f, 0.078f), UnmuteAudio);
                _unmuteButtonGo = unmuteBtn.gameObject;
            }

            // Skip pill button
            Button skipBtn = CreateButton("Btn_SkipCutscene", transform, "SKIP >>",
                new Vector2(0.84f, 0.022f), new Vector2(0.97f, 0.078f), FinishCutscene);
            _skipLabel = skipBtn.GetComponentInChildren<TMP_Text>();
        }

        private void StartVideoOrFallback(string videoFileName)
        {
            if (string.IsNullOrWhiteSpace(videoFileName))
            {
                ActivateFallback();
                return;
            }

            bool isWebGl = Application.platform == RuntimePlatform.WebGLPlayer;
            string url = isWebGl
                ? Application.streamingAssetsPath.TrimEnd('/') + "/Videos/" + Uri.EscapeDataString(videoFileName)
                : Path.Combine(Application.streamingAssetsPath, "Videos", videoFileName);

            if (!isWebGl && !File.Exists(url))
            {
                ActivateFallback();
                return;
            }

            _renderTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32)
            {
                name = "Cutscene_RT"
            };
            _renderTexture.Create();
            _videoSurface.texture = _renderTexture;

            _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.source = VideoSource.Url;
            _videoPlayer.url = url;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _renderTexture;
            _videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            _videoPlayer.SetDirectAudioMute(0, _isMuted);
            _videoPlayer.prepareCompleted += OnVideoPrepared;
            _videoPlayer.loopPointReached += OnVideoFinished;
            _videoPlayer.errorReceived += OnVideoError;
            _videoPlayer.Prepare();
        }

        private void OnVideoPrepared(VideoPlayer source)
        {
            _videoPrepared = true;
            if (_loadingLabelGo != null)
            {
                _loadingLabelGo.SetActive(false);
            }
            _videoSurface.color = Color.white;
            source.SetDirectAudioMute(0, _isMuted);
            source.Play();
        }

        private void OnVideoFinished(VideoPlayer source)
        {
            FinishCutscene();
        }

        private void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning($"[CutsceneOverlayPlayer] Video error ({message}); switching to tactical briefing fallback.");
            ActivateFallback();
        }

        private void ActivateFallback()
        {
            if (_fallbackMode)
            {
                return;
            }

            _fallbackMode = true;
            _fallbackElapsed = 0f;
            if (_loadingLabelGo != null)
            {
                _loadingLabelGo.SetActive(false);
            }
            if (_videoPlayer != null)
            {
                _videoPlayer.Stop();
            }
            if (_fallbackPanel != null)
            {
                _fallbackPanel.SetActive(true);
            }
            if (_unmuteButtonGo != null)
            {
                _unmuteButtonGo.SetActive(false);
            }
            if (_skipLabel != null)
            {
                _skipLabel.text = "CONTINUE >>";
            }
        }

        private void UnmuteAudio()
        {
            _isMuted = false;
            if (_videoPlayer != null)
            {
                _videoPlayer.SetDirectAudioMute(0, false);
            }
            if (_unmuteButtonGo != null)
            {
                _unmuteButtonGo.SetActive(false);
            }
        }

        private void Update()
        {
            if (_finished)
            {
                return;
            }

            _elapsed += Time.unscaledDeltaTime;

            if (_liveDotImage != null)
            {
                float blink = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_elapsed * 2.8f));
                _liveDotImage.color = new Color(1f, 0.28f, 0.28f, blink);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                FinishCutscene();
                return;
            }

            if (_fallbackMode)
            {
                _fallbackElapsed += Time.unscaledDeltaTime;
                float pct = Mathf.Clamp01(_fallbackElapsed / FallbackDurationSec);
                UpdateProgressBar(pct);

                if (_fallbackAccentBar != null)
                {
                    float pulse = 0.65f + 0.35f * Mathf.Sin(_elapsed * 5f);
                    _fallbackAccentBar.color = new Color(0.18f, 0.86f, 1f, pulse);
                }

                if (_fallbackElapsed >= FallbackDurationSec)
                {
                    FinishCutscene();
                }
                return;
            }

            if (!_videoPrepared && _elapsed >= PrepareTimeoutSec)
            {
                ActivateFallback();
                return;
            }

            if (_videoPrepared && _videoPlayer != null && _videoPlayer.length > 0.01)
            {
                UpdateProgressBar(Mathf.Clamp01((float)(_videoPlayer.time / _videoPlayer.length)));
            }
        }

        private void UpdateProgressBar(float normalized)
        {
            if (_progressFill == null)
            {
                return;
            }

            RectTransform rt = _progressFill.rectTransform;
            rt.anchorMin = new Vector2(0.03f, 0.030f);
            rt.anchorMax = new Vector2(Mathf.Lerp(0.03f, 0.67f, Mathf.Clamp01(normalized)), 0.045f);
        }

        private void FinishCutscene()
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            Action callback = _onComplete;
            _onComplete = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        private void OnDestroy()
        {
            if (_videoPlayer != null)
            {
                _videoPlayer.prepareCompleted -= OnVideoPrepared;
                _videoPlayer.loopPointReached -= OnVideoFinished;
                _videoPlayer.errorReceived -= OnVideoError;
                _videoPlayer.Stop();
            }

            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }

        private static Image CreateImage(string name, Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string value,
            float fontSize,
            Vector2 min,
            Vector2 max,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = value;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Vector2 min,
            Vector2 max,
            UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.color = new Color(0.08f, 0.30f, 0.44f, 0.95f);
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(action);
            CreateText("Label", go.transform, label, 20, Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
