using System;
using System.Collections.Generic;

namespace Rimverse.Travel
{
    public enum WorldKind
    {
        Rocky,
        Icy,
        Lava,
        GasGiant,
        IceGiant
    }

    public class SeededWorld
    {
        public string name;
        public WorldKind kind;
        public float distanceAu;
        public float radius;
        public float atmosphere;
        public float dayHours;
        public float tilt;
        public bool landing;
    }

    public class SeededSystem
    {
        public uint seed;
        public string name;
        public string spectralLetter;
        public float temperatureK;
        public float solarRadii;
        public float mass;
        public float luminosity;
        public float red;
        public float green;
        public float blue;
        public List<SeededWorld> worlds = new List<SeededWorld>();

        private static readonly StarBand[] Bands =
        {
            new StarBand("M", 0.40f, 3000f, 3850f, 0.30f, 0.66f, 0.20f, 0.60f, 1.00f, 0.62f, 0.42f),
            new StarBand("K", 0.25f, 4000f, 5200f, 0.72f, 0.94f, 0.62f, 0.88f, 1.00f, 0.80f, 0.60f),
            new StarBand("G", 0.20f, 5350f, 5950f, 0.97f, 1.13f, 0.90f, 1.06f, 1.00f, 0.95f, 0.86f),
            new StarBand("F", 0.11f, 6050f, 7200f, 1.17f, 1.38f, 1.08f, 1.38f, 0.96f, 0.97f, 1.00f),
            new StarBand("A", 0.04f, 7500f, 9500f, 1.42f, 1.78f, 1.45f, 2.05f, 0.80f, 0.87f, 1.00f)
        };

        private static readonly string[] Openings = { "Va", "Or", "Ke", "Thal", "Ny", "Ser", "Al", "Mir", "Dra", "Io", "Cal", "Ze", "Hel", "Ar", "Lun", "Bri" };

        private static readonly string[] Middles = { "ra", "li", "to", "ne", "du", "sha", "vi", "mo", "ren", "ka", "zi", "lo" };

        private static readonly string[] Endings = { "n", "s", "th", "ria", "x", "dor", "lis", "ne", "um", "ra", "gon", "phe" };

        public SeededWorld LandingWorld => worlds.Find(world => world.landing);

        public static SeededSystem Generate(uint seed)
        {
            SeedStream stream = new SeedStream(seed);
            StarBand band = PickBand(stream.Next());
            SeededSystem system = new SeededSystem
            {
                seed = seed,
                spectralLetter = band.Letter,
                temperatureK = stream.Range(band.MinKelvin, band.MaxKelvin),
                solarRadii = stream.Range(band.MinRadius, band.MaxRadius),
                mass = stream.Range(band.MinMass, band.MaxMass),
                red = band.Red,
                green = band.Green,
                blue = band.Blue
            };
            double heat = system.temperatureK / 5772.0;
            system.luminosity = (float)(system.solarRadii * system.solarRadii * heat * heat * heat * heat);
            system.name = MakeName(stream);

            float comfortable = (float)Math.Sqrt(system.luminosity) * stream.Range(0.96f, 1.06f);
            int inner = stream.Whole(0, 3);
            int outer = stream.Whole(1, 5);
            float distance = comfortable;
            for (int i = 0; i < inner; i++)
            {
                distance /= stream.Range(1.55f, 2.1f);
                bool molten = distance < comfortable * 0.3f;
                system.worlds.Insert(0, new SeededWorld
                {
                    kind = molten ? WorldKind.Lava : WorldKind.Rocky,
                    distanceAu = distance,
                    radius = stream.Range(0.35f, 1.1f),
                    atmosphere = 0f,
                    dayHours = stream.Range(30f, 400f),
                    tilt = stream.Range(0f, 12f)
                });
            }
            system.worlds.Add(new SeededWorld
            {
                kind = WorldKind.Rocky,
                distanceAu = comfortable,
                radius = stream.Range(0.8f, 1.25f),
                atmosphere = stream.Range(0.85f, 1.2f),
                dayHours = stream.Range(20f, 30f),
                tilt = stream.Range(5f, 32f),
                landing = true
            });
            distance = comfortable;
            for (int i = 0; i < outer; i++)
            {
                distance *= stream.Range(1.6f, 2.3f);
                float roll = stream.Next();
                WorldKind kind = roll < 0.35f ? WorldKind.GasGiant : roll < 0.6f ? WorldKind.IceGiant : roll < 0.85f ? WorldKind.Icy : WorldKind.Rocky;
                bool giant = kind == WorldKind.GasGiant || kind == WorldKind.IceGiant;
                system.worlds.Add(new SeededWorld
                {
                    kind = kind,
                    distanceAu = distance,
                    radius = kind == WorldKind.GasGiant ? stream.Range(7f, 12f) : kind == WorldKind.IceGiant ? stream.Range(3.4f, 4.6f) : stream.Range(0.3f, 1.3f),
                    atmosphere = giant ? 1f : 0f,
                    dayHours = giant ? stream.Range(9f, 18f) : stream.Range(16f, 90f),
                    tilt = stream.Range(0f, 40f)
                });
            }
            for (int i = 0; i < system.worlds.Count; i++)
            {
                system.worlds[i].name = system.name + " " + (char)('b' + i);
            }
            return system;
        }

        private static StarBand PickBand(float roll)
        {
            foreach (StarBand band in Bands)
            {
                if (roll < band.Weight)
                {
                    return band;
                }
                roll -= band.Weight;
            }
            return Bands[0];
        }

        private static string MakeName(SeedStream stream)
        {
            string name = Openings[stream.Whole(0, Openings.Length)];
            if (stream.Next() < 0.7f)
            {
                name += Middles[stream.Whole(0, Middles.Length)];
            }
            return name + Endings[stream.Whole(0, Endings.Length)];
        }

        private readonly record struct StarBand(string Letter, float Weight, float MinKelvin, float MaxKelvin, float MinRadius, float MaxRadius, float MinMass, float MaxMass, float Red, float Green, float Blue);

        private sealed class SeedStream
        {
            private ulong state;

            public SeedStream(uint seed)
            {
                state = seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL;
            }

            public float Next()
            {
                state += 0x9E3779B97F4A7C15UL;
                ulong mixed = state;
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                mixed ^= mixed >> 31;
                return (mixed >> 40) / 16777216f;
            }

            public float Range(float min, float max)
            {
                return min + (max - min) * Next();
            }

            public int Whole(int min, int maxExclusive)
            {
                return Math.Min(maxExclusive - 1, min + (int)(Next() * (maxExclusive - min)));
            }
        }
    }
}
