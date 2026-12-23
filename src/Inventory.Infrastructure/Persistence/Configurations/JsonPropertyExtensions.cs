using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal static class JsonPropertyExtensions
{
    private static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web);

    public static PropertyBuilder<T> HasJsonbConversion<T>(
        this PropertyBuilder<T> builder)
        where T : class
    {
        var converter = new ValueConverter<T, string>(
            value => Serialize(value),
            json => Deserialize<T>(json));

        var comparer = new ValueComparer<T>(
            (left, right) =>
                Serialize(left) == Serialize(right),
            value =>
                Serialize(value).GetHashCode(),
            value =>
                Deserialize<T>(Serialize(value)));

        builder.HasConversion(converter, comparer);

        builder.HasColumnType("jsonb");

        return builder;
    }

    private static string Serialize<T>(T value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    private static T Deserialize<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, Options)!;
    }
}