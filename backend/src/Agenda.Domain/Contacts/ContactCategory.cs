namespace Agenda.Domain.Contacts;

/// <summary>
/// BR-06 — Every contact belongs to exactly one category, used for grouping and
/// filtering in the UI. Persisted as an int so adding members is a safe change.
/// </summary>
public enum ContactCategory
{
    Personal = 1,
    Work = 2,
    Family = 3,
    Supplier = 4,
    Other = 99,
}
