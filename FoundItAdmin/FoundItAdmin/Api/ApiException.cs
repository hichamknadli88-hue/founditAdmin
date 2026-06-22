using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace FoundItAdmin.Api;

public class ApiException : Exception
{
    public int StatusCode { get; }
    public Dictionary<string, string[]>? Errors { get; }

    public ApiException(int statusCode, string message, Dictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }
    public string GetUserMessage()
    {
        if (Errors != null && Errors.Count > 0)
        {
            var firstError = Errors.Values.SelectMany(v => v).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(firstError))
                return firstError;
        }
        return Message;
    }

    public static ApiException FromJson(int statusCode, string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            string message = root.TryGetProperty("message", out var msgEl)
                ? (msgEl.GetString() ?? "Une erreur est survenue.")
                : "Une erreur est survenue.";

            Dictionary<string, string[]>? errors = null;
            if (root.TryGetProperty("errors", out var errEl) && errEl.ValueKind == JsonValueKind.Object)
            {
                errors = new Dictionary<string, string[]>();
                foreach (var prop in errEl.EnumerateObject())
                {
                    var list = new List<string>();
                    foreach (var item in prop.Value.EnumerateArray())
                        list.Add(item.GetString() ?? "");
                    errors[prop.Name] = list.ToArray();
                }
            }

            return new ApiException(statusCode, message, errors);
        }
        catch
        {
            return new ApiException(statusCode, body);
        }
    }
}


