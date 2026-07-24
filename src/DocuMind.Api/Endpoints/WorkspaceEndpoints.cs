using DocuMind.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DocuMind.Api.Endpoints;

public static class WorkspaceEndpoints
{
    public static IEndpointRouteBuilder MapWorkspaceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspace", async (IApplicationDbContext db, CancellationToken ct) =>
            {
                var workspace = await db.Workspaces
                    .Select(w => new { w.Id, w.Name })
                    .FirstOrDefaultAsync(ct);

                return workspace is null ? Results.NotFound() : Results.Ok(workspace);
            })
            .WithName("GetWorkspace")
            .WithTags("Workspace");

        return app;
    }
}
