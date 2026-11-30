using System.IO;
using System.Text;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;

namespace MdViewer;

/// <summary>Markdown 텍스트를 HTML 조각으로 변환한다.</summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        // 한글 제목도 GitHub 와 같은 앵커 ID(예: "#두-번째-제목")를 갖도록 먼저 등록한다.
        // (UseAdvancedExtensions 의 기본 설정은 ASCII 문자만 남겨 "section-1" 같은 ID 가 된다.)
        .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
        .UseAdvancedExtensions()   // 표, 작업 목록, 각주, 알림 블록, 자동 링크 등
        .UseEmojiAndSmiley()
        .UseYamlFrontMatter()      // 앞머리 YAML은 화면에 표시하지 않는다
        .Build();

    public static string ToHtml(string markdown) => Markdown.ToHtml(markdown, Pipeline);

    /// <summary>BOM을 감지하고, 없으면 UTF-8로 시도한 뒤 실패하면 시스템 기본 코드 페이지(예: CP949)로 읽는다.</summary>
    public static string ReadText(string path)
    {
        byte[] bytes = ReadAllBytesShared(path);

        if (HasPrefix(bytes, 0xEF, 0xBB, 0xBF)) return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
        if (HasPrefix(bytes, 0xFF, 0xFE)) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (HasPrefix(bytes, 0xFE, 0xFF)) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage).GetString(bytes);
        }
    }

    private static byte[] ReadAllBytesShared(string path)
    {
        // 편집기가 파일을 열고 있는 동안에도 읽을 수 있도록 공유 모드로 연다.
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var ms = new MemoryStream();
        fs.CopyTo(ms);
        return ms.ToArray();
    }

    private static bool HasPrefix(byte[] bytes, params byte[] prefix)
    {
        if (bytes.Length < prefix.Length) return false;
        for (int i = 0; i < prefix.Length; i++)
            if (bytes[i] != prefix[i]) return false;
        return true;
    }
}
