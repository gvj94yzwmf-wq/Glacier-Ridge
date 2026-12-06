using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// A restrained alpine film look: warm directional highlights, cool shaded snow, subtle
    /// halation and time-of-day colour. The effect is runtime-only and follows the game clock,
    /// weather, skiing state, pause, and the existing graphics quality preset.
    /// </summary>
    public sealed class AlpineCinematicGrade : MonoBehaviour
    {
        private Volume _volume;
        private VolumeProfile _profile;
        private ColorAdjustments _colour;
        private WhiteBalance _whiteBalance;
        private Bloom _bloom;
        private ShadowsMidtonesHighlights _splitTone;
        private Vignette _vignette;
        private FilmGrain _grain;
        private ChromaticAberration _aberration;
        private DepthOfField _depthOfField;
        private MotionBlur _motionBlur;
        private VisualQuality _quality;
        private bool _bloomEnabled = true;
        private bool _grainEnabled = true;
        private bool _aberrationEnabled = true;
        private bool _depthEnabled = true;
        private float _exposure;
        private float _saturation;
        private float _contrast;
        private float _temperature;
        private float _vignetteAmount;
        private float _bloomAmount;
        private float _lastExposure = float.NaN;
        private float _lastSaturation = float.NaN;
        private float _lastContrast = float.NaN;
        private float _lastTemperature = float.NaN;
        private float _lastVignette = float.NaN;
        private float _lastBloom = float.NaN;
        private Vector4 _lastShadowTone = new Vector4(float.NaN, 0f, 0f, 0f);
        private Vector4 _lastHighlightTone = new Vector4(float.NaN, 0f, 0f, 0f);
        private float _nextApply;
        private bool _photo;
        private bool _paused;
        private float _speed;

        public void Initialize(VisualQuality quality, bool grainEnabled, bool aberrationEnabled, bool depthEnabled)
        {
            _quality = quality;
            _grainEnabled = grainEnabled;
            _aberrationEnabled = aberrationEnabled;
            _depthEnabled = depthEnabled;
            _volume = GetComponent<Volume>();
            if (_volume == null)
                _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 11f;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "Alpine cinematic finish";

            _colour = _profile.Add<ColorAdjustments>(true);
            _colour.postExposure.Override(0f);
            _colour.saturation.Override(4f);
            _colour.contrast.Override(12f);
            _colour.colorFilter.Override(Color.white);

            _whiteBalance = _profile.Add<WhiteBalance>(true);
            _whiteBalance.temperature.Override(0f);
            _whiteBalance.tint.Override(0f);

            _bloom = _profile.Add<Bloom>(true);
            _bloom.threshold.Override(1.35f);
            _bloom.intensity.Override(0.18f);
            _bloom.scatter.Override(0.58f);
            _bloom.tint.Override(new Color(1f, 0.84f, 0.68f));
            _bloom.highQualityFiltering.Override(false);

            _splitTone = _profile.Add<ShadowsMidtonesHighlights>(true);
            _splitTone.shadows.Override(new Vector4(0.96f, 0.99f, 1.07f, 0f));
            _splitTone.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            _splitTone.highlights.Override(new Vector4(1.04f, 1.01f, 0.97f, 0f));

            _vignette = _profile.Add<Vignette>(true);
            _vignette.color.Override(new Color(0.035f, 0.045f, 0.07f));
            _vignette.center.Override(new Vector2(0.5f, 0.53f));
            _vignette.intensity.Override(0.14f);
            _vignette.smoothness.Override(0.68f);

            _grain = _profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Thin1);
            _grain.intensity.Override(0.055f);
            _grain.response.Override(0.72f);

            _aberration = _profile.Add<ChromaticAberration>(true);
            _aberration.intensity.Override(0.025f);

            _depthOfField = _profile.Add<DepthOfField>(true);
            _depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
            _depthOfField.gaussianStart.Override(720f);
            _depthOfField.gaussianEnd.Override(3200f);
            _depthOfField.gaussianMaxRadius.Override(0.38f);

            _motionBlur = _profile.Add<MotionBlur>(true);
            _motionBlur.quality.Override(MotionBlurQuality.Low);
            _motionBlur.intensity.Override(0f);
            _volume.sharedProfile = _profile;
            SetQuality(quality);
        }

        public void SetQuality(VisualQuality quality)
        {
            _quality = quality;
            bool low = quality == VisualQuality.Low;
            bool high = quality == VisualQuality.High;
            if (_volume != null)
                _volume.enabled = !low;
            if (_colour != null) _colour.active = !low;
            if (_whiteBalance != null) _whiteBalance.active = !low;
            if (_bloom != null) _bloom.active = !low && _bloomEnabled;
            if (_splitTone != null) _splitTone.active = !low;
            if (_vignette != null) _vignette.active = !low;
            if (_grain != null) _grain.active = high && _grainEnabled;
            if (_aberration != null) _aberration.active = high && _aberrationEnabled;
            if (_depthOfField != null) _depthOfField.active = high && _depthEnabled && _photo;
            if (_motionBlur != null) _motionBlur.active = !low && _speed > 0.25f;
            _lastExposure = float.NaN;
        }

        public void SetBloom(bool enabled)
        {
            _bloomEnabled = enabled;
            if (_bloom != null)
                _bloom.active = _quality != VisualQuality.Low && enabled;
        }

        public void SetGrain(bool enabled)
        {
            _grainEnabled = enabled;
            if (_grain != null)
                _grain.active = _quality == VisualQuality.High && enabled;
        }

        public void SetAberration(bool enabled)
        {
            _aberrationEnabled = enabled;
            if (_aberration != null)
                _aberration.active = _quality == VisualQuality.High && enabled;
        }

        public void SetDepthOfField(bool enabled)
        {
            _depthEnabled = enabled;
            if (_depthOfField != null)
                _depthOfField.active = enabled && _photo && _quality == VisualQuality.High;
        }

        public void Sync(float hour, float day, WeatherKind weather, float skiSpeed, bool photo, bool paused)
        {
            _photo = photo;
            _paused = paused;
            _speed = Mathf.Clamp01(skiSpeed);
            if (_colour == null || Time.unscaledTime < _nextApply)
                return;
            _nextApply = Time.unscaledTime + 1f / 20f;

            float golden = Mathf.Max(
                Mathf.Clamp01(1f - Mathf.Abs(hour - 18f) / 2.4f),
                Mathf.Clamp01(1f - Mathf.Abs(hour - 6.4f) / 2.2f));
            float exposure = Mathf.Lerp(-0.08f, 0.06f, day);
            float saturation = Mathf.Lerp(0f, 8f, day);
            float contrast = 13f + golden * 3f;
            float temperature = Mathf.Lerp(-10f, 1f, day) + golden * 13f;
            float vignette = 0.13f + skiSpeed * 0.055f + (photo ? 0.07f : 0f);
            float bloom = 0.15f + golden * 0.12f;
            Color filter = Color.white;
            switch (weather)
            {
                case WeatherKind.Storm:
                    exposure -= 0.18f; saturation -= 9f; contrast -= 2f;
                    temperature -= 4f; filter = new Color(0.92f, 0.96f, 1f);
                    break;
                case WeatherKind.Rain:
                    exposure -= 0.08f; saturation -= 7f; filter = new Color(0.95f, 0.97f, 1f);
                    break;
                case WeatherKind.PowderDump:
                    exposure -= 0.06f; saturation -= 3f; contrast -= 1f;
                    break;
                case WeatherKind.Overcast:
                    saturation -= 4f; contrast -= 1f;
                    break;
                case WeatherKind.Clear:
                    saturation += 3f; contrast += 1f;
                    break;
                case WeatherKind.WarmSpell:
                    temperature += 6f; filter = new Color(1f, 0.985f, 0.95f);
                    break;
            }
            if (day < 0.42f)
            {
                exposure += 0.08f;
                temperature -= 5f;
                saturation -= 2f;
            }
            if (_paused)
                saturation -= 5f;
            if (photo)
            {
                contrast += 3f;
                saturation += 2f;
            }

            float blend = Mathf.Clamp01(Time.unscaledDeltaTime * 2.5f);
            _exposure = Mathf.Lerp(_exposure, exposure, blend);
            _saturation = Mathf.Lerp(_saturation, saturation, blend);
            _contrast = Mathf.Lerp(_contrast, contrast, blend);
            _temperature = Mathf.Lerp(_temperature, temperature, blend);
            _vignetteAmount = Mathf.Lerp(_vignetteAmount, vignette, blend);
            _bloomAmount = Mathf.Lerp(_bloomAmount, bloom, blend);
            ApplyIfChanged(_colour.postExposure, _exposure, ref _lastExposure);
            ApplyIfChanged(_colour.saturation, _saturation, ref _lastSaturation);
            ApplyIfChanged(_colour.contrast, _contrast, ref _lastContrast);
            ApplyIfChanged(_whiteBalance.temperature, _temperature, ref _lastTemperature);
            ApplyIfChanged(_vignette.intensity, _vignetteAmount, ref _lastVignette);
            ApplyIfChanged(_bloom.intensity, _bloomAmount, ref _lastBloom);
            float cool = _quality == VisualQuality.High ? 1f : 0.55f;
            float warm = _quality == VisualQuality.High ? 1f : 0.55f;
            Vector4 shadowTone = new Vector4(1f - 0.045f * cool, 1f - 0.012f * cool, 1f + 0.075f * cool, 0f);
            Vector4 highlightTone = new Vector4(1f + (0.025f + golden * 0.035f) * warm,
                1f + golden * 0.008f * warm, 1f - (0.025f + golden * 0.025f) * warm, 0f);
            if (Vector4.Distance(_lastShadowTone, shadowTone) > 0.003f)
            {
                _lastShadowTone = shadowTone;
                _splitTone.shadows.Override(shadowTone);
            }
            if (Vector4.Distance(_lastHighlightTone, highlightTone) > 0.003f)
            {
                _lastHighlightTone = highlightTone;
                _splitTone.highlights.Override(highlightTone);
            }
            _colour.colorFilter.Override(Color.Lerp(_colour.colorFilter.value, filter, blend));
            _grain.active = _quality == VisualQuality.High && _grainEnabled;
            _aberration.active = _quality == VisualQuality.High && _aberrationEnabled;
            bool dof = photo && _depthEnabled && _quality == VisualQuality.High;
            if (_depthOfField.active != dof)
                _depthOfField.active = dof;
            bool blur = _speed > 0.25f && _quality != VisualQuality.Low;
            if (_motionBlur.active != blur)
                _motionBlur.active = blur;
            if (blur)
                _motionBlur.intensity.Override(Mathf.Lerp(0f, 0.12f, _speed));
        }

        private static void ApplyIfChanged(FloatParameter parameter, float value, ref float previous)
        {
            if (Mathf.Abs(previous - value) < 0.003f)
                return;
            previous = value;
            parameter.Override(value);
        }

        private void OnDestroy()
        {
            if (_volume != null && _volume.sharedProfile == _profile)
                _volume.sharedProfile = null;
            if (_profile != null)
            {
                if (Application.isPlaying) Destroy(_profile);
                else DestroyImmediate(_profile);
            }
        }
    }
}
