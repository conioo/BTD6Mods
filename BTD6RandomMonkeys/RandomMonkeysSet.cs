using BTD_Mod_Helper.Api.Towers;

namespace RandomMonkeys.Set
{
    public class RandomMonkeysSet : ModTowerSet
    {
        public override string DisplayName => "Random";
        public override string Container => "ItemsContainer";
        public override string Button => "RandomButton";
        public override string ContainerLarge => "ItemsContainer";
        public override string Portrait => "ItemsContainer";
        public override bool AllowInRestrictedModes => false;
        public override bool ShowInMonkeysScreen => true;
    }
}
