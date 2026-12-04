using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardsCodeNameConverter : JsonConverter<SamContractAwardsCodeName>
{
    public override SamContractAwardsCodeName? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using JsonDocument jsonDocument = JsonDocument.ParseValue(ref reader);
        JsonElement rootElement = jsonDocument.RootElement;
        if (rootElement.ValueKind != JsonValueKind.Object)
        {
            return new SamContractAwardsCodeName
            {
                Name = GetScalarValue(rootElement)
            };
        }

        string? code = null;
        string? name = null;
        Dictionary<string, JsonElement> dictionary = new Dictionary<string, JsonElement>();
        foreach (JsonProperty item in rootElement.EnumerateObject())
        {
            if (item.NameEquals("code"))
            {
                code = GetScalarValue(item.Value);
            }
            else if (item.NameEquals("name"))
            {
                name = GetScalarValue(item.Value);
            }
            else
            {
                dictionary[item.Name] = item.Value.Clone();
            }
        }

        return new SamContractAwardsCodeName
        {
            Code = code,
            Name = name,
            AdditionalData = dictionary.Count == 0 ? null : dictionary
        };
    }

    public override void Write(Utf8JsonWriter writer, SamContractAwardsCodeName value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        if (value.Code != null)
        {
            writer.WriteString("code", value.Code);
        }
        if (value.Name != null)
        {
            writer.WriteString("name", value.Name);
        }
        if (value.AdditionalData != null)
        {
            foreach (var (text, jsonElement) in value.AdditionalData)
            {
                if (text != "code" && text != "name")
                {
                    writer.WritePropertyName(text);
                    jsonElement.WriteTo(writer);
                }
            }
        }
        writer.WriteEndObject();
    }

    private static string? GetScalarValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => element.GetRawText(),
            JsonValueKind.Undefined or JsonValueKind.Null => null,
            _ => element.GetRawText()
        };
    }
}
