using System.Text.Json.Serialization;

namespace DogBreeding.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LitterStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Published = 3
}