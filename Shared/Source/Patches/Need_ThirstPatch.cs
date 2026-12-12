using DubsBadHygiene;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace LetMeDrink.Patches
{
    [HarmonyPatch(typeof(Need_Thirst), nameof(Need_Thirst.NeedInterval))]
    public static class Need_ThirstPatch
    {
        private static readonly float DrinkThreshold = new JobGiver_DrinkWater().MinLevel;

        // Downed animals cannot start a drinking job. Let them drink in place
        // before Bad Hygiene applies this interval's dehydration effects.
        public static void Prefix(Need_Thirst __instance, Pawn ___pawn)
        {
            var pawn = ___pawn;
            if (!pawn.Spawned || !pawn.Downed || !pawn.RaceProps.Animal
                || __instance.CurLevel > DrinkThreshold || __instance.IsFrozen || pawn.roping?.IsRoped == true)
                return;

            var map = pawn.Map;
            foreach (var offset in GenAdj.AdjacentCells)
            {
                var cell = pawn.Position + offset;
                if (!cell.InBounds(map))
                    continue;

                // Water troughs use the same building class as pet water bowls.
                if (!(cell.GetFirstThing(map, LetMeDrinkDefOf.PetWaterBowl) is Building_WaterTrough bowl)
                    || !bowl.Working().Accepted || bowl.IsForbidden(pawn) || bowl.IsBurning()
                    || !pawn.CanReachImmediate(bowl, PathEndMode.Touch) || !pawn.CanReserve(bowl))
                    continue;

                __instance.Drink(__instance.MaxLevel - __instance.CurLevel);
                bowl.UseBucket();
                SanitationUtil.ContaminationCheckDrinking(pawn, bowl.ContamLevel());
                return;
            }
        }
    }
}
