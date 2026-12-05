using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(FishingPlus.Core), "FishingPlus", "1.2.1", "Starbuck097", null)]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace FishingPlus
{
    public class Core : MelonMod
    {
        private float _languageTimer;

        public override void OnInitializeMelon()
        {
            FishPlusSettings.Create();

            LoggerInstance.Msg("Initialized. Verbose log: "
                + (FishPlusSettings.Verbose ? "on" : "off"));

            SettingsLanguagePatches.InstallGuiPatches();
        }

        public override void OnUpdate()
        {
            _languageTimer += Time.deltaTime;
            if (_languageTimer >= 0.5f)
            {
                _languageTimer = 0f;

                try { FishingPlusLocalization.Watch(); }
                catch { }
            }
        }
    }
}
