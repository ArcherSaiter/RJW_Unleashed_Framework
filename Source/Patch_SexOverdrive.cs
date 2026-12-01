using HarmonyLib;
using rjw;
using Verse;

namespace RJW_Unleashed_Framework
{
    /// <summary>
    /// Preserves <see cref="JobDriver_Sex.ticks_left"/> during <see cref="JobDriver_Sex.Orgasm"/>
    /// when Sex Overdrive (<see cref="JobDriver_Sex.neverendingsex"/>) is active on an initiator,
    /// so each cycle runs its full normal act duration before triggering act-finish hooks.
    /// </summary>
    [HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.Orgasm))]
    public static class Patch_JobDriver_Sex_Orgasm
    {
        public static void Prefix(JobDriver_Sex __instance, out int __state)
        {
            __state = __instance.ticks_left;
        }

        public static void Postfix(JobDriver_Sex __instance, int __state)
        {
            if (__instance is JobDriver_SexBaseInitiator
                && __instance.neverendingsex
                && __instance.ticks_left == __instance.duration
                && __state < __instance.duration)
            {
                __instance.ticks_left = __state;
            }
        }
    }

    /// <summary>
    /// Intercepts act cycle completion in <see cref="JobDriver_Sex.SexTick"/> while Sex Overdrive is active:
    /// resets timers to loop the toil and invokes <see cref="SexUtility.ProcessSex"/> / <see cref="SexUtility.Aftersex"/>
    /// so vanilla RJW and submod act-finish hooks fire once per completed cycle.
    /// </summary>
    [HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.SexTick))]
    public static class Patch_JobDriver_Sex_SexTick
    {
        public static void Postfix(JobDriver_Sex __instance)
        {
            if (__instance is not JobDriver_SexBaseInitiator initiator || !initiator.neverendingsex || initiator.ticks_left > 0)
            {
                return;
            }

            int nextDuration = initiator.duration > 0 ? initiator.duration : 1000;
            initiator.ticks_left = nextDuration;
            if (initiator.Partner?.jobs?.curDriver is JobDriver_SexBaseReciever receiver)
            {
                receiver.ticks_left = receiver.duration > 0 ? receiver.duration : nextDuration;
            }

            SexProps props = initiator.Sexprops;
            if (props == null)
            {
                return;
            }

            if (props.sexType == xxx.rjwSextype.Masturbation || props.partner == null)
            {
                SexUtility.Aftersex(props);
            }
            else
            {
                SexUtility.ProcessSex(props);
            }

            if (initiator is JobDriver_RapeComfortPawn && initiator.Partner?.records != null)
            {
                initiator.Partner.records.Increment(xxx.GetRapedAsComfortPawn);
            }

            if (props.usedCondom)
            {
                RefreshCondomForNextCycle(initiator, props);
            }
        }

        private static void RefreshCondomForNextCycle(JobDriver_SexBaseInitiator initiator, SexProps props)
        {
            Pawn pawn = initiator.pawn;
            Pawn partner = initiator.Partner;
            bool nextCondom = false;

            if (initiator is JobDriver_RapeComfortPawn)
            {
                if (partner != null && !partner.Dead)
                {
                    if (partner.Spawned && partner.GetRoom() != null)
                    {
                        CondomUtility.GetCondomFromRoom(partner);
                    }
                    nextCondom = CondomUtility.TryUseCondom(partner);
                }
            }
            else if (initiator is JobDriver_Mating)
            {
                if (partner != null && !partner.Dead && xxx.is_human(partner))
                {
                    nextCondom = CondomUtility.TryUseCondom(partner);
                }
            }
            else
            {
                if (initiator is JobDriver_BestialityForFemale && pawn != null && !pawn.Dead && pawn.Spawned && pawn.GetRoom() != null)
                {
                    CondomUtility.GetCondomFromRoom(pawn);
                }
                nextCondom = (pawn != null && !pawn.Dead && CondomUtility.TryUseCondom(pawn))
                    || (partner != null && !partner.Dead && CondomUtility.TryUseCondom(partner));
            }

            props.usedCondom = nextCondom;
            if (partner?.jobs?.curDriver is JobDriver_SexBaseReciever rec && rec.Sexprops != null)
            {
                rec.Sexprops.usedCondom = nextCondom;
            }
        }
    }
}
