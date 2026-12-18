using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using TimeCapsule.Data;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Media;

namespace TimeCapsule.Tests;

public sealed class ImageProcessingTests
{
    [Theory]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    public async Task Uploads_JpgOrPng_AsWebP(SKEncodedImageFormat format)
    {
        await using var db = CreateDb();
        var service = new ImageService(db, NullLogger<ImageService>.Instance);
        var source = CreateImage(format, 32, 24);
        await using var stream = new MemoryStream(source);
        var file = new FormFile(stream, 0, source.Length, "file", "image"
            + (format == SKEncodedImageFormat.Png ? ".png" : ".jpg"));

        var ownerId = Guid.NewGuid();
        var result = await service.UploadAsync(
            ownerId,
            file,
            ImageAssetKind.ProfilePhoto);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Asset);
        Assert.Equal("image/webp", result.Asset!.MimeType);
        Assert.Equal("webp", result.Asset.Extension);
        Assert.Equal(32, result.Asset.Width);
        Assert.Equal(24, result.Asset.Height);
        Assert.True(result.Asset.Content.Length > 0);
    }

    [Fact]
    public async Task Rejects_InvalidImage()
    {
        await using var db = CreateDb();
        var service = new ImageService(db, NullLogger<ImageService>.Instance);
        var source = new byte[] { 1, 2, 3, 4 };
        await using var stream = new MemoryStream(source);
        var file = new FormFile(stream, 0, source.Length, "file", "fake.png");

        var result = await service.UploadAsync(
            Guid.NewGuid(),
            file,
            ImageAssetKind.ProfileCover);

        Assert.False(result.Succeeded);
        Assert.Contains("imagen", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rejects_ExcessiveDimensions()
    {
        await using var db = CreateDb();
        var service = new ImageService(db, NullLogger<ImageService>.Instance);
        var source = CreateImage(SKEncodedImageFormat.Png, 4097, 1);
        await using var stream = new MemoryStream(source);
        var file = new FormFile(stream, 0, source.Length, "file", "large.png");

        var result = await service.UploadAsync(
            Guid.NewGuid(),
            file,
            ImageAssetKind.MemoryBookCover);

        Assert.False(result.Succeeded);
        Assert.Contains("4096", result.ErrorMessage);
    }

    [Fact]
    public async Task Rejects_FileOver10MB()
    {
        await using var db = CreateDb();
        var service = new ImageService(db, NullLogger<ImageService>.Instance);
        await using var stream = new MemoryStream(new byte[10 * 1024 * 1024 + 1]);
        var file = new FormFile(stream, 0, stream.Length, "file", "large.jpg");

        var result = await service.UploadAsync(
            Guid.NewGuid(),
            file,
            ImageAssetKind.ProfilePhoto);

        Assert.False(result.Succeeded);
        Assert.Contains("10 MB", result.ErrorMessage);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static byte[] CreateImage(
        SKEncodedImageFormat format,
        int width,
        int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.LightGoldenrodYellow);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }
}
