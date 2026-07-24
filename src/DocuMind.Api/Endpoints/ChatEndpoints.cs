using DocuMind.Api.Contracts;
using DocuMind.Application.Chat.Commands;
using MediatR;

namespace DocuMind.Api.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/chat/ask", async (Guid workspaceId, AskQuestionRequest request, ISender sender, CancellationToken ct) =>
            {
                var answer = await sender.Send(
                    new AskQuestionCommand(workspaceId, request.DocumentId, request.Question), ct);
                return Results.Ok(answer);
            })
            .WithName("AskQuestion")
            .WithTags("Chat");

        return app;
    }
}
