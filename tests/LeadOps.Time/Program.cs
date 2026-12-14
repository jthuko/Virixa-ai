using Virixa.Api.Controllers;

var central = TimeZoneInfo.FindSystemTimeZoneById("America/Chicago");
AssertOccurrence(central, new(2, 30), "2027-03-14T06:00:00Z", "2027-03-14T08:00:00Z");
AssertOccurrence(central, new(1, 30), "2027-11-07T05:00:00Z", "2027-11-07T06:30:00Z");
AssertOccurrence(central, new(1, 30), "2027-11-07T06:31:00Z", "2027-11-08T07:30:00Z");
AssertOccurrence(TimeZoneInfo.Utc, new(14, 0), "2027-12-10T14:00:00Z", "2027-12-11T14:00:00Z");
AssertOccurrence(TimeZoneInfo.Utc, new(14, 0), "2027-12-10T10:00:00Z", "2027-12-13T14:00:00Z", new DateOnly(2027, 12, 13));
Console.WriteLine("5 daily scheduling assertions passed.");

static void AssertOccurrence(TimeZoneInfo zone, TimeOnly wallTime, string after, string expected, DateOnly? startDate = null)
{
    var next = OrganizationsController.NextOccurrence(zone, wallTime, DateTimeOffset.Parse(after), startDate);
    if (next != DateTimeOffset.Parse(expected))
        throw new InvalidOperationException($"Expected {expected}, received {next:O}.");
}

