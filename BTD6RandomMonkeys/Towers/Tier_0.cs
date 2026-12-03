using BTD_Mod_Helper.Api.ModOptions;

namespace RandomMonkeys.Towers
{
    class Tier_0 : BaseMonkey
    {
        public override string Description => "Random Tower Tier 0";
        public override bool DontAddToShop => false;
        public override string DisplayName => "Tier 0";
        protected override string IconName => "Tier0";
        internal override int Index => 0;
        protected override int Order => 0;
        public override ModSettingHotkey Hotkey => BloonsMod.Main.RandomTier0;
    }
}
