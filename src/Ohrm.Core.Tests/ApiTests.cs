using System.Text.Json;
using Ohrm.Core.Api;
using Xunit;

namespace Ohrm.Core.Tests;

public class ListQueryTests
{
    private static readonly string[] Fields = { "name", "id" };

    private static ListQuery Parse(string? limit = null, string? offset = null, string? field = null, string? order = null, bool unlimited = false)
        => ListQuery.Parse(limit, offset, field, order, Fields, "name", unlimited);

    [Fact]
    public void Defaults_match_the_php_api()
    {
        var q = Parse();
        Assert.Equal(50, q.Limit);
        Assert.Equal(0, q.Offset);
        Assert.Equal("name", q.SortField);
        Assert.False(q.Descending);
        Assert.False(q.Unlimited);
    }

    [Fact]
    public void Valid_values_are_accepted()
    {
        var q = Parse("20", "40", "id", "desc");
        Assert.Equal(20, q.Limit);
        Assert.Equal(40, q.Offset);
        Assert.Equal("id", q.SortField);
        Assert.True(q.Descending);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("1001")]
    [InlineData("0")]
    public void Invalid_limits_are_rejected(string limit)
    {
        var ex = Assert.Throws<InvalidParamApiException>(() => Parse(limit));
        Assert.True(ex.Errors.ContainsKey("limit"));
        Assert.Equal(422, ex.Status);
    }

    [Fact]
    public void Limit_zero_means_all_rows_only_when_the_endpoint_allows_it()
    {
        var q = Parse("0", unlimited: true);
        Assert.True(q.Unlimited);
        Assert.Throws<InvalidParamApiException>(() => Parse("0"));
    }

    [Theory]
    [InlineData("-5")]
    [InlineData("x")]
    public void Invalid_offsets_are_rejected(string offset)
    {
        var ex = Assert.Throws<InvalidParamApiException>(() => Parse(offset: offset));
        Assert.True(ex.Errors.ContainsKey("offset"));
    }

    [Theory]
    [InlineData("password")]
    [InlineData("name; DROP TABLE x")]
    [InlineData("NAME")]
    public void Sort_fields_outside_the_whitelist_are_rejected(string field)
    {
        var ex = Assert.Throws<InvalidParamApiException>(() => Parse(field: field));
        Assert.True(ex.Errors.ContainsKey("sortField"));
    }

    [Fact]
    public void Bad_sort_order_is_rejected()
    {
        var ex = Assert.Throws<InvalidParamApiException>(() => Parse(order: "sideways"));
        Assert.True(ex.Errors.ContainsKey("sortOrder"));
    }

    [Fact]
    public void All_errors_are_reported_together()
    {
        var ex = Assert.Throws<InvalidParamApiException>(() => Parse("x", "y", "z", "w"));
        Assert.Equal(4, ex.Errors.Count);
    }
}

public class EnvelopeTests
{
    private static readonly JsonSerializerOptions Web = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    [Fact]
    public void List_envelope_has_data_meta_total_and_rels()
    {
        var json = JsonSerializer.Serialize(ApiResponse.List<string>(new List<string> { "a", "b" }, 7), Web);
        Assert.Equal("{\"data\":[\"a\",\"b\"],\"meta\":{\"total\":7},\"rels\":[]}", json);
    }

    [Fact]
    public void Single_envelope_has_empty_meta_and_rels()
    {
        var json = JsonSerializer.Serialize(ApiResponse.Ok(new { id = 1 }), Web);
        Assert.Equal("{\"data\":{\"id\":1},\"meta\":{},\"rels\":[]}", json);
    }

    [Fact]
    public void Error_envelope_shape()
    {
        var json = JsonSerializer.Serialize(new ApiErrorEnvelope(403, "Unauthorized"), Web);
        Assert.Equal("{\"error\":{\"status\":403,\"message\":\"Unauthorized\",\"data\":null}}", json);
    }

    [Fact]
    public void Validation_error_carries_per_field_messages()
    {
        var ex = new InvalidParamApiException("username", "Required");
        var json = JsonSerializer.Serialize(new ApiErrorEnvelope(ex.Status, ex.Message, ex.ErrorData), Web);
        Assert.Equal("{\"error\":{\"status\":422,\"message\":\"Invalid Parameter\",\"data\":{\"errors\":{\"username\":[\"Required\"]}}}}", json);
    }

    [Fact]
    public void Exceptions_map_to_their_http_status()
    {
        Assert.Equal(401, new UnauthorizedApiException().Status);
        Assert.Equal(403, new ForbiddenApiException().Status);
        Assert.Equal(404, new NotFoundApiException().Status);
        Assert.Equal(400, new BadRequestApiException("bad").Status);
        Assert.Equal(422, new InvalidParamApiException("field", "message").Status);
    }
}
