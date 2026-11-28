using System;
using SpaceKitchen.Localization;
using SpaceKitchen.Managers;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Fullscreen portrait-first sequential cinematic player shown on the player's first "Play" tap.
    /// Pre-prepares the second clip while the first plays for zero-gap transitions, includes a Skip button,
    /// and cleans up RenderTextures before invoking onComplete.
    /// </summary>
    [DisallowMultipleComponent]
    public class IntroCinematicPlayer2D : MonoBehaviour
    {
        private const float PrepareTimeoutSeconds = 5f;

        private Action onComplete;
        private bool finished;
        private float prepareTimer;
        private bool waitingForFirstPrepare;
        private bool waitingForSecondPrepare;
        private bool secondStarted;

        private Canvas overlayCanvas;
        private RawImage videoRawImage;
        private AspectRatioFitter aspectFitter;
        private Button skipButton;
        private Text skipButtonText;

        private VideoPlayer playerA;
        private VideoPlayer playerB;
        private RenderTexture rtA;
        private RenderTexture rtB;

        private static VideoClip cachedFirstClip;
        private static VideoClip cachedSecondClip;

        public static void RegisterDefaultClips(VideoClip firstClip, VideoClip secondClip)
        {
            if (firstClip != null) cachedFirstClip = firstClip;
            if (secondClip != null) cachedSecondClip = secondClip;
        }

        public static void PlaySequence(VideoClip firstClip, VideoClip secondClip, Action onComplete)
        {
            RegisterDefaultClips(firstClip, secondClip);
            if (firstClip == null) firstClip = cachedFirstClip;
            if (secondClip == null) secondClip = cachedSecondClip;

#if UNITY_EDITOR
            if (firstClip == null)
            {
                firstClip = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Sprites/Giris/hero_flyby.mp4");
                cachedFirstClip = firstClip;
            }
            if (secondClip == null)
            {
                secondClip = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Sprites/Giris/restoran_animasyon.mp4");
                cachedSecondClip = secondClip;
            }
#endif

            if (firstClip == null && secondClip == null)
            {
                onComplete?.Invoke();
                return;
            }

            if (firstClip == null)
            {
                firstClip = secondClip;
                secondClip = null;
            }

            var go = new GameObject("IntroCinematicOverlay");
            var controller = go.AddComponent<IntroCinematicPlayer2D>();
            controller.StartSequence(firstClip, secondClip, onComplete);
        }

        private void StartSequence(VideoClip firstClip, VideoClip secondClip, Action completeCallback)
        {
            onComplete = completeCallback;
            Time.timeScale = 1f;

            BuildOverlayUI();

            playerA = CreateVideoPlayer("VideoPlayer_IntroA", firstClip, out rtA);
            playerA.prepareCompleted += HandleFirstPrepared;
            playerA.loopPointReached += HandleFirstFinished;
            playerA.errorReceived += HandleVideoError;

            if (secondClip != null)
            {
                playerB = CreateVideoPlayer("VideoPlayer_IntroB", secondClip, out rtB);
                playerB.prepareCompleted += HandleSecondPrepared;
                playerB.loopPointReached += HandleSecondFinished;
                playerB.errorReceived += HandleVideoError;
                playerB.Prepare();
            }

            waitingForFirstPrepare = true;
            prepareTimer = 0f;
            playerA.Prepare();
        }

        private void Update()
        {
            if (finished) return;

            if (WasBackOrEscapePressed())
            {
                FinishSequence();
                return;
            }

            if (waitingForFirstPrepare || waitingForSecondPrepare)
            {
                prepareTimer += Time.unscaledDeltaTime;
                if (prepareTimer >= PrepareTimeoutSeconds)
                {
                    if (waitingForFirstPrepare && playerB != null)
                    {
                        waitingForFirstPrepare = false;
                        TransitionToSecondOrFinish();
                    }
                    else
                    {
                        FinishSequence();
                    }
                }
            }
        }

        private void OnDestroy()
        {
            CleanupPlayersAndTextures();
        }

        private void BuildOverlayUI()
        {
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 999;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // Solid black fullscreen backdrop blocking taps beneath
            var bgGo = new GameObject("Backdrop");
            bgGo.transform.SetParent(transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            StretchFull(bgRect);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.raycastTarget = true;

            // Portrait-fitted video frame
            var videoGo = new GameObject("VideoSurface");
            videoGo.transform.SetParent(transform, false);
            var videoRect = videoGo.AddComponent<RectTransform>();
            StretchFull(videoRect);
            videoRawImage = videoGo.AddComponent<RawImage>();
            videoRawImage.color = Color.black;
            videoRawImage.raycastTarget = false;

            aspectFitter = videoGo.AddComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspectFitter.aspectRatio = 9f / 16f;

            // Top-right Skip button
            var skipGo = new GameObject("Button_SkipIntro");
            skipGo.transform.SetParent(transform, false);
            var skipRect = skipGo.AddComponent<RectTransform>();
            skipRect.anchorMin = new Vector2(0.72f, 0.91f);
            skipRect.anchorMax = new Vector2(0.96f, 0.97f);
            skipRect.offsetMin = Vector2.zero;
            skipRect.offsetMax = Vector2.zero;

            var skipImg = skipGo.AddComponent<Image>();
            skipImg.color = new Color(0.08f, 0.10f, 0.18f, 0.78f);

            var skipOutline = skipGo.AddComponent<Outline>();
            skipOutline.effectColor = new Color(1.0f, 0.84f, 0.30f, 0.85f);
            skipOutline.effectDistance = new Vector2(2f, -2f);

            skipButton = skipGo.AddComponent<Button>();
            skipButton.targetGraphic = skipImg;
            skipButton.onClick.AddListener(HandleSkipClicked);

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(skipGo.transform, false);
            var txtRect = txtGo.AddComponent<RectTransform>();
            StretchFull(txtRect);

            skipButtonText = txtGo.AddComponent<Text>();
            skipButtonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            skipButtonText.fontSize = 26;
            skipButtonText.fontStyle = FontStyle.Bold;
            skipButtonText.alignment = TextAnchor.MiddleCenter;
            skipButtonText.color = Color.white;
            skipButtonText.resizeTextForBestFit = true;
            skipButtonText.resizeTextMinSize = 14;
            skipButtonText.resizeTextMaxSize = 28;
            skipButtonText.text = LocalizationManager2D.Get("intro.skip");
        }

        private VideoPlayer CreateVideoPlayer(string childName, VideoClip clip, out RenderTexture rt)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);

            int width = clip != null && clip.width > 0 ? Mathf.Clamp((int)clip.width, 512, 2160) : 1080;
            int height = clip != null && clip.height > 0 ? Mathf.Clamp((int)clip.height, 512, 3840) : 1920;

            rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Bilinear;
            rt.useMipMap = false;
            rt.Create();

            var audioSource = child.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            bool muteAudio = SoundManager2D.Instance != null && SoundManager2D.Instance.IsMuted && SoundManager2D.Instance.IsMusicMuted;
            audioSource.mute = muteAudio;
            audioSource.volume = SoundManager2D.Instance != null ? SoundManager2D.Instance.MusicVolume : 0.7f;

            var vp = child.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.clip = clip;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.aspectRatio = VideoAspectRatio.FitInside;
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.SetTargetAudioSource(0, audioSource);

            return vp;
        }

        private void HandleFirstPrepared(VideoPlayer source)
        {
            if (finished || !waitingForFirstPrepare) return;
            waitingForFirstPrepare = false;
            prepareTimer = 0f;

            ApplyClipToSurface(source, rtA);
            source.Play();
        }

        private void HandleFirstFinished(VideoPlayer source)
        {
            if (finished) return;
            if (source != null)
            {
                source.Stop();
            }
            TransitionToSecondOrFinish();
        }

        private void HandleSecondPrepared(VideoPlayer source)
        {
            if (finished || !waitingForSecondPrepare || secondStarted) return;
            waitingForSecondPrepare = false;
            prepareTimer = 0f;
            StartSecondClip();
        }

        private void HandleSecondFinished(VideoPlayer source)
        {
            FinishSequence();
        }

        private void HandleVideoError(VideoPlayer source, string message)
        {
            if (Debug.isDebugBuild)
            {
                Debug.LogWarning($"[IntroCinematicPlayer2D] Video playback error on {source?.name}: {message}");
            }

            if (source == playerA && playerB != null && !secondStarted)
            {
                waitingForFirstPrepare = false;
                TransitionToSecondOrFinish();
            }
            else
            {
                FinishSequence();
            }
        }

        private void TransitionToSecondOrFinish()
        {
            if (finished) return;

            if (playerB == null || playerB.clip == null)
            {
                FinishSequence();
                return;
            }

            if (playerB.isPrepared)
            {
                StartSecondClip();
            }
            else
            {
                waitingForSecondPrepare = true;
                prepareTimer = 0f;
            }
        }

        private void StartSecondClip()
        {
            if (finished || secondStarted || playerB == null) return;
            secondStarted = true;
            ApplyClipToSurface(playerB, rtB);
            playerB.Play();
        }

        private void ApplyClipToSurface(VideoPlayer vp, RenderTexture rt)
        {
            if (videoRawImage == null || vp == null) return;

            videoRawImage.texture = rt;
            videoRawImage.color = Color.white;

            int w = vp.clip != null && vp.clip.width > 0 ? (int)vp.clip.width : (rt != null ? rt.width : 1080);
            int h = vp.clip != null && vp.clip.height > 0 ? (int)vp.clip.height : (rt != null ? rt.height : 1920);
            float ratio = (w > 0 && h > 0) ? (float)w / h : (9f / 16f);

            if (aspectFitter != null)
            {
                aspectFitter.aspectRatio = ratio;
                aspectFitter.aspectMode = h >= w
                    ? AspectRatioFitter.AspectMode.EnvelopeParent
                    : AspectRatioFitter.AspectMode.FitInParent;
            }
        }

        private void HandleSkipClicked()
        {
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }
            FinishSequence();
        }

        private void FinishSequence()
        {
            if (finished) return;
            finished = true;

            CleanupPlayersAndTextures();

            Action callback = onComplete;
            onComplete = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        private void CleanupPlayersAndTextures()
        {
            if (playerA != null)
            {
                playerA.prepareCompleted -= HandleFirstPrepared;
                playerA.loopPointReached -= HandleFirstFinished;
                playerA.errorReceived -= HandleVideoError;
                playerA.Stop();
            }

            if (playerB != null)
            {
                playerB.prepareCompleted -= HandleSecondPrepared;
                playerB.loopPointReached -= HandleSecondFinished;
                playerB.errorReceived -= HandleVideoError;
                playerB.Stop();
            }

            ReleaseRenderTexture(ref rtA);
            ReleaseRenderTexture(ref rtB);
        }

        private static void ReleaseRenderTexture(ref RenderTexture rt)
        {
            if (rt == null) return;
            if (RenderTexture.active == rt)
            {
                RenderTexture.active = null;
            }
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static bool WasBackOrEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                return true;
            }
#endif
            return false;
        }
    }
}
