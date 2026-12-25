using System.Text.Json;
using Dafter.Api.Json;
using Dafter.Application.Auth;
using Dafter.Api.Controllers;
using Dafter.Application.Calendar;
using Dafter.Domain.Calendar;
using Dafter.Domain.Members;

namespace Dafter.UnitTests;

/// <summary>
/// The tree page decides between "add a person" and "suggest a person" by comparing the
/// role it was given to the string "Admin". While the API wrote the role as a number that
/// comparison was always false, so the admin's add was filed as a suggestion and never
/// appeared in the tree. These tests pin the wire format that makes the comparison work.
/// </summary>
public sealed class ProfileSerializationTests
{
    [Fact]
    public void The_profile_sends_the_role_as_a_name_not_a_number()
    {
        var profile = new MemberProfile(Guid.NewGuid(), "أمين", "admin@dafter.local", null,
            MemberRole.Admin, MemberStatus.Active, true, DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(profile, ApiJson.Options);

        Assert.Contains("\"role\":\"Admin\"", json);
        Assert.DoesNotContain("\"role\":1", json);
    }

    [Fact]
    public void An_rsvp_answer_arrives_as_a_name_and_binds()
    {
        var request = JsonSerializer.Deserialize<RsvpRequest>("{\"answer\":\"Yes\",\"headcount\":3}", ApiJson.Options);

        Assert.NotNull(request);
        Assert.Equal(RsvpAnswer.Yes, request!.Answer);
        Assert.Equal(3, request.Headcount);
    }
}
