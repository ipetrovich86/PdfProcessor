using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace PdfProcessor.Worker.Services;

public class PdfTextExtractor
{
    public string Extract(string filePath)
    {
        using var document = PdfDocument.Open(filePath);

        var pages = document.GetPages()
            .Select(page => ContentOrderTextExtractor.GetText(page));

        return string.Join(Environment.NewLine, pages).Trim();
    }
}
