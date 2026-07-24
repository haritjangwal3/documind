using DocuMind.Application.Common.Interfaces;

namespace DocuMind.Infrastructure.Common;

public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
