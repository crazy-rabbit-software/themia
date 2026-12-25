using Themia.Core.Office;
using Themia.Sdk.Kit;

namespace Themia.Widget.Contacts;

/// <summary>[S-23672] A way to reach a person: a number or an address.</summary>
/// <param name="Works">Whether a phone link or a new mail can be made of it; one that cannot is said and not pressed.</param>
public sealed record ContactWay(ContactLinkKind Kind, string Value, bool Works);

/// <summary>[S-23672] What the card says of the person, in words, before any size is known.</summary>
/// <param name="Job">What they do; <paramref name="Company"/> where.</param>
/// <param name="Phone">The number the card calls: their first that can be called; null for none.</param>
/// <param name="Email">The address it writes to, the same way.</param>
/// <param name="Why">What the card waits for; null with a person.</param>
public sealed record ContactFacts(string Name, string Job, string Company, ContactWay? Phone, ContactWay? Email, string? Why = null)
{
    /// <summary>The first word of the name.</summary>
    public string First => Name.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries) is [var first, ..] ? first : Name;

    /// <summary>"Design lead · Lumen Labs", then the shorter wording; none where neither is known.</summary>
    public IReadOnlyList<string> Roles => Job.Length > 0 && Company.Length > 0 ? [$"{Job} · {Company}", Job] : Job.Length > 0 ? [Job] : Company.Length > 0 ? [Company] : [];

    /// <summary>Call, then write: always in this order.</summary>
    public IReadOnlyList<ContactWay> Ways => [.. new[] { Phone, Email }.OfType<ContactWay>()];

    public static ContactFacts Of(Contact person)
    {
        ArgumentNullException.ThrowIfNull(person);
        static ContactWay? Way(ContactLinkKind kind, IEnumerable<string?> values)
        {
            List<ContactWay> ways = [.. values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => new ContactWay(kind, v!.Trim(), ContactLinks.Build(kind, v) is not null))];
            return ways.Find(w => w.Works) ?? ways.FirstOrDefault();
        }

        return new ContactFacts(
            person.Name.Trim(),
            person.JobTitle?.Trim() ?? string.Empty,
            person.Company?.Trim() ?? string.Empty,
            Way(ContactLinkKind.Call, [person.Phone, .. person.OtherPhones]),
            Way(ContactLinkKind.Email, [person.Email, .. person.OtherEmails]));
    }

    /// <summary>[S-16973] No one to show yet: why (WR-10).</summary>
    public static ContactFacts Waiting(string why) => new(string.Empty, string.Empty, string.Empty, null, null, why);

    /// <summary>[S-16973] Whether the one picked is in none of the address books any more: every source answered and none holds them.</summary>
    public static bool Gone(KitScreenKind screen, bool failed, string picked, bool found)
        => screen is KitScreenKind.Items or KitScreenKind.Empty && !failed && picked.Length > 0 && !found;
}
