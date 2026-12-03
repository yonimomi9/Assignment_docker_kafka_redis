using System.Text.Json;
using Dashop.Api.Dtos;
using Dashop.Api.Models;

namespace Dashop.Api.Tests;

public class UserDtoTests
{
    [Fact]
    public void The_dto_type_has_no_password_property()
    {
        var names = typeof(UserDto).GetProperties().Select(p => p.Name);

        Assert.DoesNotContain(names, n => n.Contains("password", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_json_of_the_dto_does_not_contain_the_hash()
    {
        var user = new User(1, "dana", "Dana", "Levi", "dana@dashop.local", "$2a$11$THIS-IS-THE-HASH", [Roles.Operator], ["Labs"]);

        var json = JsonSerializer.Serialize(UserDto.From(user), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("THIS-IS-THE-HASH", json);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"username\":\"dana\"", json); // camelCase, the fields the table needs are there
    }
}
