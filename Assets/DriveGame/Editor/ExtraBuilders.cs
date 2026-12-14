using System.Text;

namespace DriveGame.EditorTools
{
    /// <summary>Hooks for the City, Hill Climb and Menu builders.</summary>
    public static class ExtraBuilders
    {
        public static void Prefabs(DGAssets a, StringBuilder log)
        {
            CityBuilder.Prefabs(a, log);
            HillBuilder.Prefabs(a, log);
        }

        public static void Scenes(DGAssets a, StringBuilder log)
        {
            log.Append(CityBuilder.Build(a)).Append("; ");
            log.Append(HillBuilder.Build(a)).Append("; ");
            log.Append(MenuBuilder.Build(a)).Append("; ");
        }

        public static string Scene(DGAssets a, string name)
        {
            switch (name)
            {
                case "city": return CityBuilder.Build(a);
                case "hill": return HillBuilder.Build(a);
                case "menu": return MenuBuilder.Build(a);
                default: return "unknown scene " + name;
            }
        }
    }
}
