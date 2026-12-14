using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Intent.Modules.Blazor.Api;

public class RouteManager
{
    public RouteManager(string route)
    {
        Route = route;
    }

    public string Route { get; private set; }

    public bool HasParameterExpression(string parameterName)
    {
        foreach (var expression in GetExpressions(Route))
        {
            var name = Regex.Split(expression, @"[:?]").First();
            if (parameterName.Equals(name, StringComparison.InvariantCultureIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public void ReplaceParameterExpression(string parameterName, string replaceWith)
    {
        foreach (var expression in GetExpressions(Route))
        {
            var name = Regex.Split(expression, @"[:?]").First();
            if (parameterName.Equals(name, StringComparison.InvariantCultureIgnoreCase))
            {
                Route = Route.Replace($"{{{expression}}}", replaceWith);
            }
        }
    }

    /// <summary>
    /// The names of the route's parameter expressions, without constraints or optional markers: "{id:guid}" gives
    /// "id". Read it before replacing any expression, because a replacement is itself written as "{value}".
    /// </summary>
    public IReadOnlyList<string> GetParameterNames()
    {
        return GetExpressions(Route).Select(x => Regex.Split(x, @"[:?]").First()).Distinct().ToList();
    }

    private List<string> GetExpressions(string str)
    {
        var result = new List<string>();
        while (str.IndexOf("{", StringComparison.Ordinal) != -1 && str.IndexOf("}", StringComparison.Ordinal) != -1)
        {
            var fromPos = str.IndexOf("{", StringComparison.Ordinal) + 1;
            var toPos = str.IndexOf("}", StringComparison.Ordinal);

            if (fromPos >= toPos)
            {
                throw new FormatException($"Route '{str}' is not formatted corrected. Brace pairing {{ }} is invalid.");
            }

            var expression = str[fromPos..toPos];
            result.Add(expression);
            str = str[(str.IndexOf("}", StringComparison.Ordinal) + 1)..];
        }

        return result;
    }

    public void AddParameter(string parameterName, string value)
    {
        if (!Route.Contains('?'))
        {
            Route = Route.Insert(Route.LastIndexOf("\""), $"?{parameterName}={value}");
            return;
        }
        Route = Route.Insert(Route.LastIndexOf("\""), $"&{parameterName}={value}");
    }
}
