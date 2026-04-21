using System.Collections;
using System.Reflection;
using JsonApiClient.Attributes;
using JsonApiClient.Extensions;
using JsonApiClient.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JsonApiClient.Serialization;

internal static class JsonApiBodySerializer
{
    internal static string SerializeForCreate(IJsonApiResource resource)
    {
        var data = BuildResourceObject(resource);
        return new JObject { ["data"] = data }.ToString(Formatting.None);
    }

    internal static string SerializeForUpdate(IJsonApiResource resource)
    {
        var data = BuildResourceObject(resource);
        return new JObject { ["data"] = data }.ToString(Formatting.None);
    }

    internal static string SerializeRelationshipData(IEnumerable<IJsonApiResource> resources)
    {
        var data = new JArray(resources.Select(BuildResourceIdentifier));
        return new JObject { ["data"] = data }.ToString(Formatting.None);
    }

    internal static string SerializeRelationshipData(IJsonApiResource? resource)
    {
        JToken data = resource == null ? JValue.CreateNull() : BuildResourceIdentifier(resource);
        return new JObject { ["data"] = data }.ToString(Formatting.None);
    }

    internal static JObject BuildResourceObject(IJsonApiResource resource)
    {
        var obj = new JObject { ["type"] = resource.Type };

        var id = resource.Id;
        if (!string.IsNullOrEmpty(id))
            obj["id"] = id;

        if (!string.IsNullOrEmpty(resource.Lid))
            obj["lid"] = resource.Lid;

        var attributes = new JObject();
        var relationships = new JObject();

        foreach (var prop in resource.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.Name is "Id" or "Lid" or "Type") continue;

            var value = prop.GetValue(resource);
            var propName = GetPropertyName(prop);

            if (prop.GetCustomAttribute<JAttrAttribute>() != null)
            {
                if (value != null)
                    attributes[propName] = JToken.FromObject(value);
            }
            else if (prop.GetCustomAttribute<JRelAttribute>() != null)
            {
                if (value is IJsonApiResource related)
                {
                    relationships[propName] = new JObject { ["data"] = BuildResourceIdentifier(related) };
                }
                else if (value is IEnumerable enumerable && value is not string)
                {
                    var items = new JArray();
                    foreach (var item in enumerable)
                    {
                        if (item is IJsonApiResource relatedItem)
                            items.Add(BuildResourceIdentifier(relatedItem));
                    }
                    if (items.Count > 0)
                        relationships[propName] = new JObject { ["data"] = items };
                }
            }
        }

        if (attributes.HasValues)
            obj["attributes"] = attributes;
        if (relationships.HasValues)
            obj["relationships"] = relationships;

        return obj;
    }

    internal static JObject BuildResourceIdentifier(IJsonApiResource resource) =>
        new() { ["type"] = resource.Type, ["id"] = resource.Id };

    private static string GetPropertyName(PropertyInfo prop)
    {
        var jsonProp = prop.GetCustomAttribute<JsonPropertyAttribute>();
        return jsonProp?.PropertyName ?? prop.Name.Uncapitalize();
    }
}
