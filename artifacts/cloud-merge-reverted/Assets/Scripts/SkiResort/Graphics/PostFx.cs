using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AlpineResort.Graphics
{
    public enum VisualQuality
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// The colour grade. URP post-processing is what turns a flat white mountain into something
    /// with depth: bloom picks out lamps and sunlit snow, ACES rolls the highlights off instead of
    /// clipping them, and the vignette frames the shot. Everything is driven from the clock and the
    /// weather so the mountain changes character through the day.
    /// </summary>
    public sealed class PostFx : MonoBehaviour
    {
        private Volume _volume;
        private VolumeProfile _profile;
        private Bloom _bloom;
        private Tonemapping _tonemapping;
        private ColorAdjustments _colours;
        private WhiteBalance _whiteBalance;
        private Vignette _vignette;
        private FilmGrain _grain;
        private ChromaticAberration _aberration;
        private LiftGammaGain _liftGammaGain;
        private ShadowsMidtonesHighlights _smh;
        private DepthOfField _depthOfField;
        private MotionBlur _motionBlur;

        private float _exposure = 0.05f;
        private float _saturation = 6f;
        private float _contrast = 12f;
        private float _temperature = 0f;
        private float _vignetteTarget = 0.32f;
        private float _aberrationTarget = 0.12f;
        private float _bloomIntensity = 0.75f;

        public VisualQuality Quality = VisualQuality.High;

        // Individual switches, laid on top of the preset rather than instead of it: an effect turned
        // on here still stays off on a preset that cannot afford it, so Low remains cheap.
        public bool BloomEnabled = true;
        public bool GrainEnabled = true;
        public bool AberrationEnabled = true;
        public bool DepthOfFieldEnabled = true;

        /// <summary>Whether each pass is really running, after the preset has had its say.</summary>
        public bool BloomActive { get { return _bloom != null && _bloom.active; } }
        public bool GrainActive { get { return _grain != null && _grain.active; } }
        public bool AberrationActive { get { return _aberration != null && _aberration.active; } }

        public void SetBloom(bool enabled)
        {
            BloomEnabled = enabled;
            ApplyQuality();
        }

        public void SetGrain(bool enabled)
        {
            GrainEnabled = enabled;
            ApplyQuality();
        }

        public void SetAberration(bool enabled)
        {
            AberrationEnabled = enabled;
            ApplyQuality();
        }

        public void SetDepthOfField(bool enabled)
        {
            DepthOfFieldEnabled = enabled;
            if (!enabled && _depthOfField != null)
                _depthOfField.active = false;
        }

        public void Initialize(VisualQuality quality)
        {
            Quality = quality;
            if (GetComponent<Volume>() == null)
                _volume = gameObject.AddComponent<Volume>();
            else
                _volume = GetComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "Alpine grade";

            _tonemapping = _profile.Add<Tonemapping>(true);
            _tonemapping.mode.Override(TonemappingMode.ACES);

            _bloom = _profile.Add<Bloom>(true);
            // Above snow luminance, or the whole mountain blooms into a white haze.
            _bloom.threshold.Override(1.2f);
            _bloom.intensity.Override(0.62f);
            _bloom.scatter.Override(0.68f);
            _bloom.tint.Override(new Color(1f, 0.96f, 0.92f));
            _bloom.highQualityFiltering.Override(true);

            _colours = _profile.Add<ColorAdjustments>(true);
            _colours.postExposure.Override(0.05f);
            _colours.contrast.Override(10f);
            _colours.saturation.Override(6f);
            _colours.colorFilter.Override(Color.white);

            _whiteBalance = _profile.Add<WhiteBalance>(true);
            _whiteBalance.temperature.Override(0f);
            _whiteBalance.tint.Override(0f);

            _vignette = _profile.Add<Vignette>(true);
            _vignette.color.Override(new Color(0.02f, 0.03f, 0.06f));
            _vignette.center.Override(new Vector2(0.5f, 0.52f));
            _vignette.intensity.Override(0.32f);
            _vignette.smoothness.Override(0.52f);
            _vignette.rounded.Override(false);

            _grain = _profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Thin1);
            _grain.intensity.Override(0.1f);
            _grain.response.Override(0.75f);

            _aberration = _profile.Add<ChromaticAberration>(true);
            _aberration.intensity.Override(0.12f);

            _liftGammaGain = _profile.Add<LiftGammaGain>(true);
            _liftGammaGain.lift.Override(new Vector4(0.99f, 0.99f, 1.0f, 0f));
            _liftGammaGain.gamma.Override(new Vector4(1f, 1f, 1f, 0f));
            _liftGammaGain.gain.Override(new Vector4(1f, 1f, 1f, 0f));

            _smh = _profile.Add<ShadowsMidtonesHighlights>(true);
            _smh.shadows.Override(new Vector4(0.96f, 0.98f, 1.06f, 0f));
            _smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            _smh.highlights.Override(new Vector4(1.02f, 1f, 0.97f, 0f));

            _depthOfField = _profile.Add<DepthOfField>(true);
            _depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
            _depthOfField.gaussianStart.Override(3000f);
            _depthOfField.gaussianEnd.Override(6000f);
            _depthOfField.gaussianMaxRadius.Override(0.5f);

            _motionBlur = _profile.Add<MotionBlur>(true);
            _motionBlur.intensity.Override(0.12f);
            _motionBlur.quality.Override(MotionBlurQuality.Low);

            _volume.sharedProfile = _profile;
            ApplyQuality();
        }

        /// <summary>Graphics presets. Low drops every expensive effect; High is the full grade.</summary>
        public void SetQuality(VisualQuality quality)
        {
            Quality = quality;
            ApplyQuality();
        }

        private void ApplyQuality()
        {
            bool low = Quality == VisualQuality.Low;
            bool high = Quality == VisualQuality.High;

            if (_bloom != null)
            {
                _bloom.active = !low && BloomEnabled;
                _bloom.highQualityFiltering.Override(high);
            }
            if (_tonemapping != null)
                _tonemapping.active = !low;
            if (_grain != null)
                _grain.active = high && GrainEnabled;
            if (_aberration != null)
                _aberration.active = high && AberrationEnabled;
            if (_liftGammaGain != null)
                _liftGammaGain.active = high;
            if (_smh != null)
                _smh.active = high;
            if (_depthOfField != null)
                _depthOfField.active = false; // switched on only in photo mode
            if (_motionBlur != null)
                _motionBlur.active = false; // switched on only at ski speed
        }

        /// <summary>
        /// Called every frame or two. `day` is 0 at night and 1 at noon, `weatherMood` rises with
        /// storms, `skiSpeed` is 0..1 and `photo` toggles the shallow-focus look.
        /// </summary>
        public void Sync(float hour, float day, WeatherKind weather, bool night, float skiSpeed, bool photo, bool paused)
        {
            if (_colours == null)
                return;

            float dusk = Mathf.Clamp01(1f - Mathf.Abs(hour - 18.0f) / 2.2f);
            float dawn = Mathf.Clamp01(1f - Mathf.Abs(hour - 6.6f) / 2.0f);
            float golden = Mathf.Max(dusk, dawn);

            float exposure = Mathf.Lerp(-0.12f, 0.05f, day);
            float saturation = Mathf.Lerp(-2f, 7f, day);
            float contrast = 10f;
            float temperature = Mathf.Lerp(-14f, 2f, day) + golden * 12f;
            float vignette = Mathf.Lerp(0.42f, 0.3f, day);
            float bloom = Mathf.Lerp(1.25f, 0.72f, day);
            Color filter = Color.white;

            switch (weather)
            {
                case WeatherKind.Storm:
                    exposure -= 0.18f;
                    saturation -= 10f;
                    contrast -= 3f;
                    temperature -= 6f;
                    vignette += 0.08f;
                    bloom += 0.1f;
                    filter = new Color(0.93f, 0.96f, 1f);
                    break;
                case WeatherKind.Rain:
                    exposure -= 0.08f;
                    saturation -= 8f;
                    contrast += 2f;
                    filter = new Color(0.93f, 0.96f, 0.99f);
                    break;
                case WeatherKind.PowderDump:
                    exposure -= 0.04f;
                    saturation -= 3f;
                    contrast -= 2f;
                    vignette += 0.04f;
                    break;
                case WeatherKind.Overcast:
                    saturation -= 5f;
                    contrast -= 1f;
                    break;
                case WeatherKind.Clear:
                    saturation += 4f;
                    contrast += 2f;
                    temperature += 3f;
                    bloom -= 0.05f;
                    break;
                case WeatherKind.WarmSpell:
                    temperature += 10f;
                    saturation += 3f;
                    filter = new Color(1f, 0.98f, 0.94f);
                    break;
            }

            if (night)
            {
                exposure += 0.12f;
                saturation -= 4f;
                temperature -= 8f;
                bloom += 0.15f;
                contrast += 2f;
            }

            if (skiSpeed > 0.01f)
            {
                vignette += skiSpeed * 0.14f;
                saturation += skiSpeed * 5f;
                contrast += skiSpeed * 4f;
            }

            if (photo)
            {
                vignette = 0.5f;
                contrast += 6f;
                saturation += 6f;
            }

            if (paused)
                saturation -= 6f;

            // Smooth every value so weather changes do not snap the grade.
            float blend = Mathf.Clamp01(Time.unscaledDeltaTime * 1.8f);
            _exposure = Mathf.Lerp(_exposure, exposure, blend);
            _saturation = Mathf.Lerp(_saturation, saturation, blend);
            _contrast = Mathf.Lerp(_contrast, contrast, blend);
            _temperature = Mathf.Lerp(_temperature, temperature, blend);
            _vignetteTarget = Mathf.Lerp(_vignetteTarget, vignette, blend);
            _bloomIntensity = Mathf.Lerp(_bloomIntensity, bloom, blend);
            float aberration = 0.1f + skiSpeed * 0.35f;

            _colours.postExposure.Override(_exposure);
            _colours.saturation.Override(_saturation);
            _colours.contrast.Override(_contrast);
            _colours.colorFilter.Override(Color.Lerp(_colours.colorFilter.value, filter, blend));
            _whiteBalance.temperature.Override(_temperature);
            _vignette.intensity.Override(_vignetteTarget);
            _bloom.intensity.Override(_bloomIntensity);
            _aberration.intensity.Override(Mathf.Lerp(_aberration.intensity.value, aberration, blend));

            if (_depthOfField != null)
            {
                bool wantDof = photo && DepthOfFieldEnabled;
                if (_depthOfField.active != wantDof)
                    _depthOfField.active = wantDof;
                if (wantDof)
                {
                    _depthOfField.gaussianStart.Override(900f);
                    _depthOfField.gaussianEnd.Override(7000f);
                    _depthOfField.gaussianMaxRadius.Override(0.75f);
                }
            }

            if (_motionBlur != null)
            {
                bool wantBlur = skiSpeed > 0.25f && Quality != VisualQuality.Low;
                if (_motionBlur.active != wantBlur)
                    _motionBlur.active = wantBlur;
                if (wantBlur)
                    _motionBlur.intensity.Override(Mathf.Lerp(0f, 0.32f, skiSpeed));
            }
        }
    }
}
