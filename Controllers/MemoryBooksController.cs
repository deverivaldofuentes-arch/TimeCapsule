using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Journal;
using TimeCapsule.Services.Journal;
using TimeCapsule.Services.Media;

namespace TimeCapsule.Controllers;

[Authorize]
public sealed class MemoryBooksController : Controller
{
    private readonly IMemoryBookService _bookService;
    private readonly IImageService _imageService;

    public MemoryBooksController(
        IMemoryBookService bookService,
        IImageService imageService)
    {
        _bookService = bookService;
        _imageService = imageService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var books = await _bookService.GetIndexAsync(userId, cancellationToken);
        return View(books);
    }

    [HttpGet]
    public IActionResult Create() =>
        View(new MemoryBookFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _bookService.CreateAsync(userId, model, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No fue posible crear el libro.");
            return View(model);
        }

        TempData["ToastSuccess"] = "Libro de recuerdos creado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var model = await _bookService.GetForEditAsync(id, userId, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _bookService.UpdateAsync(id, userId, model, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No fue posible actualizar el libro.");
            return View(model);
        }

        TempData["ToastSuccess"] = "Libro actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadCover(
        int id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (file is null)
        {
            TempData["ToastError"] = "Selecciona una imagen JPG, JPEG o PNG.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        var image = await _imageService.UploadAsync(
            userId,
            file,
            ImageAssetKind.MemoryBookCover,
            cancellationToken);
        if (!image.Succeeded)
        {
            TempData["ToastError"] = image.ErrorMessage;
            return RedirectToAction(nameof(Edit), new { id });
        }

        var result = await _bookService.SetCoverAsync(
            id,
            userId,
            image.Asset!.Id,
            cancellationToken);
        if (!result.Succeeded)
        {
            await _imageService.DeleteOwnedAsync(userId, image.Asset.Id, cancellationToken);
            TempData["ToastError"] = result.ErrorMessage;
        }
        else
        {
            TempData["ToastSuccess"] = "Portada del libro actualizada.";
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCover(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _bookService.RemoveCoverAsync(id, userId, cancellationToken);
        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded ? "Portada eliminada." : result.ErrorMessage;
        return RedirectToAction(nameof(Edit), new { id });
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(raw, out userId);
    }
}
