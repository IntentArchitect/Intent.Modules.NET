using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.AspNetCore;
using Intent.Modules.Common.DriftEngine.Stacks.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Intent.Modules.Common.DriftEngine.Stacks.Protobuf;

/// <summary>
/// The security of a Service's Operations that no HTTP setting exposes (<c>security</c>, and <c>security.roles</c> and
/// <c>security.policy</c> where Secured names them), from the Secured and Unsecured stereotypes on the operation, else its
/// Service, else <c>None</c>, as <c>intent.http</c> claims an HTTP operation's. Which of them a gRPC service serves is the
/// code's to say (<see cref="GrpcSecurityReader"/>): one of any other Service states nothing (<c>blocked</c>, no finding).
/// </summary>
internal sealed class GrpcSecuritySource : IClaimSource
{
    public IEnumerable<ClaimSpec> Claims(ModelContext model)
    {
        if (!model.Designers.Contains(GrpcService.Designer))
        {
            yield break;
        }

        foreach (var service in model.Elements(GrpcService.Designer, "Service").Where(x => !model.HasStereotype(x, "Http Service Settings")))
        {
            foreach (var operation in GrpcService.Operations(service).Where(x => !model.HasStereotype(x, "Http Settings")))
            {
                var member = new ClaimRef(GrpcService.Designer, operation.Id, "member.exists");
                var stated = new[] { operation, service }.FirstOrDefault(x => model.HasStereotype(x, "Unsecured") || model.HasStereotype(x, "Secured"));
                var security = stated is null ? "None" : model.HasStereotype(stated, "Unsecured") ? "Unsecured" : "Secured";
                yield return new ClaimSpec
                {
                    Designer = GrpcService.Designer, Element = operation, Kind = "security", Expected = security, DependsOn = member,
                    Source = "the Secured and Unsecured stereotypes on the operation, else on its service"
                };

                if (security != "Secured")
                {
                    continue;
                }

                foreach (var (kind, property) in new[] { ("security.roles", "Roles"), ("security.policy", "Policy") })
                {
                    if (model.Stereotype(stated!, "Secured", property) is { Length: > 0 } named)
                    {
                        yield return new ClaimSpec
                        {
                            Designer = GrpcService.Designer, Element = operation, Kind = kind, Expected = named, DependsOn = member,
                            WaitsOn = [new ClaimRef(GrpcService.Designer, operation.Id, "security")],
                            Source = stated == operation ? $"the operation's Secured {property}" : $"its service's Secured {property}"
                        };
                    }
                }
            }
        }
    }
}

/// <summary>
/// How ASP.NET Core secures a gRPC service's method, a method of a class deriving from the base protoc generates
/// (<c>Basket.BasketBase</c>), read as an endpoint's (<see cref="Security"/>), most specific first: the method's
/// <c>[AllowAnonymous]</c> or <c>[Authorize]</c>; the method rejecting a caller that isn't authenticated itself, by throwing
/// an <c>RpcException</c> with <c>StatusCode.Unauthenticated</c>, directly or through a method of its own class
/// (<c>ThrowNotAuthenticated()</c>); the class's attributes and its bases'; <c>RequireAuthorization</c> or
/// <c>AllowAnonymous</c> chained on its <c>MapGrpcService&lt;T&gt;()</c>; the authorization fallback policy. With none, it
/// is <c>None</c>.
/// </summary>
internal sealed class GrpcSecurityReader : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = Security.Kinds;

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.Element.SpecializationType != "Operation" || context.Element.ParentElement is not { SpecializationType: "Service" } service
            || context.Model.HasStereotype(context.Element, "Http Settings") || context.Model.HasStereotype(service, "Http Service Settings")
            || (context.Type ?? context.TypeOf(service)) is not { } type)
        {
            return null;
        }

        if (!GrpcServiceReader.GeneratedBases(context.Code, type).Any())
        {
            return ClaimReading.CantVerify("blocked", $"`{type.Name}` is no gRPC service, and no HTTP setting exposes `{context.Element.Name}`, so nothing secures it.");
        }

        if ((context.Member ?? context.MemberOf(context.Element)) is not { Kind: "method" } method)
        {
            return null;
        }

        var code = context.Code;
        var levels = Security.Attributes(code, method.Attributes, type).ToList();
        if (Unauthenticated(code, type, method) is { } rejected)
        {
            levels.Add(new Authorization("RpcException", rejected, [], [], []));
        }

        levels.AddRange(Security.OfType(code, type));
        levels.AddRange(Mapped(code, type));
        if (AppAuthorization.Of(code).Fallback is { } fallback)
        {
            levels.Add(fallback);
        }

        return Security.Read(context, levels, type, method.At);
    }

    /// <summary>
    /// Where the method, or a method of its own class it calls, throws an <c>RpcException</c> whose status is
    /// <c>StatusCode.Unauthenticated</c>: the throw, or the call into the method that throws it.
    /// </summary>
    private static Span? Unauthenticated(CodeGraph code, TypeNode type, MemberNode method)
    {
        if (Rejects(method) is { } own)
        {
            return own;
        }

        foreach (var (call, _) in code.CallsFrom(type, method))
        {
            if (call.Target is { } target && target.Type == type && target.Member != method && Rejects(target.Member) is not null)
            {
                return call.At;
            }
        }

        return null;

        static Span? Rejects(MemberNode member) =>
            member.Creations.FirstOrDefault(x => x.Type.Name == "RpcException" && x.Arguments.Any(Unauthenticated))?.At;

        static bool Unauthenticated(ValueNode value) =>
            value.Text.EndsWith("StatusCode.Unauthenticated", StringComparison.Ordinal) || value.Creations.Any(x => x.Arguments.Any(Unauthenticated));
    }

    /// <summary><c>RequireAuthorization(...)</c> and <c>AllowAnonymous()</c> chained on the class's <c>MapGrpcService&lt;T&gt;()</c>.</summary>
    private static IEnumerable<Authorization> Mapped(CodeGraph code, TypeNode type)
    {
        foreach (var (file, tree) in CSharpSyntax.Of(code)?.Trees ?? [])
        {
            foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (call.Expression is not MemberAccessExpressionSyntax { Name.Identifier.Text: "RequireAuthorization" or "AllowAnonymous" } access || !MapsService(access.Expression, type))
                {
                    continue;
                }

                yield return access.Name.Identifier.Text == "AllowAnonymous"
                    ? new Authorization("AllowAnonymous", CSharpSyntax.SpanOf(call, file), [], [], [])
                    : MinimalApiReader.Authorize(call, access, file);
            }
        }
    }

    /// <summary>The expression is <c>MapGrpcService&lt;T&gt;()</c> of the class, by its name, or a chain on one.</summary>
    private static bool MapsService(ExpressionSyntax expression, TypeNode type)
    {
        for (var current = expression; current is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }; current = access.Expression)
        {
            if (access.Name is GenericNameSyntax { Identifier.Text: "MapGrpcService", TypeArgumentList.Arguments: [var mapped] }
                && mapped.ToString().Split('.')[^1] == type.Name)
            {
                return true;
            }
        }

        return false;
    }
}
