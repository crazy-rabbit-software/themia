using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-24371] What a module's code reads of the shared formats, off its compiled code: every method of its assembly and all it calls in
/// Themia's own, down to where a format is read.
/// </summary>
internal static class FormatReach
{
    private static readonly OpCode[] One = new OpCode[256];
    private static readonly OpCode[] Two = new OpCode[256];
    private static readonly Dictionary<MethodBase, IReadOnlyList<MethodBase>> Known = [];

    static FormatReach()
    {
        foreach (var code in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)f.GetValue(null)!))
        {
            (code.Size == 1 ? One : Two)[(byte)code.Value] = code;
        }
    }

    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The format <paramref name="method"/> itself reads; none for any other method.</summary>
    private static WidgetFormats Reads(MethodBase method) => (method.DeclaringType?.Name, method.Name) switch
    {
        (nameof(RegionFormat), "Uses24Hour") or (nameof(RegionValues), "get_Use24Hour") => WidgetFormats.Clock,
        (nameof(RegionValues), "get_WeekStart") => WidgetFormats.WeekStart,
        (nameof(RegionValues), "get_Temperature") => WidgetFormats.Temperature,
        _ => WidgetFormats.None,
    };

    /// <summary>The formats <paramref name="module"/> reads, each with the way there, the module's method first; nothing past a method <paramref name="stops"/> holds.</summary>
    public static Dictionary<WidgetFormats, string> Of(Assembly module, Func<MethodBase, bool> stops)
    {
        ArgumentNullException.ThrowIfNull(module);
        var from = new Dictionary<MethodBase, MethodBase?>();
        var next = new Queue<MethodBase>();
        foreach (var method in module.GetTypes().SelectMany(Methods).Where(m => !stops(m)))
        {
            from[method] = null;
            next.Enqueue(method);
        }

        var found = new Dictionary<WidgetFormats, string>();
        while (next.TryDequeue(out var at))
        {
            if (Reads(at) is var format and not WidgetFormats.None)
            {
                found.TryAdd(format, Way(at, from));
                continue;
            }

            foreach (var called in Calls(at))
            {
                if (!stops(called) && from.TryAdd(called, at))
                {
                    next.Enqueue(called);
                }
            }
        }

        return found;
    }

    private static IEnumerable<MethodBase> Methods(Type type) => type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared));

    private static string Way(MethodBase at, Dictionary<MethodBase, MethodBase?> from)
    {
        var way = new List<string>();
        for (MethodBase? m = at; m is not null; m = from[m])
        {
            way.Insert(0, $"{m.DeclaringType?.Name}.{m.Name}");
        }

        return string.Join(" > ", way);
    }

    private static IReadOnlyList<MethodBase> Calls(MethodBase method)
    {
        if (!Known.TryGetValue(method, out var calls))
        {
            Known[method] = calls = [.. Read(method).Distinct()];
        }

        return calls;
    }

    private static bool Ours(MethodBase method) => method.DeclaringType?.Assembly.GetName().Name?.StartsWith("Themia.", StringComparison.Ordinal) == true;

    private static IEnumerable<MethodBase> Read(MethodBase method)
    {
        if (method.GetCustomAttribute<StateMachineAttribute>() is { } machine)
        {
            foreach (var step in Methods(machine.StateMachineType))
            {
                yield return step;
            }
        }

        if (method.GetMethodBody()?.GetILAsByteArray() is not { } il)
        {
            yield break;
        }

        var ofType = method.DeclaringType is { IsGenericType: true } t ? t.GetGenericArguments() : null;
        var ofMethod = method.IsGenericMethod ? method.GetGenericArguments() : null;
        for (var i = 0; i < il.Length;)
        {
            var code = il[i] == 0xFE ? Two[il[i + 1]] : One[il[i]];
            i += code.Size;
            if (code.OperandType is OperandType.InlineMethod or OperandType.InlineTok)
            {
                if (method.Module.ResolveMember(BitConverter.ToInt32(il, i), ofType, ofMethod) is MethodBase called && Ours(called))
                {
                    // One entry for a generic method, whatever it is called with.
                    yield return called is MethodInfo { IsGenericMethod: true, IsGenericMethodDefinition: false } generic ? generic.GetGenericMethodDefinition() : called;
                }
            }

            i += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, i)),
                _ => 4,
            };
        }
    }
}
