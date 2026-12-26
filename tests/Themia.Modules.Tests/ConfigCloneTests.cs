using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-13a] [S-6903] Every setting of every kind outlives a copy (undo, duplicate, a view's copy): each stored setting is given a value
/// that is not its default, the config is cloned, and the clone stores the same. A setting forgotten in a <c>Clone</c> fails
/// here by its name, so no kind needs a clone test of its own.
/// </summary>
public sealed class ConfigCloneTests
{
    public static TheoryData<string> Kinds()
    {
        var kinds = new TheoryData<string>();
        foreach (var widget in ModuleCatalog.Widgets)
        {
            kinds.Add(widget.Id.Value);
        }

        return kinds;
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S13a_every_setting_of_every_kind_survives_a_clone_and_is_the_clones_own(string kind)
    {
        var problems = new List<string>();
        var fresh = ModuleCatalog.Of(new WidgetId(kind)).CreateDefault();
        foreach (var setting in Settings(fresh.GetType()))
        {
            var config = ModuleCatalog.Of(new WidgetId(kind)).CreateDefault();
            var standard = setting.GetValue(config);
            if (!Another(setting.PropertyType, standard, 0, out var value))
            {
                problems.Add($"{setting.Name}: this test cannot make another {setting.PropertyType.Name}");
                continue;
            }

            setting.SetValue(config, value);
            var stored = Stored(setting, config);
            if (stored == Stored(setting, fresh))
            {
                // A setter that holds its range: the value given is one it does not take.
                problems.Add($"{setting.Name}: still its default after a change");
                continue;
            }

            var clone = config.Clone();
            Assert.NotSame(config, clone);
            Assert.IsType(config.GetType(), clone);
            if (Stored(setting, clone) != stored)
            {
                problems.Add($"{setting.Name}: lost in Clone");
            }
            else if (value is IList { IsReadOnly: false } or HeadConfig && ReferenceEquals(setting.GetValue(config), setting.GetValue(clone)))
            {
                problems.Add($"{setting.Name}: the clone edits the original's");
            }
        }

        Assert.True(problems.Count == 0, $"{kind}: {string.Join("; ", problems)}");
    }

    private static IEnumerable<PropertyInfo> Settings(Type type)
        => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p is { CanRead: true, CanWrite: true } && p.SetMethod!.IsPublic && p.GetIndexParameters().Length == 0
                && !IsOwnId(p) && p.GetCustomAttribute<JsonIgnoreAttribute>() is not { Condition: JsonIgnoreCondition.Always });

    /// <summary>[S-1411] A desktop icon's id is its own: a copy gets a new one.</summary>
    private static bool IsOwnId(PropertyInfo setting) => setting is { Name: "ItemId", DeclaringType.Name: "DesktopItemConfig" };

    /// <summary>The setting as text, its nested ids left out: a copy's are fresh ([S-1411]).</summary>
    private static string Stored(PropertyInfo setting, WidgetConfig config)
        => JsonSerializer.Serialize(setting.GetValue(config), setting.PropertyType, Plain);

    private static readonly JsonSerializerOptions Plain = new();

    /// <summary>A value of <paramref name="type"/> that is not <paramref name="now"/>.</summary>
    private static bool Another(Type type, object? now, int depth, out object? value)
    {
        value = null;
        if (depth > 6)
        {
            return false;
        }

        if (Nullable.GetUnderlyingType(type) is { } inner)
        {
            return Another(inner, now, depth, out value);
        }

        if (type.IsEnum)
        {
            value = Enum.GetValues(type).Cast<object>().LastOrDefault(v => !v.Equals(now));
            return value is not null;
        }

        value = type switch
        {
            _ when type == typeof(string) => now is "abc" ? "abd" : "abc",
            _ when type == typeof(bool) => now is not true,
            _ when type == typeof(int) => (now as int? ?? 0) + 1,
            _ when type == typeof(long) => (now as long? ?? 0) + 1,
            _ when type == typeof(double) => (now as double? ?? 0) + 1,
            _ when type == typeof(DateOnly) => (now as DateOnly? ?? new DateOnly(2026, 1, 1)).AddDays(1),
            _ when type == typeof(TimeOnly) => (now as TimeOnly? ?? new TimeOnly(1, 0)).AddHours(1),
            _ when type == typeof(DateTime) => (now as DateTime? ?? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).AddDays(1),
            _ when type == typeof(DateTimeOffset) => (now as DateTimeOffset? ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)).AddDays(1),
            _ when type == typeof(Uri) => new Uri("https://example.com/abc"),
            _ => null,
        };
        if (value is not null)
        {
            return true;
        }

        if (type != typeof(string) && type.IsGenericType && type.GetGenericArguments() is [var key, var held] && typeof(IDictionary).IsAssignableFrom(typeof(Dictionary<,>).MakeGenericType(key, held)) && type.IsAssignableFrom(typeof(Dictionary<,>).MakeGenericType(key, held)))
        {
            var map = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(key, held))!;
            if (!Another(key, null, depth + 1, out var k) || !Another(held, null, depth + 1, out var v))
            {
                return false;
            }

            map.Add(k!, v);
            value = map;
            return true;
        }

        if (Item(type) is { } item)
        {
            if (!Another(item, null, depth + 1, out var one))
            {
                return false;
            }

            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item))!;
            foreach (var kept in now as IEnumerable ?? Array.Empty<object>())
            {
                list.Add(kept);
            }

            if (list.Count > 0 && list.Contains(one))
            {
                list.Clear();
            }
            else
            {
                list.Add(one);
            }

            var array = Array.CreateInstance(item, list.Count);
            list.CopyTo(array, 0);
            value = type.IsArray ? array
                : type.IsAssignableFrom(list.GetType()) ? list
                : Activator.CreateInstance(type, list);
            return true;
        }

        return Object(type, now, depth, out value);
    }

    private static Type? Item(Type type)
        => type.IsArray ? type.GetElementType()
            : type.IsGenericType && type.GetInterfaces().Append(type).FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)) is { } many ? many.GetGenericArguments()[0]
            : null;

    /// <summary>A record or a nested config: made anew, then its settable members given other values.</summary>
    private static bool Object(Type type, object? now, int depth, out object? value)
    {
        value = null;
        if (type.IsAbstract)
        {
            return false;
        }

        foreach (var make in type.GetConstructors().OrderBy(c => c.GetParameters().Length))
        {
            var parts = make.GetParameters();
            if (parts is [var only] && only.ParameterType == type)
            {
                continue;
            }

            var given = new object?[parts.Length];
            var all = true;
            for (var i = 0; i < parts.Length && all; i++)
            {
                all = Another(parts[i].ParameterType, null, depth + 1, out given[i]);
            }

            if (all)
            {
                value = make.Invoke(given);
                break;
            }
        }

        if (value is null && type.IsValueType)
        {
            value = Activator.CreateInstance(type);
        }

        if (value is null)
        {
            return false;
        }

        foreach (var member in Settings(type))
        {
            if (Another(member.PropertyType, member.GetValue(value), depth + 1, out var other))
            {
                member.SetValue(value, other);
            }
        }

        return !Equals(value, now);
    }
}
