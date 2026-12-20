using NewsModule.Application.Abstractions;
using NewsModule.Infrastructure.Security;
using NewsModule.Infrastructure.Storage;
using SkiaSharp;

namespace NewsModule.Tests;

public class HtmlContentSanitizerTests
{
    private readonly HtmlContentSanitizer _sanitizer = new();

    [Test]
    public void KeepsBasicFormatting()
    {
        var html = "<p><strong>Жирний</strong> та <em>курсив</em></p><ul><li>один</li></ul><a href=\"https://example.com\">link</a>";

        var result = _sanitizer.Sanitize(html);

        Assert.That(result, Does.Contain("<strong>Жирний</strong>"));
        Assert.That(result, Does.Contain("<em>курсив</em>"));
        Assert.That(result, Does.Contain("<li>один</li>"));
        Assert.That(result, Does.Contain("href=\"https://example.com\""));
    }

    [TestCase("<script>alert(1)</script><p>ok</p>", "<script")]
    [TestCase("<img src=x onerror=alert(1)>", "onerror")]
    [TestCase("<p onmouseover=\"x()\">text</p>", "onmouseover")]
    [TestCase("<a href=\"javascript:alert(1)\">x</a>", "javascript:")]
    [TestCase("<iframe src=\"https://evil.example\"></iframe>", "<iframe")]
    [TestCase("<p style=\"background:url(javascript:x)\">t</p>", "style")]
    public void RemovesDangerousMarkup(string html, string forbidden)
    {
        Assert.That(_sanitizer.Sanitize(html), Does.Not.Contain(forbidden));
    }

    [Test]
    public void AddsNoopenerToLinks()
    {
        var result = _sanitizer.Sanitize("<a href=\"https://example.com\">x</a>");

        Assert.That(result, Does.Contain("noopener"));
    }

    [Test]
    public void EmptyInput_ReturnsEmptyString()
    {
        Assert.That(_sanitizer.Sanitize("   "), Is.EqualTo(string.Empty));
    }
}

public class ImageSignatureTests
{
    [Test]
    public void DetectsJpeg() =>
        Assert.That(ImageSignature.Detect(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00 }), Is.EqualTo("jpeg"));

    [Test]
    public void DetectsPng() =>
        Assert.That(ImageSignature.Detect(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 }), Is.EqualTo("png"));

    [Test]
    public void DetectsWebp()
    {
        var data = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();
        Assert.That(ImageSignature.Detect(data), Is.EqualTo("webp"));
    }

    [Test]
    public void RejectsGifAndText()
    {
        Assert.That(ImageSignature.Detect("GIF89a......"u8), Is.Null);
        Assert.That(ImageSignature.Detect("<?php echo 1; ?>"u8), Is.Null);
        Assert.That(ImageSignature.Detect(ReadOnlySpan<byte>.Empty), Is.Null);
    }
}

public class LocalImageStorageTests
{
    private string _dir = null!;
    private LocalImageStorage _storage = null!;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "news-tests-" + Guid.NewGuid().ToString("N"));
        _storage = new LocalImageStorage(new StorageOptions { UploadsPath = _dir });
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private static MemoryStream CreatePng(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return new MemoryStream(data.ToArray());
    }

    [Test]
    public async Task ValidPng_IsStoredAsRandomWebpFile()
    {
        using var ms = CreatePng(40, 20);

        var name = await _storage.SaveCoverAsync(ms, ms.Length);

        Assert.That(name, Does.EndWith(".webp"));
        Assert.That(name, Does.Not.Contain("png"));
        Assert.That(File.Exists(Path.Combine(_dir, name)), Is.True);
    }

    [Test]
    public async Task WideImage_IsResizedToMaxWidth()
    {
        using var ms = CreatePng(3200, 100);

        var name = await _storage.SaveCoverAsync(ms, ms.Length);

        using var codec = SKCodec.Create(Path.Combine(_dir, name));
        Assert.That(codec, Is.Not.Null);
        Assert.That(codec!.Info.Width, Is.EqualTo(1600));
    }

    [Test]
    public void TextFilePretendingToBeImage_IsRejectedBySignature()
    {
        var bytes = "<script>alert(1)</script>"u8.ToArray();
        using var ms = new MemoryStream(bytes);

        Assert.ThrowsAsync<ImageValidationException>(() => _storage.SaveCoverAsync(ms, ms.Length));
        Assert.That(Directory.Exists(_dir) ? Directory.GetFiles(_dir) : Array.Empty<string>(), Is.Empty);
    }

    [Test]
    public void ValidSignatureButCorruptBody_IsRejected()
    {
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5 };
        using var ms = new MemoryStream(bytes);

        Assert.ThrowsAsync<ImageValidationException>(() => _storage.SaveCoverAsync(ms, ms.Length));
    }

    [Test]
    public void FileOverFiveMegabytes_IsRejected()
    {
        using var ms = new MemoryStream(new byte[5 * 1024 * 1024 + 1]);

        Assert.ThrowsAsync<ImageValidationException>(() => _storage.SaveCoverAsync(ms, ms.Length));
    }

    [Test]
    public void EmptyFile_IsRejected()
    {
        using var ms = new MemoryStream();

        Assert.ThrowsAsync<ImageValidationException>(() => _storage.SaveCoverAsync(ms, 0));
    }

    [Test]
    public async Task Delete_WithPathTraversal_DoesNotTouchFilesOutsideUploads()
    {
        Directory.CreateDirectory(_dir);
        var outside = Path.Combine(Path.GetDirectoryName(_dir)!, "outside-" + Guid.NewGuid().ToString("N") + ".txt");
        await File.WriteAllTextAsync(outside, "keep me");
        try
        {
            await _storage.DeleteAsync("../" + Path.GetFileName(outside));

            Assert.That(File.Exists(outside), Is.True);
        }
        finally
        {
            File.Delete(outside);
        }
    }
}
