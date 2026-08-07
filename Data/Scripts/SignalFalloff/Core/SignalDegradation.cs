using System;

namespace SignalFalloff.Core
{
    public static class SignalDegradation
    {
        public static DegradedSample Degrade(
            double trueValue,
            long sourceId,
            long receiverId,
            long elapsedTicks,
            double linkQuality,
            double maximumRelativeError,
            double maximumAbsoluteError,
            long bucketTicks)
        {
            if (bucketTicks <= 0)
                throw new ArgumentOutOfRangeException("bucketTicks", "Time bucket length must be positive.");

            if (maximumRelativeError < 0d)
                throw new ArgumentOutOfRangeException("maximumRelativeError", "Relative error must not be negative.");

            if (maximumAbsoluteError < 0d)
                throw new ArgumentOutOfRangeException("maximumAbsoluteError", "Absolute error must not be negative.");

            double quality = Clamp01(linkQuality);
            long bucket = FloorDivide(elapsedTicks, bucketTicks);
            double errorLimit = Math.Max(Math.Abs(trueValue) * maximumRelativeError, maximumAbsoluteError);
            double maximumError = errorLimit * (1d - quality);

            if (maximumError == 0d)
                return new DegradedSample(trueValue, trueValue, quality, 0d, bucket);

            long bucketStart = bucket * bucketTicks;
            double progress = (double)(elapsedTicks - bucketStart) / bucketTicks;
            double blend = SmoothStep(Clamp01(progress));
            double currentNoise = UnitNoise(sourceId, receiverId, bucket);
            double nextNoise = UnitNoise(sourceId, receiverId, bucket + 1);
            double noise = currentNoise + ((nextNoise - currentNoise) * blend);
            double presentedValue = trueValue + (noise * maximumError);

            return new DegradedSample(trueValue, presentedValue, quality, maximumError, bucket);
        }

        private static double Clamp01(double value)
        {
            if (value < 0d)
                return 0d;
            if (value > 1d)
                return 1d;
            return value;
        }

        private static double SmoothStep(double value)
        {
            return value * value * (3d - (2d * value));
        }

        private static long FloorDivide(long dividend, long divisor)
        {
            long quotient = dividend / divisor;
            long remainder = dividend % divisor;
            return remainder < 0 ? quotient - 1 : quotient;
        }

        private static double UnitNoise(long sourceId, long receiverId, long bucket)
        {
            ulong state = unchecked((ulong)sourceId);
            state ^= RotateLeft(unchecked((ulong)receiverId), 21);
            state ^= RotateLeft(unchecked((ulong)bucket), 42);
            ulong hash = Mix(state);
            double zeroToOne = (hash >> 11) * (1d / 9007199254740992d);
            return (zeroToOne * 2d) - 1d;
        }

        private static ulong RotateLeft(ulong value, int count)
        {
            return (value << count) | (value >> (64 - count));
        }

        private static ulong Mix(ulong value)
        {
            unchecked
            {
                value += 0x9E3779B97F4A7C15UL;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }
    }
}
