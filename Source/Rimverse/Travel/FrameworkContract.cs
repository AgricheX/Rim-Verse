using System.Collections.Generic;
using HarmonyLib;

namespace Rimverse.Travel
{
    public static class FrameworkContract
    {
        private static readonly string[] Members =
        {
            "InterstellarFramework.Api.IsfBodyManager:Create",
            "InterstellarFramework.Travel.SystemInstantiation:Plan",
            "InterstellarFramework.Travel.SystemInstantiation:Commit",
            "InterstellarFramework.Travel.InterstellarHandover:Arrive",
            "InterstellarFramework.Planets.InterstellarWorldComponent:HasLiveLayers",
            "InterstellarFramework.Planets.PlanetContext:For"
        };

        private static List<string> missing;

        public static bool Satisfied => Missing.Count == 0;

        public static string MissingList => string.Join(", ", Missing);

        private static List<string> Missing
        {
            get
            {
                if (missing == null)
                {
                    missing = new List<string>();
                    foreach (string member in Members)
                    {
                        string[] parts = member.Split(':');
                        System.Type type = AccessTools.TypeByName(parts[0]);
                        if (type == null || !AccessTools.GetDeclaredMethods(type).Exists(method => method.Name == parts[1]))
                        {
                            missing.Add(member);
                        }
                    }
                }
                return missing;
            }
        }
    }
}
