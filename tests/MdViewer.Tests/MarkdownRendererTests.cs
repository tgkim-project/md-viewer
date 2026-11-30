using System.IO;
using System.Text;
using MdViewer;

namespace MdViewer.Tests;

public class MarkdownRendererTests
{
    [Theory]
    [InlineData("## 두 번째 제목", "두-번째-제목")]
    [InlineData("## 알림 블록", "알림-블록")]
    [InlineData("## Hello World", "hello-world")]
    public void 한글_제목도_GitHub_방식의_앵커_ID를_만든다(string markdown, string expectedId)
    {
        string html = MarkdownRenderer.ToHtml(markdown);
        Assert.Contains($"id=\"{expectedId}\"", html);
    }

    [Fact]
    public void 표를_렌더링한다()
    {
        string html = MarkdownRenderer.ToHtml("| a | b |\n|---|:-:|\n| 1 | 2 |");
        Assert.Contains("<table>", html);
        Assert.Contains("<td style=\"text-align: center;\">2</td>", html);
    }

    [Fact]
    public void 작업_목록을_체크박스로_렌더링한다()
    {
        string html = MarkdownRenderer.ToHtml("- [x] 완료\n- [ ] 남음");
        Assert.Contains("task-list-item", html);
        Assert.Contains("checked=\"checked\"", html);
    }

    [Fact]
    public void 알림_블록을_렌더링한다()
    {
        string html = MarkdownRenderer.ToHtml("> [!WARNING]\n> 주의");
        Assert.Contains("markdown-alert-warning", html);
    }

    [Fact]
    public void YAML_앞머리는_표시하지_않는다()
    {
        string html = MarkdownRenderer.ToHtml("---\ntitle: 비밀\n---\n\n# 본문");
        Assert.DoesNotContain("비밀", html);
        Assert.Contains("본문", html);
    }

    [Fact]
    public void 코드_블록에_언어_클래스를_붙인다()
    {
        string html = MarkdownRenderer.ToHtml("```csharp\nvar a = 1;\n```");
        Assert.Contains("class=\"language-csharp\"", html);
    }

    [Theory]
    [InlineData("utf8-bom")]
    [InlineData("utf8")]
    [InlineData("utf16le")]
    [InlineData("cp949")]
    public void 파일_인코딩을_감지해서_읽는다(string kind)
    {
        const string text = "# 한글 제목\n본문입니다.";
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        byte[] bytes = kind switch
        {
            "utf8-bom" => new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray(),
            "utf8" => Encoding.UTF8.GetBytes(text),
            "utf16le" => Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(text)).ToArray(),
            "cp949" => Encoding.GetEncoding(949).GetBytes(text),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        string path = Path.Combine(Path.GetTempPath(), $"mdviewer-test-{Guid.NewGuid():N}.md");
        try
        {
            File.WriteAllBytes(path, bytes);
            // CP949 는 시스템 기본 코드 페이지가 949(한국어 Windows)일 때만 복원된다.
            if (kind == "cp949" && System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage != 949)
                return;
            Assert.Equal(text, MarkdownRenderer.ReadText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

public class MimeTypesTests
{
    [Theory]
    [InlineData("a.svg", "image/svg+xml")]
    [InlineData("A.PNG", "image/png")]
    [InlineData("photo.jpeg", "image/jpeg")]
    [InlineData("unknown.xyz", "application/octet-stream")]
    public void 확장자로_MIME_형식을_정한다(string path, string expected)
    {
        Assert.Equal(expected, MimeTypes.FromPath(path));
    }
}
