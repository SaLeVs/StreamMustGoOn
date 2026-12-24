namespace Interfaces
{
    /// <summary>
    /// The reasons shown under "INDISPONÍVEL" (see <see cref="IInteractionBlockReason"/>), in one place
    /// so every object explains itself in the same words. They follow what the tutorial chat tells the
    /// player ("É missão de outro jogador. Só o dono pode pegar.", "Ache o QUADRO DE LUZ"...), so the
    /// prompt reminds them of a lesson instead of teaching a new phrase. The words are in the "Game" table.
    /// </summary>
    public static class InteractionBlockText
    {
        public static string OtherPlayersMission => GameText.Get("BlockOtherPlayersMission");
        public static string NotYourMission => GameText.Get("BlockNotYourMission");
        public static string OnlyOwnerTakes => GameText.Get("BlockOnlyOwnerTakes");
        public static string OnlyOwnerUses => GameText.Get("BlockOnlyOwnerUses");
        public static string OnlyOwnerTurns => GameText.Get("BlockOnlyOwnerTurns");
        public static string MissionComplete => GameText.Get("BlockMissionComplete");

        public static string SlotTaken => GameText.Get("BlockSlotTaken");
        public static string FullInventoryOnTotem => GameText.Get("BlockFullInventoryOnTotem");
        public static string FullInventory => GameText.Get("BlockFullInventory");

        public static string LightsAreOn => GameText.Get("BlockLightsAreOn");

        public static string BoardInUse => GameText.Get("BlockBoardInUse");

        public static string AlreadyReady => GameText.Get("BlockAlreadyReady");
        public static string NotYourTotem => GameText.Get("BlockNotYourTotem");
        public static string NotOpenYet => GameText.Get("BlockNotOpenYet");

        /// <summary>
        /// Who a mission belongs to, put the way the tutorial put it: someone else's, or nobody's yet.
        /// <paramref name="ownerAssigned"/> false covers a piece still waiting for its mission.
        /// </summary>
        public static string Ownership(bool ownerAssigned, string onlyOwner)
        {
            return ownerAssigned ? $"{OtherPlayersMission}\n{onlyOwner}" : NotYourMission;
        }
    }
}
