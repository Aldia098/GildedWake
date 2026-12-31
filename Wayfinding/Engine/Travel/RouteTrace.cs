// SPDX-License-Identifier: AGPL-3.0-or-later
namespace MappingTheRealm;

// The CN host uses non-null structured log arguments. Optional route measurements
// (e.g. a missing flight segment) are normal and must not abort the route.
internal static class RouteTrace
{
    private static object[] Values(object?[] values)
    {
        for (int i = 0; i < values.Length; i++)
            values[i] ??= "—";
        return values!;
    }

    internal static void Information(string message, params object?[] values)
        => Svc.Log.Debug(message, Values(values));

    internal static void Debug(string message, params object?[] values)
        => Svc.Log.Verbose(message, Values(values));
}
