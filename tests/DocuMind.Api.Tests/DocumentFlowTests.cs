using System.Net;
using System.Net.Http.Json;
using DocuMind.Api.Contracts;
using DocuMind.Application.Common.Models;
using Shouldly;
using Xunit;

namespace DocuMind.Api.Tests;

/// <summary>
/// End-to-end smoke test of the vertical slice this skeleton proves out: upload a document ->
/// background ingestion (parse -> chunk -> embed) takes it from Queued to Ready -> ask a question
/// -> get an answer with citations pointing back at the uploaded document. Runs against the real
/// Program.cs pipeline via DocuMindApiFactory (InMemory DB + fake chat completion service).
/// </summary>
public class DocumentFlowTests(DocuMindApiFactory factory) : IClassFixture<DocuMindApiFactory>
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetWorkspace_ReturnsSeededDefaultWorkspace()
    {
        var client = factory.CreateClient();

        var workspace = await client.GetFromJsonAsync<WorkspaceResponse>("/api/workspace");

        workspace.ShouldNotBeNull();
        workspace!.Name.ShouldBe("Default Workspace");
    }

    [Fact]
    public async Task GetDocuments_IncludesTheSeededSampleDocument_AlreadyReady()
    {
        var client = factory.CreateClient();
        var workspace = await client.GetFromJsonAsync<WorkspaceResponse>("/api/workspace");

        var documents = await client.GetFromJsonAsync<List<DocumentDto>>($"/api/documents?workspaceId={workspace!.Id}");

        documents.ShouldNotBeNull();
        documents.ShouldContain(d => d.FileName == "employee-handbook-sample.txt" && d.Status == "Ready");
    }

    [Fact]
    public async Task UploadDocument_ProcessesInBackground_UntilReady()
    {
        var client = factory.CreateClient();
        var workspace = await client.GetFromJsonAsync<WorkspaceResponse>("/api/workspace");

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent("This is a short test document about return policies."u8.ToArray());
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "file", "returns.txt");

        var uploadResponse = await client.PostAsync($"/api/documents?workspaceId={workspace!.Id}", form);
        uploadResponse.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<DocumentDto>();
        uploaded.ShouldNotBeNull();
        uploaded!.Status.ShouldBe("Queued");

        var finalStatus = await PollUntilTerminalStatus(client, workspace.Id, uploaded.Id);

        finalStatus.ShouldBe("Ready");
    }

    [Fact]
    public async Task AskQuestion_ReturnsAnswerWithCitations_GroundedInAnUploadedDocument()
    {
        var client = factory.CreateClient();
        var workspace = await client.GetFromJsonAsync<WorkspaceResponse>("/api/workspace");

        var answer = await client.PostAsJsonAsync(
            $"/api/chat/ask?workspaceId={workspace!.Id}",
            new AskQuestionRequest(null, "How many PTO days do employees get?"));

        answer.StatusCode.ShouldBe(HttpStatusCode.OK);

        var result = await answer.Content.ReadFromJsonAsync<ChatAnswerDto>();
        result.ShouldNotBeNull();
        result!.Answer.ShouldNotBeNullOrWhiteSpace();
        result.Citations.ShouldNotBeEmpty();
        result.Citations.ShouldContain(c => c.DocumentName == "employee-handbook-sample.txt");
    }

    [Fact]
    public async Task AskQuestion_ScopesToASingleDocument_WhenDocumentIdProvided()
    {
        var client = factory.CreateClient();
        var workspace = await client.GetFromJsonAsync<WorkspaceResponse>("/api/workspace");
        var documents = await client.GetFromJsonAsync<List<DocumentDto>>($"/api/documents?workspaceId={workspace!.Id}");
        var sampleDoc = documents!.Single(d => d.FileName == "employee-handbook-sample.txt");

        var answer = await client.PostAsJsonAsync(
            $"/api/chat/ask?workspaceId={workspace.Id}",
            new AskQuestionRequest(sampleDoc.Id, "What is the remote work policy?"));

        var result = await answer.Content.ReadFromJsonAsync<ChatAnswerDto>();
        result!.Citations.ShouldAllBe(c => c.DocumentId == sampleDoc.Id);
    }

    private static async Task<string> PollUntilTerminalStatus(HttpClient client, Guid workspaceId, Guid documentId)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var document = await client.GetFromJsonAsync<DocumentDto>($"/api/documents/{documentId}?workspaceId={workspaceId}");
            if (document is { Status: "Ready" or "Failed" })
            {
                return document.Status;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"Document {documentId} did not reach a terminal status in time.");
    }

    private sealed record WorkspaceResponse(Guid Id, string Name);
}
