namespace TornSignal
{
    public static class StarRating
    {
        public static int ForWin(int used, int target)
        {
            int excess = used - target;
            if (excess <= 0) return 3;
            return excess <= 2 ? 2 : 1;
        }
    }
}
