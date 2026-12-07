using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlpineResort.UI
{
    /// <summary>Easing curves and durations shared by the HUD animations.</summary>
    public static class HudMotion
    {
        public const float Quick = 0.14f;
        public const float Normal = 0.22f;

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>Overshoots slightly before settling, which is what makes a button feel pressed.</summary>
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }

        /// <summary>
        /// Runs a 0 to 1 curve through a callback on unscaled time, so the interface still animates
        /// while the game is paused. Stops quietly if the target is destroyed mid-flight.
        /// </summary>
        public static IEnumerator Run(float duration, System.Func<float, bool> step)
        {
            float elapsed = 0f;
            if (duration <= 0f)
            {
                step(1f);
                yield break;
            }

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (!step(Mathf.Clamp01(elapsed / duration)))
                    yield break;
                yield return null;
            }

            step(1f);
        }
    }

    /// <summary>
    /// Fades and scales a centred panel into place whenever it is shown. Attached in
    /// <c>CenteredPanel</c>, so the pause menu, controls, settings, season summary and the first-run
    /// card all enter the same way without any call site having to know about it.
    /// </summary>
    public sealed class HudPanelIn : MonoBehaviour
    {
        public float Duration = HudMotion.Normal;
        public float FromScale = 0.965f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Coroutine _running;

        private void Awake()
        {
            Ensure();
        }

        private void OnEnable()
        {
            Ensure();

            // Hide it in the same frame it is shown, before the canvas ever draws it at full opacity.
            _group.alpha = 0f;
            _rect.localScale = new Vector3(FromScale, FromScale, 1f);

            if (_running != null)
                StopCoroutine(_running);
            _running = StartCoroutine(Play());
        }

        private void OnDisable()
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }

            if (_group != null && _group.alpha < 1f)
                _group.alpha = 1f;
            if (_rect != null)
                _rect.localScale = Vector3.one;
        }

        private void Ensure()
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
                if (_group == null)
                    _group = gameObject.AddComponent<CanvasGroup>();
            }
        }

        private IEnumerator Play()
        {
            _group.alpha = 0f;
            _rect.localScale = new Vector3(FromScale, FromScale, 1f);

            yield return HudMotion.Run(Duration, t =>
            {
                if (_rect == null || _group == null)
                    return false;

                float eased = HudMotion.OutCubic(t);
                _group.alpha = eased;
                float scale = Mathf.LerpUnclamped(FromScale, 1f, eased);
                _rect.localScale = new Vector3(scale, scale, 1f);
                return true;
            });
        }
    }

    /// <summary>
    /// Slides a left-anchored panel in from its own edge - the icon rail and the management panel.
    /// The resting position is captured on first enable and restored afterwards, so this never fights
    /// the anchors or the resolution scaling.
    /// </summary>
    public sealed class HudSlideIn : MonoBehaviour
    {
        public float Duration = 0.24f;
        public float Distance = 22f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Vector2 _home;
        private bool _captured;
        private Coroutine _running;

        private void Awake()
        {
            Ensure();
        }

        private void OnEnable()
        {
            Ensure();
            if (!_captured)
            {
                _home = _rect.anchoredPosition;
                _captured = true;
            }

            // Start off-screen and transparent in the same frame, so it never flashes at rest first.
            _group.alpha = 0f;
            _rect.anchoredPosition = _home + new Vector2(-Distance, 0f);

            if (_running != null)
                StopCoroutine(_running);
            _running = StartCoroutine(Play());
        }

        private void OnDisable()
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }

            if (_rect != null && _captured)
                _rect.anchoredPosition = _home;
            if (_group != null)
                _group.alpha = 1f;
        }

        private void Ensure()
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
                if (_group == null)
                    _group = gameObject.AddComponent<CanvasGroup>();
            }
        }

        private IEnumerator Play()
        {
            _group.alpha = 0f;

            yield return HudMotion.Run(Duration, t =>
            {
                if (_rect == null || _group == null)
                    return false;

                float eased = HudMotion.OutCubic(t);
                _group.alpha = eased;
                _rect.anchoredPosition = _home + new Vector2(-Distance * (1f - eased), 0f);
                return true;
            });

            if (_rect != null && _captured)
                _rect.anchoredPosition = _home;
        }
    }

    /// <summary>
    /// Fades a pooled toast in when it takes a message and out again when its time is up, then hides
    /// it. Without the fade a toast appeared and vanished between two refreshes, which read as a
    /// flicker rather than a message.
    /// </summary>
    public sealed class HudToastFader : MonoBehaviour
    {
        public float FadeIn = 0.16f;
        public float FadeOut = 0.2f;

        private CanvasGroup _group;
        private Coroutine _running;
        private bool _visible;

        /// <summary>True once the toast has been shown and is not fading out.</summary>
        public bool Visible
        {
            get { return _visible; }
        }

        public void Show()
        {
            if (_visible && gameObject.activeSelf)
                return;

            if (_group == null)
                _group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

            if (!gameObject.activeSelf)
            {
                _group.alpha = 0f;
                gameObject.SetActive(true);
            }

            _visible = true;
            Fade(1f, FadeIn, false);
        }

        public void Hide()
        {
            if (!_visible)
                return;

            _visible = false;
            Fade(0f, FadeOut, true);
        }

        private void OnDisable()
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }
        }

        private void Fade(float target, float duration, bool deactivate)
        {
            if (_running != null)
                StopCoroutine(_running);
            if (isActiveAndEnabled)
                _running = StartCoroutine(Play(target, duration, deactivate));
            else if (deactivate)
                gameObject.SetActive(false);
        }

        private IEnumerator Play(float target, float duration, bool deactivate)
        {
            if (_group == null)
                yield break;

            float start = _group.alpha;
            yield return HudMotion.Run(duration, t =>
            {
                if (_group == null)
                    return false;
                _group.alpha = Mathf.Lerp(start, target, HudMotion.OutCubic(t));
                return true;
            });

            _running = null;
            if (deactivate && gameObject != null)
                gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Scales a button down while it is held and lets it spring back on release. Added by every
    /// button factory in <see cref="UGuiKit"/>, so the whole HUD responds to a press without any call
    /// site changing.
    /// </summary>
    public sealed class HudPressPunch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float PressedScale = 0.955f;

        private RectTransform _rect;
        private Button _button;
        private Coroutine _running;

        public void OnPointerDown(PointerEventData eventData)
        {
            // A disabled tile still receives pointer events, because interactability is the Button's
            // own rule and not the event system's. It must not punch as though it were usable.
            if (_button == null)
                _button = GetComponent<Button>();
            if (_button != null && !_button.interactable)
                return;

            Animate(PressedScale, 0.06f, false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (AtRest())
                return;
            Animate(1f, 0.18f, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (AtRest())
                return;
            Animate(1f, 0.14f, false);
        }

        /// <summary>True when the button is already at its normal size, so a hover-out costs nothing.</summary>
        private bool AtRest()
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            return _rect != null && Mathf.Abs(_rect.localScale.x - 1f) < 0.0005f;
        }

        private void OnDisable()
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }

            if (_rect != null)
                _rect.localScale = Vector3.one;
        }

        private void Animate(float target, float duration, bool spring)
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            if (_rect == null || !isActiveAndEnabled)
                return;

            if (_running != null)
                StopCoroutine(_running);
            _running = StartCoroutine(Play(target, duration, spring));
        }

        private IEnumerator Play(float target, float duration, bool spring)
        {
            float start = _rect.localScale.x;
            yield return HudMotion.Run(duration, t =>
            {
                if (_rect == null)
                    return false;

                float eased = spring ? HudMotion.OutBack(t) : HudMotion.OutCubic(t);
                float scale = Mathf.LerpUnclamped(start, target, eased);
                _rect.localScale = new Vector3(scale, scale, 1f);
                return true;
            });

            if (_rect != null)
                _rect.localScale = new Vector3(target, target, 1f);
            _running = null;
        }
    }
}
