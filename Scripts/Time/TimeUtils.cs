using System.Runtime.InteropServices;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// Wrapper for common 'update every [x]' scenarios.
/// </summary>
[System.Serializable]
public struct TickTracker
{
    public float Interval;
    
    private double LastTime;

    /// <summary>
    /// Returns true and updates internal time if interval has been reached
    /// </summary>
    public bool PopTick(double time)
    {
        if (time - LastTime >= Interval)
        {
            LastTime = time;
            return true;
        }
        return false;
    }
}

/// <summary>
/// Marks a certain time. Makes it easy to measure time since and time until (without needing to go as far as a Timer)
/// </summary>
public struct TimeMark
{
    public double ReferenceTime;

    public float TimeSince => Mathf.Max((float)(Time.timeAsDouble - ReferenceTime), 0);
    public float TimeUntil => Mathf.Max((float)(ReferenceTime - Time.timeAsDouble), 0);
}

[NoAutoStaticsCleanup]
public static class TimeUtils
{
    [StructLayout(LayoutKind.Explicit)]
    private struct FloatHelper
    {
        [FieldOffset(0)] public float floatValue;
        [FieldOffset(0)] public uint uintValue;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct DoubleHelper
    {
        [FieldOffset(0)] public double doubleValue;
        [FieldOffset(0)] public ulong ulongValue;
    }

    /// <summary>
    /// Increments a float by the smallest possible unit
    /// </summary>
    private static float IncrementFloatMinutely(float value)
    {
        FloatHelper helper = new FloatHelper()
        {
            floatValue = value
        };
        helper.uintValue++;
        return helper.floatValue;
    }

    /// <summary>
    /// Increments a double by the smallest possible unit
    /// </summary>
    private static double IncrementDoubleMinutely(double value)
    {
        DoubleHelper helper = new DoubleHelper()
        {
            doubleValue = value
        };
        helper.ulongValue++;
        return helper.doubleValue;
    }

    /// <summary>
    /// Quantises a time into the given tick rate.
    /// </summary>
    public static float Quantize(float time, int ticksPerSecond)
    {
        // IncrementFloatMinutely is used so that Quantize() can be called on the result of another Quantize() and still return the same value. Without it they can return different values.
        Debug.Assert(ticksPerSecond > 0);
        return (long)(IncrementFloatMinutely(time * ticksPerSecond)) / (float)ticksPerSecond;
    }

    /// <summary>
    /// Quantises a time into the given tick rate
    /// </summary>
    public static double Quantize(double time, int ticksPerSecond)
    {
        Debug.Assert(ticksPerSecond > 0);
        return (long)(IncrementDoubleMinutely(time * ticksPerSecond)) / (double)ticksPerSecond;
    }

    /// <summary>
    /// If the given time and delta time can be considered a tick at the rate of ticksPerSecond
    /// 
    /// Any kind of scaled or unscaled time can be provided as long as the deltaTime has already been applied to the time
    /// </summary>
    public static bool IsTick(float time, float deltaTime, int ticksPerSecond)
    {
        return (long)(time * ticksPerSecond) != (long)((time - deltaTime) * ticksPerSecond);
    }

    /// <summary>
    /// If the given time and delta time can be considered a tick at the rate of ticksPerSecond
    /// 
    /// Any kind of scaled or unscaled time can be provided as long as the deltaTime has already been applied to the time
    /// </summary>
    public static bool IsTick(double time, double deltaTime, int ticksPerSecond)
    {
        return (long)(time * ticksPerSecond) != (long)((time - deltaTime) * ticksPerSecond);
    }

    /// <summary>
    /// Converts seconds to a frame number with the given frames per second.
    /// Aims to be reversible - so SecondsToFrame(FrameToSeconds(...)) should return the original value
    /// </summary>
    public static int SecondsToFrame(double seconds, int framesPerSecond) => (int)(IncrementDoubleMinutely(seconds) * framesPerSecond);


    /// <summary>
    /// Converts a frame number to seconds with the given frames per second
    /// Aims to be reversible - so SecondsToFrame(FrameToSeconds(...)) should return the original value
    /// </summary>
    public static double FrameToSeconds(int frame, int framesPerSecond) => (double)frame / framesPerSecond;

    public enum SecondsToStringFormat
    {
        MinutesColonSeconds,
    }

    /// <summary>
    /// Simple quick seconds to 00:00 format time string
    /// </summary>
    private readonly static char[] timerStringChars = new char[5];
    public static string SecondsToString(int seconds, SecondsToStringFormat format = SecondsToStringFormat.MinutesColonSeconds)
    {
        int secondsClamped = Mathf.Clamp(seconds, 0, 60 * 99 + 59);
        timerStringChars[0] = (char)('0' + secondsClamped / 60 / 10);
        timerStringChars[1] = (char)('0' + (secondsClamped / 60) % 10);
        timerStringChars[2] = ':';
        timerStringChars[3] = (char)('0' + ((secondsClamped % 60) / 10));
        timerStringChars[4] = (char)('0' + ((secondsClamped % 60) % 10));
        return new string(timerStringChars);
    }

    public static void SetNow(this ref TimeMark timeMark) => timeMark.ReferenceTime = Time.timeAsDouble;
    public static void SetLater(this ref TimeMark timeMark, float duration) => timeMark.ReferenceTime = Time.timeAsDouble + duration;
}