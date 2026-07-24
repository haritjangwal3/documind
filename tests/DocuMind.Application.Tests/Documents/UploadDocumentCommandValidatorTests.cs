using DocuMind.Application.Documents.Commands;
using FluentValidation.TestHelper;
using Xunit;

namespace DocuMind.Application.Tests.Documents;

public class UploadDocumentCommandValidatorTests
{
    private readonly UploadDocumentCommandValidator _validator = new();

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("README.md")]
    [InlineData("report.docx")]
    public void Passes_ForSupportedExtensions(string fileName)
    {
        var command = new UploadDocumentCommand(Guid.NewGuid(), fileName, "text/plain", [1, 2, 3]);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(c => c.FileName);
    }

    [Theory]
    [InlineData("spreadsheet.xlsx")]
    [InlineData("scan.pdf")]
    [InlineData("archive.zip")]
    public void Fails_ForUnsupportedExtensions(string fileName)
    {
        var command = new UploadDocumentCommand(Guid.NewGuid(), fileName, "application/octet-stream", [1, 2, 3]);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.FileName);
    }

    [Fact]
    public void Fails_ForEmptyContent()
    {
        var command = new UploadDocumentCommand(Guid.NewGuid(), "notes.txt", "text/plain", []);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Content);
    }

    [Fact]
    public void Fails_WhenContentExceedsSizeLimit()
    {
        var command = new UploadDocumentCommand(Guid.NewGuid(), "notes.txt", "text/plain", new byte[11 * 1024 * 1024]);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Content);
    }
}
