using DocuMind.Application.Documents.Commands;
using DocuMind.Application.Documents.Queries;
using MediatR;

namespace DocuMind.Api.Endpoints;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents").WithTags("Documents");

        group.MapPost("/", async (HttpRequest request, Guid workspaceId, ISender sender, CancellationToken ct) =>
            {
                if (!request.HasFormContentType)
                {
                    return Results.BadRequest(new { message = "Expected multipart/form-data." });
                }

                var form = await request.ReadFormAsync(ct);
                var file = form.Files.GetFile("file");
                if (file is null)
                {
                    return Results.BadRequest(new { message = "No file provided under the 'file' form field." });
                }

                using var stream = new MemoryStream();
                await file.CopyToAsync(stream, ct);

                var command = new UploadDocumentCommand(workspaceId, file.FileName, file.ContentType, stream.ToArray());
                var result = await sender.Send(command, ct);

                return Results.Accepted($"/api/documents/{result.Id}", result);
            })
            .WithName("UploadDocument");

        group.MapGet("/", async (Guid workspaceId, ISender sender, CancellationToken ct) =>
            {
                var documents = await sender.Send(new GetDocumentsQuery(workspaceId), ct);
                return Results.Ok(documents);
            })
            .WithName("GetDocuments");

        group.MapGet("/{documentId:guid}", async (Guid workspaceId, Guid documentId, ISender sender, CancellationToken ct) =>
            {
                var document = await sender.Send(new GetDocumentQuery(workspaceId, documentId), ct);
                return document is null ? Results.NotFound() : Results.Ok(document);
            })
            .WithName("GetDocument");

        return app;
    }
}
