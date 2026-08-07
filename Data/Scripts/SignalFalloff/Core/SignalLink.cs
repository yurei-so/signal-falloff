namespace SignalFalloff.Core
{
    public static class SignalLink
    {
        public static double CalculateQuality(double distanceMeters, double maximumRangeMeters)
        {
            if (distanceMeters <= 0d)
                return 1d;

            if (maximumRangeMeters <= 0d || distanceMeters >= maximumRangeMeters)
                return 0d;

            return 1d - (distanceMeters / maximumRangeMeters);
        }
    }
}
