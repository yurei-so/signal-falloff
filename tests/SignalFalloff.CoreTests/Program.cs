using System;
using SignalFalloff.Core;

internal static class Program
{
    private const long BucketTicks = TimeSpan.TicksPerSecond * 5;

    private static int Main()
    {
        ExactLinkPreservesTruth();
        SameInputsAreDeterministic();
        ReceiverIdentityChangesNoise();
        ErrorStaysBounded();
        NoiseIsContinuousAcrossBucketBoundary();
        InvalidConfigurationFailsSafe();
        LinkQualityFallsWithDistance();

        Console.WriteLine("SignalFalloff core checks passed.");
        return 0;
    }

    private static void ExactLinkPreservesTruth()
    {
        DegradedSample sample = Sample(42d, 1d, 123L, 456L, BucketTicks);
        AssertEqual(42d, sample.PresentedValue, "Perfect links must preserve the true value.");
        Assert(sample.IsExact, "Perfect links must be marked exact.");
    }

    private static void SameInputsAreDeterministic()
    {
        DegradedSample first = Sample(80d, 0.3d, 123L, 456L, BucketTicks * 3);
        DegradedSample second = Sample(80d, 0.3d, 123L, 456L, BucketTicks * 3);
        AssertEqual(first.PresentedValue, second.PresentedValue, "Identical inputs must produce identical degradation.");
    }

    private static void ReceiverIdentityChangesNoise()
    {
        DegradedSample first = Sample(80d, 0.3d, 123L, 456L, BucketTicks * 3);
        DegradedSample second = Sample(80d, 0.3d, 123L, 789L, BucketTicks * 3);
        Assert(first.PresentedValue != second.PresentedValue, "Different receivers should not share identical noise.");
    }

    private static void ErrorStaysBounded()
    {
        for (long tick = -BucketTicks * 2; tick <= BucketTicks * 4; tick += BucketTicks / 20)
        {
            DegradedSample sample = Sample(80d, 0d, 123L, 456L, tick);
            double error = Math.Abs(sample.PresentedValue - sample.TrueValue);
            Assert(error <= sample.MaximumError + 0.000000001d, "Presented error exceeded its advertised bound.");
        }
    }

    private static void NoiseIsContinuousAcrossBucketBoundary()
    {
        long boundary = BucketTicks * 4;
        DegradedSample before = Sample(80d, 0d, 123L, 456L, boundary - 1);
        DegradedSample after = Sample(80d, 0d, 123L, 456L, boundary);
        Assert(Math.Abs(before.PresentedValue - after.PresentedValue) < 0.000001d, "Noise jumped at a time-bucket boundary.");
    }

    private static void InvalidConfigurationFailsSafe()
    {
        DegradedSample sample = SignalDegradation.Degrade(
            1d,
            1L,
            2L,
            0L,
            0.5d,
            -0.1d,
            -1d,
            0L);

        AssertEqual(1d, sample.PresentedValue, "Malformed error limits must clamp to exact output.");
        Assert(sample.IsExact, "Malformed error limits must fail closed to an exact sample.");
    }

    private static void LinkQualityFallsWithDistance()
    {
        AssertEqual(1d, SignalLink.CalculateQuality(0d, 50000d), "Zero distance must have perfect quality.");
        AssertEqual(0.5d, SignalLink.CalculateQuality(25000d, 50000d), "Half range must have half quality.");
        AssertEqual(0d, SignalLink.CalculateQuality(50000d, 50000d), "Maximum range must have no quality.");
        AssertEqual(0d, SignalLink.CalculateQuality(60000d, 50000d), "Beyond range must have no quality.");
    }

    private static DegradedSample Sample(double value, double quality, long source, long receiver, long ticks)
    {
        return SignalDegradation.Degrade(value, source, receiver, ticks, quality, 0.25d, 1d, BucketTicks);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void AssertEqual(double expected, double actual, string message)
    {
        if (expected != actual)
            throw new InvalidOperationException(message + " Expected " + expected + ", got " + actual + ".");
    }
}
