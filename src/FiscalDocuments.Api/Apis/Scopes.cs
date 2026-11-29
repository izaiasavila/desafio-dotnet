using Microsoft.AspNetCore.Authorization;

namespace FiscalDocuments.Api.Apis;

// Cada escopo do token vira uma política com o mesmo nome (ADR 11)
public static class Scopes
{
    public const string Read = "documents:read";
    public const string Write = "documents:write";
    public const string Delete = "documents:delete";

    // Alguns provedores mandam os escopos numa claim só, separados por espaço; o dotnet user-jwts manda uma claim por escopo
    public static AuthorizationPolicyBuilder RequireScope(this AuthorizationPolicyBuilder policy, string scope) =>
        policy.RequireAssertion(context => context.User.FindAll("scope").Any(claim => claim.Value.Split(' ').Contains(scope)));
}
