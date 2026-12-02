using Microsoft.AspNetCore.Http;
using System.Globalization;

namespace Kmg.Lumini.BuildingBlocks.Api.DataBinder;

public class HttpDataBinder(IHttpContextAccessor httpContextAccessor) : IDataBinder
{
    public Task<TModel> Bind<TModel>(TModel model) where TModel : class, new()
    {
        var http = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("HttpContext is not available.");

        var type = typeof(TModel);

        foreach (var property in type.GetProperties())
        {
            if (!property.CanWrite)
            {
                continue;
            }

            object? value = null;

            if (http.Request.Query.TryGetValue(property.Name, out var queryValues))
            {
                var queryValue = queryValues.FirstOrDefault();

                if (queryValue != null && TryConvert(queryValue, property.PropertyType, out var converted))
                {
                    value = converted;
                }
            }

            // Route values take precedence over query string values.
            if (http.Request.RouteValues.TryGetValue(property.Name, out var routeValue) &&
                routeValue?.ToString() is { } routeString &&
                TryConvert(routeString, property.PropertyType, out var routeConverted))
            {
                value = routeConverted;
            }

            if (value != null)
            {
                property.SetValue(model, value);
            }
        }

        return Task.FromResult(model);
    }

    private static bool TryConvert(string raw, Type targetType, out object? value)
    {
        value = null;

        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (type == typeof(string))
        {
            value = raw;
            return true;
        }

        if (type == typeof(Guid))
        {
            if (Guid.TryParse(raw, out var guid))
            {
                value = guid;
                return true;
            }

            return false;
        }

        if (type.IsEnum)
        {
            if (Enum.TryParse(type, raw, ignoreCase: true, out var enumValue))
            {
                value = enumValue;
                return true;
            }

            return false;
        }

        try
        {
            value = Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            return false;
        }
    }
}
