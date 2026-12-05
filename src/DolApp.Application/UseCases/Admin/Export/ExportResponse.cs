namespace DolApp.Application.UseCases.Admin.Export;

/// Zip dosyasının baytları ve indirme adı (dolapp_export_yyyyMMdd_HHmm.zip, UTC).

public record ExportResponse(byte[] Content, string FileName);