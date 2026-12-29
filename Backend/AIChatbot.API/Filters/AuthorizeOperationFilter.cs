using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AIChatbot.API.Filters;

public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var method = context.MethodInfo;
        var controller = method.DeclaringType;

        var allowsAnonymous =
            method.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) ||
            (controller?.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) ?? false);

        if (allowsAnonymous)
            return;

        var requiresAuthorization =
            method.IsDefined(typeof(AuthorizeAttribute), inherit: true) ||
            (controller?.IsDefined(typeof(AuthorizeAttribute), inherit: true) ?? false);

        if (!requiresAuthorization)
            return;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });
    }
}
