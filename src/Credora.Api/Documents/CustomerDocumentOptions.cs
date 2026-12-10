namespace Credora.Api.Documents;

public sealed class CustomerDocumentOptions
{
    public const long MaximumFileSizeBytes = 3 * 1024 * 1024;
    public LocalDocumentStorageOptions Local { get; set; } = new();
    public ClamAvScannerOptions ClamAv { get; set; } = new();
}

public sealed class LocalDocumentStorageOptions
{
    public string RootPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Credora",
        "customer-documents");
}

public sealed class ClamAvScannerOptions
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 3310;
    public int TimeoutSeconds { get; set; } = 15;
}
