using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dafter.Api.Json;

/// <summary>
/// One place that decides how the API writes and reads JSON. Enums travel as names, so a
/// client can compare a role to "Admin" and send "Yes" for an RSVP. With the framework
/// default they travel as numbers, which quietly turned the admin's tree add into a
/// suggestion and would reject a "Yes" RSVP.
/// </summary>
public static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
