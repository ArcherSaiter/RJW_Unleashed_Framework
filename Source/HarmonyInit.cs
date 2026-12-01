using System.Reflection;
using HarmonyLib;
using Verse;

namespace RJW_Unleashed_Framework
{
    [StaticConstructorOnStartup]
    internal static class HarmonyInit
    {
        static HarmonyInit()
        {
            new Harmony("rjw.unleashed.framework").PatchAll(Assembly.GetExecutingAssembly());
        }
    }
}
