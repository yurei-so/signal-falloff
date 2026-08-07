namespace SignalFalloff.Core
{
    public struct DegradedSample
    {
        public DegradedSample(
            double trueValue,
            double presentedValue,
            double linkQuality,
            double maximumError,
            long timeBucket)
        {
            TrueValue = trueValue;
            PresentedValue = presentedValue;
            LinkQuality = linkQuality;
            MaximumError = maximumError;
            TimeBucket = timeBucket;
        }

        public double TrueValue { get; private set; }

        public double PresentedValue { get; private set; }

        public double LinkQuality { get; private set; }

        public double MaximumError { get; private set; }

        public long TimeBucket { get; private set; }

        public bool IsExact
        {
            get { return MaximumError == 0d; }
        }
    }
}
