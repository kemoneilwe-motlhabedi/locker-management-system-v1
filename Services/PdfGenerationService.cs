using iText.Html2pdf;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Geom;

namespace AmandlaLockerSystem.Services
{
    public class PdfGenerationService
    {
        private readonly IWebHostEnvironment _env;

        public PdfGenerationService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public byte[] GenerateReportPdf(string reportTitle, string htmlContent)
        {
            using var stream = new MemoryStream();
            using var writer = new PdfWriter(stream);
            using var pdf = new PdfDocument(writer);

            // Set page size to A4
            pdf.SetDefaultPageSize(PageSize.A4);

            using var document = new Document(pdf);
            document.SetMargins(40, 40, 40, 40);

            try
            {
                // Add title manually for better control
                var titleFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
                var titleParagraph = new Paragraph(reportTitle)
                    .SetFont(titleFont)
                    .SetFontSize(16)
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetMarginBottom(20);
                document.Add(titleParagraph);

                // Add generation date
                var dateFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
                var dateParagraph = new Paragraph($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}")
                    .SetFont(dateFont)
                    .SetFontSize(10)
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetMarginBottom(20);
                document.Add(dateParagraph);

                // Convert HTML content to PDF
                var converterProperties = new ConverterProperties();
                converterProperties.SetBaseUri(_env.WebRootPath);

                // Clean up HTML content to ensure it's valid
                var cleanHtmlContent = CleanHtmlContent(htmlContent);

                // Convert HTML to PDF elements and add to document
                var htmlElements = HtmlConverter.ConvertToElements(cleanHtmlContent, converterProperties);
                foreach (var element in htmlElements)
                {
                    document.Add((IBlockElement)element);
                }

                document.Close();
                return stream.ToArray();
            }
            catch (Exception ex)
            {
                document.Close();
                // Fallback: Create a simple PDF with error message
                return CreateSimplePdf(reportTitle, $"Error generating PDF: {ex.Message}");
            }
        }

        private string CleanHtmlContent(string htmlContent)
        {
            if (string.IsNullOrEmpty(htmlContent))
                return "<p>No content available</p>";

            // Basic HTML cleanup
            var cleanHtml = htmlContent
                .Replace("class=\"", "style=\"") // Convert classes to inline styles for better PDF rendering
                .Replace("table table-sm table-striped", "border: 1px solid #ccc; width: 100%;")
                .Replace("table table-sm table-borderless", "width: 100%;")
                .Replace("alert alert-", "background-color: ")
                .Replace("alert-danger", "background-color: #f8d7da; color: #721c24; padding: 10px;")
                .Replace("alert-info", "background-color: #d1ecf1; color: #0c5460; padding: 10px;")
                .Replace("alert-success", "background-color: #d4edda; color: #155724; padding: 10px;")
                .Replace("badge bg-", "background-color: ")
                .Replace("badge bg-primary", "background-color: #007bff; color: white; padding: 5px; border-radius: 3px;")
                .Replace("badge bg-success", "background-color: #28a745; color: white; padding: 5px; border-radius: 3px;")
                .Replace("badge bg-warning", "background-color: #ffc107; color: black; padding: 5px; border-radius: 3px;")
                .Replace("badge bg-info", "background-color: #17a2b8; color: white; padding: 5px; border-radius: 3px;")
                .Replace("text-success", "color: #28a745;")
                .Replace("text-info", "color: #17a2b8;")
                .Replace("text-warning", "color: #ffc107;")
                .Replace("text-danger", "color: #dc3545;")
                .Replace("text-muted", "color: #6c757d;");

            // Ensure proper HTML structure
            if (!cleanHtml.Contains("<html>"))
            {
                cleanHtml = $@"
                    <html>
                    <head>
                        <style>
                            body {{ font-family: Arial, sans-serif; font-size: 12px; }}
                            table {{ border-collapse: collapse; width: 100%; margin-bottom: 15px; }}
                            th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
                            th {{ background-color: #f2f2f2; font-weight: bold; }}
                            .progress {{ background-color: #e9ecef; border-radius: 0.25rem; height: 20px; }}
                            .progress-bar {{ background-color: #007bff; height: 100%; text-align: center; line-height: 20px; color: white; }}
                        </style>
                    </head>
                    <body>
                        {cleanHtml}
                    </body>
                    </html>";
            }

            return cleanHtml;
        }

        private byte[] CreateSimplePdf(string title, string content)
        {
            using var stream = new MemoryStream();
            using var writer = new PdfWriter(stream);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);

            document.SetMargins(40, 40, 40, 40);

            var titleFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
            var contentFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            document.Add(new Paragraph(title)
                .SetFont(titleFont)
                .SetFontSize(16)
                .SetTextAlignment(TextAlignment.CENTER));

            document.Add(new Paragraph($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}")
                .SetFont(contentFont)
                .SetFontSize(10)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginBottom(20));

            document.Add(new Paragraph(content)
                .SetFont(contentFont)
                .SetFontSize(12));

            document.Close();
            return stream.ToArray();
        }
    }
}