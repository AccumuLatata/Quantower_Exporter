using System.Reflection;

namespace Exporter.Core;

/// <summary>
/// Reads RJBO2's closed-bar watermark. Legacy RJBO v5 has no such field.
/// </summary>
public static class RjboProcessedBar
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static bool TryRead(object instance, out DateTime lastProcessedUtc)
    {
        lastProcessedUtc = DateTime.MinValue;
        if (instance is null)
            return false;

        if (TryMember(instance, "_lastProcessedBarTime", out DateTime value)
            || TryMember(instance, "LastProcessedBarTime", out value)
            || TryMember(instance, "_lastLiveBarTime", out value)
            || TryMember(instance, "LastLiveBarTime", out value))
        {
            lastProcessedUtc = AsUtc(value);
            return true;
        }

        return false;
    }

    public static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static bool TryMember(object instance, string name, out DateTime value)
    {
        value = default;
        Type type = instance.GetType();
        try
        {
            PropertyInfo? property = type.GetProperty(name, Flags);
            if (property is not null
                && property.GetIndexParameters().Length == 0
                && property.PropertyType == typeof(DateTime))
            {
                value = (DateTime)property.GetValue(instance)!;
                return true;
            }

            FieldInfo? field = type.GetField(name, Flags);
            if (field is not null && field.FieldType == typeof(DateTime))
            {
                value = (DateTime)field.GetValue(instance)!;
                return true;
            }
        }
        catch
        {
            return false;
        }

        return false;
    }
}
