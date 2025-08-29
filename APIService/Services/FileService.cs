using System.Drawing;
using System.Text;
using Azure.Storage.Blobs;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

public class FileService
{
    private readonly string _connectionString;
    private readonly string _containerName;
    private readonly ILogger<FileService> _logger;

    public FileService(IConfiguration configuration, ILogger<FileService> logger)
    {
        _connectionString = configuration["AzureBlobStorage:ConnectionString"];
        _containerName = configuration["AzureBlobStorage:ContainerName"];
        _logger = logger;
    }

    public async Task<string> ReadQrCodeAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return "";

        try
        {
            using var stream = file.OpenReadStream();
            using var bitmap = new Bitmap(stream);

            var luminanceSource = new BitmapLuminanceSource(bitmap);
            var binarizer = new HybridBinarizer(luminanceSource);
            var binaryBitmap = new BinaryBitmap(binarizer);

            var reader = new MultiFormatReader();
            var result = reader.decode(binaryBitmap);

            _logger.LogInformation("QR Code read successfully: {Text}", result?.Text ?? "No text found");
            return result?.Text ?? "";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading QR code: {Message}", ex.Message);
            return "";
        }
    }

    public async Task<string> UploadImageAsync(IFormFile file)
    {
        try
        {
            var blobContainerClient = new BlobContainerClient(_connectionString, _containerName);
            await blobContainerClient.CreateIfNotExistsAsync();

            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var blobClient = blobContainerClient.GetBlobClient(fileName);

            using (var stream = file.OpenReadStream())
            {
                await blobClient.UploadAsync(stream);
            }

            _logger.LogInformation("File uploaded successfully: {FileName}", fileName);
            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi upload file: {Message}", ex.Message);
            if (ex.InnerException != null)
                _logger.LogError("Inner exception: {InnerMessage}", ex.InnerException.Message);

            throw;
        }
    }

    public async Task<string> UploadFileAsync(IFormFile file)
    {
        try
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx", ".pptx", ".txt" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                throw new InvalidOperationException("Định dạng file không được hỗ trợ: " + extension);

            var blobContainerClient = new BlobContainerClient(_connectionString, _containerName);
            await blobContainerClient.CreateIfNotExistsAsync();

            var fileName = Guid.NewGuid() + extension;
            var blobClient = blobContainerClient.GetBlobClient(fileName);

            using (var stream = file.OpenReadStream())
            {
                await blobClient.UploadAsync(stream);
            }

            _logger.LogInformation("File uploaded successfully: {FileName}", fileName);
            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi upload file: {Message}", ex.Message);
            if (ex.InnerException != null)
                _logger.LogError("Inner exception: {InnerMessage}", ex.InnerException.Message);

            throw;
        }
    }


    public async Task<string> GetFileContentAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrEmpty(filePath))
                return "";

            // Nếu filePath là URL đầy đủ, extract tên file
            var fileName = Path.GetFileName(new Uri(filePath).AbsolutePath);

            var blobContainerClient = new BlobContainerClient(_connectionString, _containerName);
            var blobClient = blobContainerClient.GetBlobClient(fileName);

            if (!await blobClient.ExistsAsync())
            {
                _logger.LogWarning("File không tồn tại: {FileName}", fileName);
                return "";
            }

            // Download và đọc nội dung file
            using var stream = new MemoryStream();
            await blobClient.DownloadToAsync(stream);
            stream.Position = 0;

            // Xác định loại file và xử lý tương ứng
            var fileExtension = Path.GetExtension(fileName).ToLower();

            switch (fileExtension)
            {
                case ".txt":
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        return await reader.ReadToEndAsync();
                    }

                case ".pdf":
                    return await ExtractTextFromPdf(stream);

                case ".docx":
                    return await ExtractTextFromDocx(stream);

                case ".doc":
                    return await ExtractTextFromDoc(stream);

                default:
                    _logger.LogWarning("Loại file không được hỗ trợ: {Extension}", fileExtension);
                    return "Loại file này không được hỗ trợ để xem trực tiếp.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đọc nội dung file: {FilePath}", filePath);
            return "";
        }
    }

    // 3. Methods để extract text từ các loại file khác nhau

    private async Task<string> ExtractTextFromPdf(Stream stream)
    {
        try
        {
            // Sử dụng thư viện iTextSharp hoặc PdfSharp
            // Cài đặt NuGet: iTextSharp hoặc itext7
            using var reader = new PdfReader(stream);
            using var pdfDoc = new PdfDocument(reader);

            var text = new StringBuilder();
            for (var i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
            {
                var page = pdfDoc.GetPage(i);
                var pageText = PdfTextExtractor.GetTextFromPage(page);
                text.AppendLine(pageText);
            }

            return text.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi extract text từ PDF");
            return "Không thể đọc nội dung file PDF.";
        }
    }

    private async Task<string> ExtractTextFromDocx(Stream stream)
    {
        try
        {
            // Sử dụng thư viện DocumentFormat.OpenXml
            // Cài đặt NuGet: DocumentFormat.OpenXml
            using var document = WordprocessingDocument.Open(stream, false);
            var body = document.MainDocumentPart.Document.Body;

            var text = new StringBuilder();
            foreach (var paragraph in body.Elements<Paragraph>()) text.AppendLine(paragraph.InnerText);

            return text.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi extract text từ DOCX");
            return "Không thể đọc nội dung file DOCX.";
        }
    }

    private async Task<string> ExtractTextFromDoc(Stream stream)
    {
        try
        {
            // Sử dụng thư viện Aspose.Words hoặc có thể convert sang DOCX trước
            // Đây là implementation đơn giản, có thể cần thư viện chuyên dụng
            return "File DOC cần được convert sang DOCX để xem nội dung.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi extract text từ DOC");
            return "Không thể đọc nội dung file DOC.";
        }
    }
}