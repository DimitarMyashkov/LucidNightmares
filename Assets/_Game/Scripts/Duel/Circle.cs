namespace LucidNightmares.Duel
{
    /// <summary>The level of the Inferno a duel takes place in. Each one bends a rule for both duelists.</summary>
    public enum Circle { None, Limbo, Greed }

    public static class CircleRules
    {
        public static void Apply(Circle circle, DuelistRules rules)
        {
            switch (circle)
            {
                case Circle.Limbo:
                    rules.CanHeal = false;
                    break;
                case Circle.Greed:
                    rules.CardsPerDraw = 2;
                    rules.HandLimit = 4;
                    break;
            }
        }

        public static string Describe(Circle circle)
        {
            switch (circle)
            {
                case Circle.Limbo: return "Limbo: nobody can restore Sanity.";
                case Circle.Greed: return "Greed: draw 2 cards each turn, hand limit 4.";
                default: return "";
            }
        }
    }
}
