using HocKyDauTien.Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Audio
{
    /// <summary>Ba thanh âm lượng trong menu tạm dừng, dùng chung cài đặt với menu chính.</summary>
    public sealed class PauseAudioSliders : MonoBehaviour
    {
        [SerializeField] Slider master;
        [SerializeField] TextMeshProUGUI masterText;
        [SerializeField] Slider music;
        [SerializeField] TextMeshProUGUI musicText;
        [SerializeField] Slider sfx;
        [SerializeField] TextMeshProUGUI sfxText;

        public Slider Music => music;

        public void Wire(Slider masterSlider, TextMeshProUGUI masterLabel, Slider musicSlider,
            TextMeshProUGUI musicLabel, Slider sfxSlider, TextMeshProUGUI sfxLabel)
        {
            master = masterSlider;
            masterText = masterLabel;
            music = musicSlider;
            musicText = musicLabel;
            sfx = sfxSlider;
            sfxText = sfxLabel;
        }

        void Awake()
        {
            master.onValueChanged.AddListener(_ => Apply());
            music.onValueChanged.AddListener(_ => Apply());
            sfx.onValueChanged.AddListener(_ => Apply());
        }

        void OnEnable()
        {
            var settings = GameSession.Instance.AudioSettings;
            master.SetValueWithoutNotify(settings.masterVolume);
            music.SetValueWithoutNotify(settings.musicVolume);
            sfx.SetValueWithoutNotify(settings.sfxVolume);
            RefreshLabels();
        }

        void Apply()
        {
            GameSession.Instance.UpdateAudioSettings(master.value, music.value, sfx.value);
            RefreshLabels();
        }

        void RefreshLabels()
        {
            masterText.text = $"{Mathf.RoundToInt(master.value * 100f)}%";
            musicText.text = $"{Mathf.RoundToInt(music.value * 100f)}%";
            sfxText.text = $"{Mathf.RoundToInt(sfx.value * 100f)}%";
        }
    }
}
