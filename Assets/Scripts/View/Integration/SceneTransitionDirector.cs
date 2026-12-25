using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanguardBreach.View.UI;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Persistent DontDestroyOnLoad async scene transition director (sortingOrder 900)
    /// wrapping <see cref="LoadingScreenOverlay"/> v2 so transitions stay smooth and opaque
    /// with live 3D operator preview, tactical recon map, and zero flicker between scenes.
    /// </summary>
    public sealed class SceneTransitionDirector : MonoBehaviour
    {
        private const int OverlaySortingOrder = 900;
        private const float MinimumVisualTransitionSec = 0.65f;

        private static SceneTransitionDirector s_instance;

        private Canvas _canvas;
        private LoadingScreenOverlay _overlay;
        private Coroutine _activeRoutine;
        private bool _isTransitioning;
        private bool _confirmReleased;

        public static SceneTransitionDirector Instance => s_instance;
        public static bool IsTransitioning => s_instance != null && s_instance._isTransitioning;
        public LoadingScreenOverlay Overlay => _overlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_instance = null;
        }

        public static void LoadScene(
            string sceneName,
            string title = null,
            string subtitle = null,
            string operatorId = null,
            string weaponId = null,
            bool requireConfirmOnReady = false)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            if (!Application.isPlaying)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            OperatorShowcasePreview.RegisterLoadingScreenBinder();
            SceneTransitionDirector director = EnsureInstance();
            director.BeginTransition(sceneName, title, subtitle, operatorId, weaponId, requireConfirmOnReady);
        }

        public static SceneTransitionDirector EnsureInstance()
        {
            if (s_instance != null)
            {
                return s_instance;
            }

            SceneTransitionDirector existing = FindFirstObjectByType<SceneTransitionDirector>();
            if (existing != null)
            {
                s_instance = existing;
                s_instance.EnsureCanvasAndOverlay();
                return s_instance;
            }

            var go = new GameObject("SceneTransitionDirector");
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<SceneTransitionDirector>();
            s_instance.EnsureCanvasAndOverlay();
            return s_instance;
        }

        private void EnsureCanvasAndOverlay()
        {
            if (_canvas == null)
            {
                _canvas = gameObject.GetComponent<Canvas>();
                if (_canvas == null)
                {
                    _canvas = gameObject.AddComponent<Canvas>();
                }
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.overrideSorting = true;
                _canvas.sortingOrder = OverlaySortingOrder;
            }

            if (gameObject.GetComponent<CanvasScaler>() == null)
            {
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            if (_overlay == null)
            {
                _overlay = gameObject.GetComponent<LoadingScreenOverlay>();
                if (_overlay == null)
                {
                    _overlay = gameObject.AddComponent<LoadingScreenOverlay>();
                }
            }
        }

        private void BeginTransition(
            string sceneName,
            string title,
            string subtitle,
            string operatorId,
            string weaponId,
            bool requireConfirmOnReady)
        {
            EnsureCanvasAndOverlay();
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            string resolvedTitle = !string.IsNullOrEmpty(title) ? title : ResolveDefaultTitle(sceneName);
            string resolvedSub = !string.IsNullOrEmpty(subtitle) ? subtitle : ResolveDefaultSubtitle(sceneName);
            string resolvedOp = !string.IsNullOrEmpty(operatorId)
                ? operatorId
                : PlayerPrefs.GetString(StudioBootstrap.SelectedOperatorPrefKey, "op_vanguard");
            string resolvedWpn = !string.IsNullOrEmpty(weaponId)
                ? weaponId
                : PlayerPrefs.GetString(StudioBootstrap.SelectedPrimaryWeaponPrefKey, "wpn_ar9_pulse");

            _isTransitioning = true;
            _confirmReleased = false;
            _overlay.Show(
                resolvedTitle,
                progress: 0.02f,
                tipIndex: -1,
                operatorId: resolvedOp,
                weaponId: resolvedWpn,
                subtitle: resolvedSub,
                requireConfirmOnReady: requireConfirmOnReady,
                onConfirmDeploy: () => _confirmReleased = true);

            _activeRoutine = StartCoroutine(LoadSceneAsyncRoutine(sceneName, requireConfirmOnReady));
        }

        private IEnumerator LoadSceneAsyncRoutine(string sceneName, bool requireConfirmOnReady)
        {
            float elapsed = 0f;
            float shownProgress = 0.02f;

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                _overlay.Hide();
                _isTransitioning = false;
                _activeRoutine = null;
                yield break;
            }

            op.allowSceneActivation = false;

            while (op.progress < 0.899f || elapsed < MinimumVisualTransitionSec)
            {
                elapsed += Time.unscaledDeltaTime;
                float target = Mathf.Clamp01(op.progress / 0.9f);
                shownProgress = Mathf.MoveTowards(shownProgress, Mathf.Min(target, elapsed / MinimumVisualTransitionSec), Time.unscaledDeltaTime * 1.4f);
                _overlay.SetProgress(shownProgress);
                yield return null;
            }

            _overlay.SetProgress(1f);

            if (requireConfirmOnReady)
            {
                while (!_confirmReleased)
                {
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.18f);
            }

            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                yield return null;
            }

            yield return null;
            _overlay.Hide();
            _isTransitioning = false;
            _activeRoutine = null;
        }

        private static string ResolveDefaultTitle(string sceneName)
        {
            if (sceneName.Contains("Story"))
            {
                return "OPERATION // FOUNDRY BREACH";
            }
            if (sceneName == "Boot")
            {
                return "RETURNING TO HANGAR HUB";
            }
            return "DEPLOYING TO FOUNDRY ARENA";
        }

        private static string ResolveDefaultSubtitle(string sceneName)
        {
            if (sceneName.Contains("Story"))
            {
                return "SOLO CAMPAIGN  //  SECTOR 01 -> 06";
            }
            if (sceneName == "Boot")
            {
                return "VANGUARD COMMAND  //  2046";
            }
            return "4V4 TACTICAL SIMULATION  //  3-LANE GRID";
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }
    }
}
